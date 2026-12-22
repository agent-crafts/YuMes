# PostgreSQL demo setup

Run the following commands from the solution root using PowerShell. Use a local, disposable PostgreSQL database only.

## 1. Set up PostgreSQL

- Install and start PostgreSQL (default port `5432`).
- Create an empty database named `yumes` using pgAdmin or psql.
- Ensure the local login has permission to create tables in the database.
- Configure `ConnectionStrings:YuMes` to match your local database and credentials. Keep personal credentials out of source control.

## 2. Apply database migrations

The pre-release baseline uses `disciplines` and `discipline_id` for agent and team member affiliation. It is intended for a fresh database. Do not apply the rewritten initial migrations over a database that already has the earlier baseline; a separate data-preserving migration would be required for that scenario.

```powershell
dotnet tool restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef database update --project src/YuMes.Infrastructure --startup-project src/YuMes.Web
```

## 3. Seed demo data

After applying the migrations, run the [demo data script](demo-data.sql):

```powershell
psql -h localhost -p 5432 -U postgres -d yumes -v ON_ERROR_STOP=1 -f docs/postgres/demo-data.sql
```

Alternatively, open the SQL script in pgAdmin's Query Tool connected to `yumes` and execute it.

The script seeds the demo workspace. Existing fixture records are not overwritten. Use demo data only in local development.
