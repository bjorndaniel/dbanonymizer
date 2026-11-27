using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace DBAnonymizer.Tests;

/// <summary>Checks that disposing the fixture drops its databases and their files, and how it behaves when drops or creates fail.</summary>
public class SqlServerFixtureTests
{
    private const string ChildEnvironmentVariable = "DBANONYMIZER_FIXTURE_CHILD_OUTPUT";

    [Fact]
    public async Task Dispose_drops_every_database_and_its_files_while_connections_are_open()
    {
        var fixture = new SqlServerFixture();
        await fixture.InitializeAsync();
        fixture.SkipIfUnavailable();
        var connections = new List<SqlConnection>();
        var files = new List<string>();
        var disposed = false;
        try
        {
            var extraConnectionString = await fixture.CreateDatabaseAsync("Latin1_General_CS_AS");
            var masterConnectionString = new SqlConnectionStringBuilder(fixture.ConnectionString) { InitialCatalog = "master" }.ConnectionString;
            var names = new[] { fixture.ConnectionString, extraConnectionString }
                .Select(s => new SqlConnectionStringBuilder(s).InitialCatalog)
                .ToList();
            foreach (var connectionString in new[] { fixture.ConnectionString, extraConnectionString })
            {
                var connection = new SqlConnection(connectionString);
                connections.Add(connection);
                await connection.OpenAsync(TestContext.Current.CancellationToken);
            }
            foreach (var name in names)
            {
                var rows = await fixture.QueryInAsync(masterConnectionString,
                    $"SELECT physical_name FROM sys.master_files WHERE database_id = DB_ID(N'{name}');");
                files.AddRange(rows.Select(r => (string)r[0]!));
            }
            Assert.NotEmpty(files);

            await fixture.DisposeAsync();
            disposed = true;

            foreach (var name in names)
            {
                var rows = await fixture.QueryInAsync(masterConnectionString, $"SELECT DB_ID(N'{name}');");
                Assert.Null(rows[0][0]);
            }
            foreach (var file in files)
            {
                var escaped = file.Replace("'", "''");
                var rows = await fixture.QueryInAsync(masterConnectionString,
                    $"SELECT COUNT(*) FROM sys.master_files WHERE physical_name = N'{escaped}';");
                Assert.Equal(0, Convert.ToInt32(rows[0][0]));
                // The files are on this machine only for LocalDB; a Docker server reports paths inside its container.
                if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBANONYMIZER_TEST_SQL")))
                {
                    Assert.False(File.Exists(file), $"File left on disk: {file}");
                }
            }
        }
        finally
        {
            if (!disposed)
            {
                await fixture.DisposeAsync();
            }
            foreach (var connection in connections)
            {
                await connection.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task Dispose_drops_the_other_databases_and_throws_when_one_drop_fails()
    {
        SkipWithoutServerConfiguration();
        var created = new List<string>();
        var dropped = new List<string>();
        Task Execute(string connectionString, string sql)
        {
            var name = NameIn(sql);
            if (IsCreate(sql))
            {
                created.Add(name);
                return Task.CompletedTask;
            }
            if (name == created[1])
            {
                throw new InvalidOperationException("cannot drop");
            }
            dropped.Add(name);
            return Task.CompletedTask;
        }
        var fixture = new SqlServerFixture(Execute, _ => false);
        await fixture.InitializeAsync();
        await fixture.CreateDatabaseAsync("Latin1_General_CS_AS");
        await fixture.CreateDatabaseAsync("Latin1_General_CS_AS");
        Assert.Equal(3, created.Count);

        var ex = await Assert.ThrowsAsync<AggregateException>(async () => await fixture.DisposeAsync());

        Assert.Single(ex.InnerExceptions);
        Assert.Contains(created[1], ex.InnerExceptions[0].Message);
        Assert.Equal(new[] { created[0], created[2] }, dropped);
    }

    [Fact]
    public async Task Dispose_retries_a_drop_that_fails_with_a_retryable_error_and_then_succeeds()
    {
        SkipWithoutServerConfiguration();
        var dropAttempts = 0;
        Task Execute(string connectionString, string sql)
        {
            if (!IsCreate(sql) && ++dropAttempts == 1)
            {
                throw new TimeoutException("retryable");
            }
            return Task.CompletedTask;
        }
        var fixture = new SqlServerFixture(Execute, e => e is TimeoutException);
        await fixture.InitializeAsync();

        await fixture.DisposeAsync();

        Assert.Equal(2, dropAttempts);
    }

    [Fact]
    public async Task Dispose_does_not_retry_an_error_that_is_not_retryable()
    {
        SkipWithoutServerConfiguration();
        var dropAttempts = 0;
        Task Execute(string connectionString, string sql)
        {
            if (IsCreate(sql))
            {
                return Task.CompletedTask;
            }
            dropAttempts++;
            throw new InvalidOperationException("permanent");
        }
        var fixture = new SqlServerFixture(Execute, _ => false);
        await fixture.InitializeAsync();

        await Assert.ThrowsAsync<AggregateException>(async () => await fixture.DisposeAsync());

        Assert.Equal(1, dropAttempts);
    }

    [Fact]
    public async Task Initialize_drops_the_tracked_database_and_rethrows_the_original_error_when_create_fails()
    {
        SkipWithoutServerConfiguration();
        var original = new InvalidOperationException("create failed");
        var dropped = new List<string>();
        var createdName = "";
        Task Execute(string connectionString, string sql)
        {
            if (IsCreate(sql))
            {
                createdName = NameIn(sql);
                throw original;
            }
            dropped.Add(NameIn(sql));
            return Task.CompletedTask;
        }
        var fixture = new SqlServerFixture(Execute, _ => false);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () => await fixture.InitializeAsync());

        Assert.Same(original, thrown);
        Assert.NotEqual("", createdName);
        Assert.Equal(new[] { createdName }, dropped);
    }

    [Fact]
    public async Task Initialize_rethrows_the_original_error_even_when_the_cleanup_drop_fails_too()
    {
        SkipWithoutServerConfiguration();
        var original = new InvalidOperationException("create failed");
        Task Execute(string connectionString, string sql) =>
            throw (IsCreate(sql) ? original : new InvalidOperationException("drop failed"));
        var fixture = new SqlServerFixture(Execute, _ => false);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(async () => await fixture.InitializeAsync());

        Assert.Same(original, thrown);
    }

    [Fact]
    public async Task A_process_that_exits_without_disposing_the_fixture_drops_its_database()
    {
        Assert.SkipWhen(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(ChildEnvironmentVariable)),
            "Running as the child process: do not start another child.");
        var fixture = new SqlServerFixture();
        await fixture.InitializeAsync();
        fixture.SkipIfUnavailable();
        var outputFile = Path.Combine(Path.GetTempPath(), $"fixture-child-{Guid.NewGuid():N}.txt");
        try
        {
            // The test assembly is its own executable: run only the child test in a new process.
            var start = new ProcessStartInfo(Environment.ProcessPath!)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            start.ArgumentList.Add("-explicit");
            start.ArgumentList.Add("on");
            start.ArgumentList.Add("-method");
            start.ArgumentList.Add($"{typeof(SqlServerFixtureTests).FullName}.{nameof(Child_creates_a_fixture_and_exits_without_disposing)}");
            start.Environment[ChildEnvironmentVariable] = outputFile;
            using (var process = Process.Start(start)!)
            {
                var stdout = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
                var stderr = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
                timeout.CancelAfter(TimeSpan.FromMinutes(2));
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(entireProcessTree: true);
                    throw;
                }
                Assert.True(File.Exists(outputFile), $"The child did not run its test. Exit {process.ExitCode}. {await stdout} {await stderr}");
            }
            var childName = (await File.ReadAllTextAsync(outputFile, TestContext.Current.CancellationToken)).Trim();
            Assert.StartsWith("DBAnonymizerTests_", childName);

            var master = new SqlConnectionStringBuilder(fixture.ConnectionString) { InitialCatalog = "master" }.ConnectionString;
            var rows = await fixture.QueryInAsync(master, $"SELECT DB_ID(N'{childName}');");
            Assert.Null(rows[0][0]);
        }
        finally
        {
            File.Delete(outputFile);
            await fixture.DisposeAsync();
        }
    }

