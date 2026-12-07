# Final check - 7 December 2026

## Checks completed

The code was copied to a new folder without bin, obj, .vs, Git data, or old test results. The copy included the current changes waiting for commit. Restore used the existing NuGet package cache. This was a source-only local copy, not a download from GitHub or a test on a new computer.

| Check | Result |
| --- | --- |
| Package restore in the clean copy | Passed with NU1900 warnings |
| Release build in the clean copy | Passed, 0 errors |
| Full test run in Release | 208 passed, 0 failed, 0 skipped |
| Service line coverage in Release | 94.16%, 419 of 445 measured lines |
| Required service coverage | 65%, passed |
| Seven new Identity workflow tests | Passed |
| EF model and last migration | Match; no pending model changes |
| Idempotent migration SQL generation | Passed |
| SQL migrations applied to a new database | Not run |
| SQL cascade deletes, unique index, and transaction rollback | Not run against SQL Server |

NU1900 means NuGet could not reach its vulnerability data service. Packages restored from the cache, but an online vulnerability check was not completed. No warning setting was disabled.

Release builds can have fewer measured source lines than Debug builds. The percentage above is for concrete service files, not the whole website.

The HTTP tests use real ASP.NET Core Identity cookies, passwords, anti-forgery tokens, and separate clients. Their database is in memory. Transactions are ignored in that test provider, so these tests do not prove SQL rollback behavior.

The new workflow checks cover:

- Anonymous access redirects to login.
- Wrong passwords and missing anti-forgery tokens do not sign a user in.
- An administrator creates a vendor, a user account, and an application with a first release.
- The new vendor user logs in and adds a release and change entry.
- Another vendor cannot read or edit those records through direct GET or POST requests.
- A vendor cannot delete an application or use administrator actions.
- A used vendor cannot be deleted.
- Administrator accounts are protected from deletion.
- Logout removes access.
- Login accepts local return URLs and rejects external destinations.
- Invalid user forms keep the name, email, and vendor without returning passwords.
- Change descriptions are HTML encoded.

The mobile layout was checked in a browser on 6 December at widths of 375 and 1280 pixels. This check covered the left menu, resizing, table scrolling, and a rejected release form. It was not repeated for every page on 7 December.

## SQL Server check still needed

LocalDB could not be opened from the verification environment because its instance configuration was inaccessible. The named SQL Server instance also timed out. No existing application database was changed.

After committing and pushing, use a fresh clone for the checks below. Stop any running copy of the app first. Run the commands in View > Terminal from the solution folder.

Start with:

```powershell
dotnet restore AppsChangeLog.sln
dotnet build AppsChangeLog.sln --configuration Release
powershell -ExecutionPolicy Bypass -File .\scripts\Test-Coverage.ps1 -Configuration Release
```

Use a new database name. This setting is only for the current terminal and its child processes. It takes priority over appsettings and User Secrets. Replace the server if you use a named SQL Server instead of LocalDB.

```powershell
$testDatabase = "AppsChangeLog_Check_" + (Get-Date -Format "yyyyMMddHHmmss")
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=$testDatabase;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True"
Write-Output $testDatabase
dotnet tool install --tool-path .\artifacts\ef-tools dotnet-ef --version 8.0.21
.\artifacts\ef-tools\dotnet-ef.exe database update --project .\AppsChangeLog\AppsChangeLog.csproj
$env:SeedSampleData = "true"
dotnet run --project .\AppsChangeLog\AppsChangeLog.csproj --launch-profile http
```

Install the local EF tool only once. If it is already installed in that folder, use the existing version 8.0.21 tool.

Open http://localhost:5291 and check:

1. Log in with root / root. Check both sample applications and their release histories.
2. Log out and try each sample vendor account from the README. Each should see only its own application.
3. Add a release and a change entry. Check the latest version on the dashboard.
4. Try an existing version number. It should show an error and keep the saved release unchanged.
5. Log in as root. Create another vendor user and check that the new account can log in.
6. Try deleting a used category or vendor. Both should be refused.
7. Stop the app with Ctrl+C. Run database update again, then restart. Migration and sample setup must not add duplicates.
8. Set SeedSampleData to false before renaming or deleting sample records.
9. In this disposable database, delete one application as root. Check in SQL Server that its releases and changes are removed, while the other application's records remain.
10. Check an existing-data migration separately before using it on a database with important old records.

Keep this verification database separate from your normal database. Close the terminal when finished to remove these temporary environment settings. The commands do not remove either database.

## Git and submission

The local history contained 27 commits for the extension before the final three commits. The commit dates were 28, 29, and 30 November, and 1, 2, 3, 4, and 6 December. Three real commits on 7 December bring the extension to 30 commits over nine active dates.

No commits or pushes were made by the verification process. GitHub visibility, the latest remote state, the official deadline, and the course submission were not independently checked. Complete the SQL check before treating the full clean setup as verified.
