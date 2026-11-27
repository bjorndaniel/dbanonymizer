using Microsoft.Data.SqlClient;

namespace DBAnonymizer.Tests;

/// <summary>
/// Creates a throwaway database for the integration tests. It uses the connection string in the
/// DBANONYMIZER_TEST_SQL environment variable, or LocalDB on Windows. When no server can be
/// reached, the integration tests are skipped.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string EnvironmentVariable = "DBANONYMIZER_TEST_SQL";
    private readonly string _databaseName = $"DBAnonymizerTests_{Guid.NewGuid():N}";
    private string? _serverConnectionString;

    public string ConnectionString { get; private set; } = "";
    public string? SkipReason { get; private set; }

    public async ValueTask InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configured) && !OperatingSystem.IsWindows())
        {
            SkipReason = $"No SQL Server: set {EnvironmentVariable} to run the integration tests.";
            return;
        }
        var builder = new SqlConnectionStringBuilder(string.IsNullOrWhiteSpace(configured)
            ? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true"
            : configured)
        {
            InitialCatalog = "master",
            ConnectTimeout = 30
        };
        _serverConnectionString = builder.ConnectionString;
        try
        {
            await ExecuteAsync(_serverConnectionString, $"CREATE DATABASE [{_databaseName}];");
        }
        catch (SqlException e) when (string.IsNullOrWhiteSpace(configured))
        {
            // Only LocalDB is optional: a server that was configured explicitly must work.
            SkipReason = $"Could not reach SQL Server ({e.Message}). Set {EnvironmentVariable} to run the integration tests.";
            _serverConnectionString = null;
            return;
        }
        builder.InitialCatalog = _databaseName;
        ConnectionString = builder.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (_serverConnectionString == null)
        {
            return;
        }
        SqlConnection.ClearAllPools();
        foreach (var name in _extraDatabases.Append(_databaseName))
        {
            await ExecuteAsync(_serverConnectionString,
                $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}];");
        }
    }

    private readonly List<string> _extraDatabases = new();

    /// <summary>Creates another database (dropped with the fixture), e.g. with a case-sensitive collation.</summary>
    public async Task<string> CreateDatabaseAsync(string collation)
    {
        var name = $"DBAnonymizerTests_{Guid.NewGuid():N}";
        await ExecuteAsync(_serverConnectionString!, $"CREATE DATABASE [{name}] COLLATE {collation};");
        lock (_extraDatabases)
        {
            _extraDatabases.Add(name);
        }
        return new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
    }

    public Task ExecuteInAsync(string connectionString, string sql) => ExecuteAsync(connectionString, sql);

    public void SkipIfUnavailable() => Assert.SkipWhen(SkipReason != null, SkipReason ?? "");

    public Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    public Task<List<object?[]>> QueryAsync(string sql) => QueryInAsync(ConnectionString, sql);

    public async Task<List<object?[]>> QueryInAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object?[]>();
        while (await reader.ReadAsync())
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            rows.Add(values);
        }
        return rows;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
