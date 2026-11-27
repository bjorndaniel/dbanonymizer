using Microsoft.Data.SqlClient;

namespace DBAnonymizer.Tests;

/// <summary>
/// Creates throwaway databases for the integration tests. It uses the connection string in the
/// DBANONYMIZER_TEST_SQL environment variable, or LocalDB on Windows. When no server can be
/// reached, the integration tests are skipped. Disposing the fixture drops every database it created.
/// A run that ends without disposing the fixture drops them at process exit, unless the process is killed.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string EnvironmentVariable = "DBANONYMIZER_TEST_SQL";
    private const int MaxDropAttempts = 5;
    private static readonly int[] RetryableErrors = [1205, 5061, 3702];
    private readonly string _databaseName = $"DBAnonymizerTests_{Guid.NewGuid():N}";
    private readonly List<string> _databases = new();
    private readonly Func<string, string, Task> _execute;
    private readonly Func<Exception, bool> _isRetryable;
    private readonly EventHandler _processExitHandler;
    private string? _serverConnectionString;

    public SqlServerFixture() : this(ExecuteAsync, IsRetryableDropError)
    {
    }

    /// <summary>Test seam: replaces the execute step (connection string, SQL) and the retry check, to test the failure paths.</summary>
    internal SqlServerFixture(Func<string, string, Task> execute, Func<Exception, bool> isRetryable)
    {
        _execute = execute;
        _isRetryable = isRetryable;
        _processExitHandler = OnProcessExit;
    }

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
        // Server connections are not pooled, so the fixture leaves no idle connection open to the server it drops databases on.
        _serverConnectionString = new SqlConnectionStringBuilder(builder.ConnectionString) { Pooling = false }.ConnectionString;
        AppDomain.CurrentDomain.ProcessExit += _processExitHandler;
        try
        {
            await CreateTrackedDatabaseAsync(_databaseName, collation: null);
        }
        catch (SqlException e) when (string.IsNullOrWhiteSpace(configured))
        {
            // Only LocalDB is optional: a server that was configured explicitly must work.
            // The name was tracked before CREATE, so a database the server did create is dropped too.
            await CleanUpAfterFailedInitAsync();
            SkipReason = $"Could not reach SQL Server ({e.Message}). Set {EnvironmentVariable} to run the integration tests.";
            _serverConnectionString = null;
            return;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // The name was tracked before CREATE, so a half-created database is dropped too.
            await CleanUpAfterFailedInitAsync();
            throw;
        }
        builder.InitialCatalog = _databaseName;
        ConnectionString = builder.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        AppDomain.CurrentDomain.ProcessExit -= _processExitHandler;
        if (_serverConnectionString == null)
        {
            return;
        }
        await DropDatabasesAsync();
    }

    /// <summary>Creates another database (dropped with the fixture), e.g. with a case-sensitive collation.</summary>
    public async Task<string> CreateDatabaseAsync(string collation)
    {
        var name = $"DBAnonymizerTests_{Guid.NewGuid():N}";
        await CreateTrackedDatabaseAsync(name, collation);
        return new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
    }

    /// <summary>Tracks the name first, so a CREATE that fails after the server has made the database is still cleaned up.</summary>
    private async Task CreateTrackedDatabaseAsync(string name, string? collation)
    {
        lock (_databases)
        {
            _databases.Add(name);
        }
        var collate = collation == null ? "" : $" COLLATE {collation}";
        await _execute(_serverConnectionString!, $"CREATE DATABASE [{name}]{collate};");
    }

    /// <summary>
    /// Drops every tracked database. Each drop is isolated: one failure does not stop the others.
    /// Transient lock errors are retried with a growing delay; the remaining failures are thrown together.
    /// </summary>
    private async Task DropDatabasesAsync()
    {
        string[] names;
        lock (_databases)
        {
            names = _databases.ToArray();
        }
        SqlConnection.ClearAllPools();
        var failures = new List<Exception>();
        foreach (var name in names)
        {
            try
            {
                await DropWithRetryAsync(name);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                failures.Add(new InvalidOperationException($"Could not drop test database {name}.", e));
            }
        }
        if (failures.Count > 0)
        {
            throw new AggregateException($"{failures.Count} test database(s) could not be dropped.", failures);
        }
    }

    private async Task DropWithRetryAsync(string name)
    {
        // SINGLE_USER with ROLLBACK IMMEDIATE cuts off connections still open to the database. Never OFFLINE:
        // an offline database keeps its files on disk. The guard makes a second drop of a gone database a no-op.
        var sql = $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _execute(_serverConnectionString!, sql);
                return;
            }
            catch (Exception e) when (attempt < MaxDropAttempts && e is not OperationCanceledException && _isRetryable(e))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt));
            }
        }
    }

    /// <summary>Drops what a failed start left behind and stops the process-exit safety net.</summary>
    private async Task CleanUpAfterFailedInitAsync()
    {
        AppDomain.CurrentDomain.ProcessExit -= _processExitHandler;
        try
        {
            await DropDatabasesAsync();
        }
        catch (AggregateException)
        {
            // Secondary failure: the caller reports the original error (rethrown or shown as the skip reason).
        }
    }

    /// <summary>Last resort for a run that ends without disposing the fixture, e.g. when it is cancelled.</summary>
    private void OnProcessExit(object? sender, EventArgs e)
    {
        if (_serverConnectionString == null)
        {
            return;
        }
        try
        {
            DropDatabasesAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Console.Error.WriteLine($"DBAnonymizer tests: could not drop test databases at exit: {ex.Message}");
        }
    }

    /// <summary>True for the SQL Server lock errors (1205 deadlock, 5061 and 3702) that a drop can retry.</summary>
    internal static bool IsRetryableDropError(Exception e) => e is SqlException s && RetryableErrors.Contains(s.Number);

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
