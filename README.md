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

## If you get an error

- If **https** does not start, try **http**.
- If the app file is locked, stop the app before building again.
- If SQL Server does not connect, check the server and your connection settings.
- If tables are missing, run `Update-Database`.
