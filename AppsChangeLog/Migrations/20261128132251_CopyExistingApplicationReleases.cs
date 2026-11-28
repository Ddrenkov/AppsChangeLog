using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppsChangeLog.Migrations
{
    public partial class CopyExistingApplicationReleases : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1
                    FROM [Applications]
                    WHERE [CurrVersion] IS NULL
                        OR LEN(LTRIM(RTRIM([CurrVersion]))) = 0
                        OR DATALENGTH([CurrVersion]) > 100
                )
                BEGIN
                    THROW 50001, 'An existing version is empty or exceeds 50 characters. Correct it before applying this migration.', 1;
                END;

                DECLARE @ImportedReleases TABLE (
                    [ReleaseId] int NOT NULL,
                    [ApplicationId] int NOT NULL
                );

                INSERT INTO [ApplicationReleases]
                    ([ApplicationId], [VersionNumber], [ReleaseDate], [ImportInstructions])
                OUTPUT INSERTED.[Id], INSERTED.[ApplicationId]
                    INTO @ImportedReleases ([ReleaseId], [ApplicationId])
                SELECT a.[Id], a.[CurrVersion], a.[ReleaseDate], a.[InstructionsForImport]
                FROM [Applications] AS a
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [ApplicationReleases] AS r
                    WHERE r.[ApplicationId] = a.[Id]
                        AND r.[VersionNumber] = a.[CurrVersion]
                );

                INSERT INTO [ReleaseChanges]
                    ([ReleaseId], [Title], [Description], [Type])
                SELECT imported.[ReleaseId], N'Initial imported changes', a.[WhatWasChanged], 0
                FROM @ImportedReleases AS imported
                INNER JOIN [Applications] AS a ON a.[Id] = imported.[ApplicationId];
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep imported release data when rolling back this data-only migration.
            // Removing it could also remove changes made after the import.
        }
    }
}
