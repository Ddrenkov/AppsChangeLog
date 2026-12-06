[CmdletBinding()]
param(
    [ValidateRange(0, 100)]
    [double]$MinimumCoverage = 65,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$runDirectory = Join-Path $projectRoot ("artifacts/coverage/" + [Guid]::NewGuid().ToString('N'))
$testArguments = @(
    'test', (Join-Path $projectRoot 'AppsChangeLog.sln'),
    '--configuration', $Configuration, '-m:1',
    '--collect', 'XPlat Code Coverage',
    '--settings', (Join-Path $projectRoot 'coverage.runsettings'),
    '--results-directory', $runDirectory, '--logger', 'trx'
)
if ($NoRestore) { $testArguments += '--no-restore' }
& dotnet @testArguments
if ($LASTEXITCODE -ne 0) { throw 'Tests failed. Coverage was not accepted.' }

$reports = @(Get-ChildItem -LiteralPath $runDirectory -Filter coverage.cobertura.xml -Recurse)
# The TRX logger can copy the same attachment into its own results folder.
$uniqueReports = @($reports | Group-Object { (Get-FileHash -LiteralPath $_.FullName).Hash })
if ($uniqueReports.Count -ne 1) { throw 'Expected one unique coverage report from this test run.' }
[xml]$coverage = Get-Content -LiteralPath $reports[0].FullName -Raw

# Discover concrete services so newly added services cannot be silently omitted.
$services = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'AppsChangeLog/Services') -Filter '*Service.cs' -Recurse |
    Where-Object { $_.BaseName -notmatch '^I[A-Z]' })
if ($services.Count -eq 0) { throw 'No service source files found.' }
$rows = @()
foreach ($service in $services) {
    $relative = $service.FullName.Substring((Join-Path $projectRoot 'AppsChangeLog').Length + 1).Replace('\', '/')
    $lines = @{}
    foreach ($class in $coverage.coverage.packages.package.classes.class) {
        $sourcePaths = @($coverage.coverage.sources.source | ForEach-Object {
            [IO.Path]::GetFullPath((Join-Path ([string]$_) ([string]$class.filename))).Replace('\', '/')
        })
        if ($sourcePaths -contains $service.FullName.Replace('\', '/')) {
            foreach ($line in $class.lines.line) {
                $number = [int]$line.number
                # Async methods can appear in more than one generated class.
                $lines[$number] = [Math]::Max([int]$lines[$number], [int]$line.hits)
            }
        }
    }
    if ($lines.Count -eq 0) { throw "No measured lines for $relative. Check the coverage filter." }
    $covered = @($lines.Values | Where-Object { $_ -gt 0 }).Count
    $rows += [PSCustomObject]@{
        Service = $service.BaseName
        Covered = $covered
        Total = $lines.Count
        Percent = [Math]::Round(100.0 * $covered / $lines.Count, 2)
    }
}
$rows | Format-Table -AutoSize | Out-Host
$total = ($rows | Measure-Object -Property Total -Sum).Sum
$coveredTotal = ($rows | Measure-Object -Property Covered -Sum).Sum
$percent = 100.0 * $coveredTotal / $total
$summary = @(
    '# Service line coverage', '',
    'Generated from this test run. SQL Server constraints and migrations are not tested.', '',
    '| Service | Covered lines | Total lines | Coverage |', '| --- | ---: | ---: | ---: |'
)
foreach ($row in $rows) {
    $summary += "| $($row.Service) | $($row.Covered) | $($row.Total) | $($row.Percent)% |"
}
$summary += '', "**Total: $([Math]::Round($percent, 2))% ($coveredTotal/$total lines). Required: $MinimumCoverage%.**"
$summary | Set-Content -LiteralPath (Join-Path $runDirectory 'summary.md') -Encoding UTF8
Write-Host "Service line coverage: $([Math]::Round($percent, 2))%"
Write-Host "Reports: $runDirectory"
if ($percent -lt $MinimumCoverage) { throw "Service coverage is below $MinimumCoverage%." }
