# AppsChangeLog

AppsChangeLog keeps the latest information about company apps in one place. Each app has a vendor, version number, release date, changes, and steps for importing it into the company system.

Each app has a release history. The dashboard shows the latest release by its release date. If two releases have the same date, the one added later is shown.

Open an app to add a release or read older versions. Each release has its own import instructions and a list of changes. You can add, edit, and delete change entries. Editing the app itself changes its name, vendor, and category. A new app gets its first release when it is created.

## What users can do

You must log in to use the website.

The Identity roles are `Administrator` and `User`. Vendor accounts use the `User` role and have a vendor assigned. Their sidebar has Dashboard and My applications. Only administrators see the management links.

Vendor, user, and category management pages are in the `Administration` MVC Area, under `/Administration/Vendors`, `/Administration/Users`, and `/Administration/Categories`.

On startup, old `Admin` and `Vendor` role assignments are moved to `Administrator` and `User`. Existing accounts, vendor assignments, and passwords are kept. Sign in again after this update because the authentication cookie name has changed. Role setup runs outside the isolated Testing environment; the root test account is still created only in Development mode.

Admins can add, edit, and delete apps and vendors. They can also create vendor accounts and delete them.

Admins can manage app categories too. You can choose a category when adding or editing an app, or leave it empty. A category cannot be deleted while an app uses it.

Vendor users can see and edit their own vendor’s apps. They cannot see apps from other vendors or add and delete apps.

Dashboard, My applications, and Manage applications have search by app name and a category filter. Administrators can also filter by vendor. Lists show 10 apps per page by default, with options for 5, 10, 20, or 50. Page links keep the selected filters. Search starts from page 1. Vendor users still see only their own vendor's apps, even if they change the URL filters.

You cannot delete a vendor while it has apps or users. Admin accounts are also protected from deletion.

## Tools used

- C# and .NET 8
- ASP.NET Core MVC
- Entity Framework Core 8
- SQL Server
- ASP.NET Core Identity
- Razor and Bootstrap

## Project structure

`AppsChangeLog` is the MVC website. `AppsChangeLog.Tests` holds the automated tests.

| Folder | What is in it |
| --- | --- |
| `Models` | Database entities and their validation rules |
| `ViewModels` | Fields used by forms and list pages |
| `Controllers` | Website actions for login, apps, releases, and changes |
| `Areas/Administration` | Vendor, user, and category management |
| `Services` | Rules for apps, vendors, categories, releases, and changes |
| `Data` | EF Core context and startup data setup |
| `Migrations` | Database changes, including the old release data import |
| `Views` and `wwwroot` | Razor pages, styles, and browser scripts |

Controllers use service interfaces through dependency injection. Services check access before reading or changing application data. Account management uses ASP.NET Core Identity. Creating a user and assigning their role share a database transaction.

The main entities are `Application`, `Vendor`, `ApplicationCategory`, `ApplicationRelease`, and `ReleaseChange`. `User` extends the Identity user and can belong to a vendor. An application has one vendor, an optional category, and many releases. Each release has its own change entries. The version number must be unique within its application.

The old version fields in `Application` are kept for the original data and first-release form. The website reads current release details from `ApplicationRelease`, with the old fields as a fallback. It does not update the old fields every time a release changes.

Forms use validation attributes and server checks. POST forms have anti-forgery tokens. User text is displayed with Razor encoding. A vendor cannot change ownership by posting another vendor or application ID.

## Run the app

You need Windows, .NET 8 SDK, and SQL Server Express LocalDB. LocalDB can be installed from Visual Studio Installer.

Open `AppsChangeLog.sln` in Visual Studio 2022. Visual Studio needs the **ASP.NET and web development** workload.

From the solution folder, restore the packages:

```powershell
dotnet restore AppsChangeLog.sln
```

Next, open **Tools → NuGet Package Manager → Package Manager Console**. Choose **AppsChangeLog** as the default project.

Run these two commands separately:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

```powershell
Update-Database
```

This creates the database using the migration already in the project.

