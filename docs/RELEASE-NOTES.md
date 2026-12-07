# Final project version - 7 December 2026

AppsChangeLog now keeps release history for company applications. A release has its own date, import instructions, and change entries. The dashboard shows the latest release.

This version includes:

- Administrator and vendor user access.
- Vendor, user, and category management in the Administration area.
- Application forms and ownership checks in services.
- Release creation and editing, with separate change entries.
- Search, category and vendor filters, and pagination.
- Optional Development sample data with two vendor accounts.
- Custom error pages.
- A mobile menu on the left and clearer form errors.
- Automated tests and a service coverage script.

The final user-form fix keeps the entered name, email, and vendor after a validation error. Password fields are not sent back in the page.

This update does not add a new migration. Existing databases must already have all five migrations from the repository. Startup can move the old Admin and Vendor roles to Administrator and User. Development sample data is off by default.

Verification on 7 December: 208 tests passed in a clean source copy. Service line coverage in Release was 94.16%. SQL Server execution and the online package vulnerability check still need confirmation. See FINAL-CHECK.md for details and the manual setup steps.
