# Jewelry Retail Order, Inventory and Sales Portal

A C# Windows Forms desktop application backed by PostgreSQL. The project models people (customers and employees), products, categories, materials, orders and related retail operations.

## Technology

- C# / .NET Framework 4.7.2
- Windows Forms
- PostgreSQL
- Npgsql 6.0.13
- PL/pgSQL (database-side functions and triggers)

## Project structure

- `Form1.cs` and `Form1.Designer.cs`: Windows Forms application and UI
- `SQL KOD/SQL_codes.sql`: database schema, constraints, functions and triggers
- `databaseproje.sln`: Visual Studio solution
- `databaseproje.csproj`: project configuration

## Setup

1. Install Visual Studio with the .NET desktop development workload and the .NET Framework 4.7.2 targeting pack.
2. Install PostgreSQL and create a database named `DBMS_proje` (or adjust the connection string).
3. Run the SQL script in `SQL KOD/SQL_codes.sql` against the database.
4. Restore NuGet packages using the solution's `packages.config`.
5. Set the `DBMS_PROJECT_CONNECTION_STRING` environment variable before launching the application. Example PowerShell command (replace the placeholder with your own local credentials):

   ```powershell
   $env:DBMS_PROJECT_CONNECTION_STRING = "Host=localhost;Port=5432;Username=postgres;Password=YOUR_LOCAL_PASSWORD;Database=DBMS_proje"
   ```

6. Open `databaseproje.sln` in Visual Studio and run the project.

> The connection string is intentionally read from an environment variable and is not stored in source control. Do not commit real database credentials. The original hard-coded credential has been removed from this cleaned copy.

## Notes

- This repository contains source files and the SQL script; Visual Studio caches, compiled binaries, and restored NuGet package folders are excluded.
- The project has not yet been rebuilt or run against a live PostgreSQL database after cleaning.
