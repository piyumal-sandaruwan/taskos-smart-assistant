# TaskOS Demo — Phase 2

WPF notification demo using MySQL 8.4 and ADO.NET (`MySqlConnector`). It reads due ideas once at launch, shows at most 10, and exits if none are due. No cloud sync or scheduled startup is included.

## Database setup

The detected engine is MySQL Server 8.4 (`mysql.exe` is installed). Windows denied service-control access during inspection, so confirm that your MySQL service is running. Open PowerShell in this directory and run the scripts with an account allowed to create the isolated `TaskOS_Demo` database:

```powershell
mysql -u root -p < .\Database\initialize.sql
mysql -u root -p < .\Database\seed.sql
```

Scripts use `IF NOT EXISTS` and stable seed GUIDs, so they can be rerun without deleting data. Create a restricted MySQL user with SELECT and UPDATE on `TaskOS_Demo.Ideas`; the app does not require schema privileges.

## Secure connection configuration

Set the connection string in the current user's environment, outside source control. Use the restricted database user's password:

```powershell
[Environment]::SetEnvironmentVariable('TASKOS_DB_CONNECTION', 'Server=127.0.0.1;Port=3306;Database=TaskOS_Demo;User ID=taskos_demo;Password=YOUR_PASSWORD;Connection Timeout=5;Default Command Timeout=5', 'User')
$env:TASKOS_DB_CONNECTION = [Environment]::GetEnvironmentVariable('TASKOS_DB_CONNECTION', 'User')
```

Restart PowerShell after setting the persistent variable. Never commit a real connection string. `appsettings.example.json` is a template only; the app reads `TASKOS_DB_CONNECTION`.

## Run

```powershell
dotnet build .\TaskOS.Demo.csproj
dotnet run --project .\TaskOS.Demo.csproj
```

The popup closes after 10 seconds. Mark as Done updates `IsCompleted`, clears `IsSynced`, and updates `UpdatedAt`; failed writes leave the idea visible. DB calls have five-second connection/command bounds and are asynchronous. Startup displays a short error notification on configuration/connection/query errors. With no due rows, it exits quietly.

## Manual checks

Run the seed script and launch: today and yesterday's incomplete ideas should appear; tomorrow's and completed ideas should not. Mark one done, relaunch, and confirm it stays hidden. Dismiss without marking and confirm it remains in the DB. To exercise a connection error, temporarily set an invalid port in `TASKOS_DB_CONNECTION`, launch, and restore the valid value; do not stop the MySQL service.

For process checks, use Task Manager's Details tab or `Get-Process TaskOS.Demo`; CPU should remain idle while the popup is open, and the process should disappear after dismissal/timeout. A second simultaneous launch should exit without another popup.

The database connection and UI behavior require manual verification on the user's machine; this environment cannot inspect service state due to Service Control Manager access being denied.
