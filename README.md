# ReleaseLog

A .NET 10 CLI that records deployment attempts in SQLite and returns each service's history as JSON.

```sh
dotnet build -c Release
dotnet bin/Release/net10.0/ReleaseLog.dll demo.db add billing 1.2.0 failed
dotnet bin/Release/net10.0/ReleaseLog.dll demo.db add billing 1.2.0 succeeded
dotnet bin/Release/net10.0/ReleaseLog.dll demo.db list billing
python verify.py
```

The examples use fictional releases. The CLI creates the database at the supplied path, and the parent directory must already exist. Services are case-insensitive. A repeated version records another attempt. History is ordered by insertion ID, newest first. Timestamps are UTC. Exit codes are 0 for success, 1 for a database error, and 2 for invalid input.

Parameterized SQL binds input separately from SQL syntax. SQLite validates allowed statuses. The index supports service filtering and newest-first history. The Python verifier launches a new CLI process for every operation against a temporary database.

This local demo returns the full history for a service. It has no authentication, deployment integration, pagination, or automatic retry deduplication.

## Project scope

This is an AI-assisted portfolio project for local use with sample data.