    [Fact]
    public async Task Initialize_drops_the_tracked_database_when_LocalDB_cannot_be_used_and_skips()
    {
        Assert.SkipWhen(!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBANONYMIZER_TEST_SQL")),
            "The skip path is only taken for LocalDB.");
        Assert.SkipUnless(OperatingSystem.IsWindows(), "LocalDB is Windows only.");
        var probe = new SqlServerFixture();
        await probe.InitializeAsync();
        var available = probe.SkipReason == null;
        await probe.DisposeAsync();
        Assert.SkipUnless(available, "LocalDB is not available.");
        var dropped = new List<string>();
        var createdName = "";
        async Task Execute(string connectionString, string sql)
        {
            if (IsCreate(sql))
            {
                createdName = NameIn(sql);
                // A real SqlException (divide by zero) from the real server.
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                await using var command = new SqlCommand("SELECT 1/0;", connection);
                await command.ExecuteScalarAsync();
            }
            dropped.Add(NameIn(sql));
        }
        var fixture = new SqlServerFixture(Execute, _ => false);

        await fixture.InitializeAsync();

        Assert.NotNull(fixture.SkipReason);
        Assert.NotEqual("", createdName);
        Assert.Equal(new[] { createdName }, dropped);
    }

    [Fact]
    public async Task The_retry_check_accepts_no_error_that_is_not_a_lock_error()
    {
        Assert.False(SqlServerFixture.IsRetryableDropError(new InvalidOperationException("x")));
        Assert.SkipWhen(!OperatingSystem.IsWindows() && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBANONYMIZER_TEST_SQL")),
            "No SQL Server to produce a real SqlException.");
        var fixture = new SqlServerFixture();
        await fixture.InitializeAsync();
        fixture.SkipIfUnavailable();
        try
        {
            var ex = await Assert.ThrowsAsync<SqlException>(() => fixture.QueryAsync("SELECT 1/0;"));
            Assert.Equal(8134, ex.Number);
            Assert.False(SqlServerFixture.IsRetryableDropError(ex));
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    /// <summary>Run only by the test above, in a child process: creates a database and ends without disposing the fixture.</summary>
    [Fact(Explicit = true)]
    public async Task Child_creates_a_fixture_and_exits_without_disposing()
    {
        var outputFile = Environment.GetEnvironmentVariable(ChildEnvironmentVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(outputFile), "Run only by the parent test, in a child process.");
        var fixture = new SqlServerFixture();
        await fixture.InitializeAsync();
        var name = new SqlConnectionStringBuilder(fixture.ConnectionString).InitialCatalog;
        await File.WriteAllTextAsync(outputFile, name, TestContext.Current.CancellationToken);
    }

    // The fakes need no real server, but the fixture skips before using them without Windows or a configured server.
    private static void SkipWithoutServerConfiguration() =>
        Assert.SkipWhen(
            !OperatingSystem.IsWindows() && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBANONYMIZER_TEST_SQL")),
            "No SQL Server configuration: the fixture would skip before using the fake.");

    private static bool IsCreate(string sql) => sql.StartsWith("CREATE DATABASE", StringComparison.Ordinal);

    private static string NameIn(string sql) => Regex.Match(sql, @"DBAnonymizerTests_[0-9a-f]{32}").Value;
}
