using System.Text.Json;
using Microsoft.Data.Sqlite;

if (args is not [_, "add", _, _, _] and not [_, "list", _])
{
    Console.Error.WriteLine("Usage: ReleaseLog <db> add <service> <version> <succeeded|failed> | ReleaseLog <db> list <service>");
    return 2;
}

string service = args[2].Trim().ToLowerInvariant();
bool adding = args[1] == "add";
if (!ValidLabel(service) ||
    (adding && (!ValidLabel(args[3]) || args[4] is not ("succeeded" or "failed"))))
{
    Console.Error.WriteLine("Service and version must contain 1–64 ASCII letters, digits, dots, underscores or hyphens. Status must be succeeded or failed.");
    return 2;
}

try
{
    using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = args[0],
        DefaultTimeout = 5
    }.ToString());
    connection.Open();

    using var schema = connection.CreateCommand();
    schema.CommandText = """
        CREATE TABLE IF NOT EXISTS releases (
            id INTEGER PRIMARY KEY,
            service TEXT NOT NULL,
            version TEXT NOT NULL,
            status TEXT NOT NULL CHECK (status IN ('succeeded', 'failed')),
            recorded_at TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS releases_service_id ON releases(service, id DESC);
        """;
    schema.ExecuteNonQuery();

    using var command = connection.CreateCommand();
    command.Parameters.AddWithValue("$service", service);
    if (adding)
    {
        command.CommandText = """
            INSERT INTO releases (service, version, status, recorded_at)
            VALUES ($service, $version, $status, $time)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$version", args[3]);
        command.Parameters.AddWithValue("$status", args[4]);
        command.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.ToString("O"));
        Console.WriteLine(command.ExecuteScalar());
    }
    else
    {
        command.CommandText = """
            SELECT id, version, status, recorded_at
            FROM releases WHERE service = $service ORDER BY id DESC;
            """;
        using var reader = command.ExecuteReader();
        var releases = new List<Release>();
        while (reader.Read())
        {
            releases.Add(new Release(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }

        Console.WriteLine(JsonSerializer.Serialize(releases));
    }
    return 0;
}
catch (SqliteException exception)
{
    Console.Error.WriteLine($"Database operation failed (SQLite error {exception.SqliteErrorCode}).");
    return 1;
}

static bool ValidLabel(string value) =>
    value.Length is >= 1 and <= 64 &&
    value.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-');

record Release(long Id, string Version, string Status, string RecordedAt);