Choose **http** next to the Run button and start the app. The address is [http://localhost:5291](http://localhost:5291).

Or start it from a terminal:

```powershell
dotnet run --project AppsChangeLog/AppsChangeLog.csproj --launch-profile http
```

Leave the terminal open while using the app. Press **Ctrl+C** to stop it.

## First login

The app creates this account in Development mode:

```text
Username: root
Password: root
```

The email `root@example.com` also works for login. This is a local test account, so it should not be used on a public website. Starting the app again does not reset its password.

The database is empty at first. Add a vendor, then add an app for that vendor.

To make a vendor account, open **Manage users**, enter the user’s details, and choose a vendor. The user logs in with their email.

New passwords must have at least 6 characters, including uppercase and lowercase letters, a number, and a special character.

## Sample data

Sample data is off by default. To try it, set `SeedSampleData` to `true` in `AppsChangeLog/appsettings.Development.json` and start the app with the http profile. Apply the existing migrations first. This setting works only in Development mode.

The app adds two vendors, two categories, and two apps. Each app has two releases with import steps and change entries. You can use these vendor accounts:

| Email / username | Password | Vendor |
| --- | --- | --- |
| `office.demo@example.com` | `Demo!123` | Demo Office Software |
| `banking.demo@example.com` | `Demo!123` | Demo Banking Software |

Use `root` / `root` to try the administrator pages. These accounts are for local testing.

Starting again does not add the same sample records twice. Existing accounts keep their passwords, vendors, and roles. Existing apps and releases are not updated by the sample setup. Records are found by their names, so turn the setting back to `false` after the first start, before renaming or deleting sample data. Turning it off keeps the data already added.

## Error pages

Missing pages and records show a 404 page. In Production, an unexpected error shows a 500 page with a request ID. It does not show the exception text. Development mode still shows details for debugging. Error pages keep their HTTP status codes and have a link back to login or the dashboard.

## Database settings

The default connection is in `AppsChangeLog/appsettings.json`. It uses `(localdb)\MSSQLLocalDB` and a database named `AppsChangeLog`. It uses your Windows account, so no SQL password is needed.

For another SQL Server, right-click the project and open **Manage User Secrets**. Add this with your server name:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER\\YOUR_INSTANCE;Database=AppsChangeLog;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True"
  }
}
```

In Development mode, this setting replaces the default connection. User Secrets stay on your computer and are not uploaded to GitHub.

Run `Update-Database` for the database you choose. Data from the old database will not move automatically.

No API keys or other service accounts are needed.

## Tests

Run the tests from the solution folder:

```powershell
dotnet test AppsChangeLog.sln
```

The tests check service rules for apps, vendors, releases, and release changes. HTTP tests also check the pages, form submissions, and anti-forgery protection using a test server. Each test uses a separate database in memory. Your SQL Server data is not changed. These tests do not check SQL Server constraints or migrations.

To run the tests and measure service line coverage, use a terminal in the solution folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Test-Coverage.ps1
```

The script prints the result for each service and the total. It fails if tests fail, a service is missing from the report, or total coverage is below 65%. It measures concrete service files, including async methods, and counts each source line once. Views, controllers, and migrations are not part of this percentage.

Each run saves its XML report, test results, and `summary.md` in a new folder under `artifacts/coverage`. These files stay outside Git. To use a higher target, add `-MinimumCoverage 75` to the command. Do not compare this result with a percentage for the whole application.

Final local check on 7 December 2026: 208 tests passed in a clean source copy. Service line coverage in Release was 94.16% (419 of 445 measured lines). Add `-Configuration Release` to the coverage command to use that build configuration.

## Small screens and forms

On a phone, use the Menu button to open the light blue sidebar from the left. Close it with the close button, Escape, or a click outside it. On a larger screen, the sidebar stays visible. Wide tables scroll inside their panel, so the form can use the screen width.

After a rejected form submission, the page moves keyboard focus to the error summary. Field errors also appear below the input. Correct the values and submit again. The new-user form keeps the name, email, and vendor after an error. Password fields stay empty.

## Final verification

See [the final check record](docs/FINAL-CHECK.md) for the checks completed on 7 December 2026 and the SQL Server checks still needed. [Release notes](docs/RELEASE-NOTES.md) describe this version.

## If you get an error

- If **https** does not start, try **http**.
- If the app file is locked, stop the app before building again.
- If SQL Server does not connect, check the server and your connection settings.
- If tables are missing, run `Update-Database`.
