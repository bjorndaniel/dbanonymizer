using System.Net;
namespace DBAnonymizer.Tests;

/// <summary>Runs the anonymizer against a real SQL Server (see <see cref="SqlServerFixture"/>).</summary>
public class AnonymizerServiceIntegrationTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _db;
    private readonly List<string> _messages = new();
    private readonly AnonymizerService _service;

    public AnonymizerServiceIntegrationTests(SqlServerFixture db)
    {
        _db = db;
        var messageService = new MessageService();
        messageService.MessageReceived += (_, e) =>
        {
            lock (_messages)
            {
                _messages.Add(e.Message);
            }
            return Task.CompletedTask;
        };
        _messageService = messageService;
        _service = CreateService(messageService);
    }

    private readonly MessageService _messageService;

    private static AnonymizerService CreateService(MessageService messageService, AnonymizerOptions? options = null, RunLimiter? limiter = null)
    {
        var wrapped = Microsoft.Extensions.Options.Options.Create(options ?? new AnonymizerOptions());
        return new AnonymizerService(messageService, wrapped, limiter ?? new RunLimiter(wrapped))
        {
            GeneratorFactory = () => new FakePersonGenerator(seed: 123)
        };
    }

    private string Messages => string.Join("\n", _messages);

    private static string UniqueTable(string prefix) => $"{prefix}_{Guid.NewGuid():N}"[..30];

    private static ReplaceObject Replace(string table, string column, string type, bool replaceEmpty = false, params string[] keep) => new()
    {
        TableName = $"dbo.{table}",
        ColumnName = column,
        ReplaceType = type,
        ReplaceEmptyValues = replaceEmpty,
        ValuesToKeep = keep.Select(x => new ItemToKeep { Value = x }).ToList()
    };

    [Fact]
    public async Task Replaces_values_with_one_person_per_row_and_keeps_empty_and_kept_values()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("People");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int IDENTITY PRIMARY KEY, FirstName nvarchar(50) NULL, LastName nvarchar(50) NULL, Email nvarchar(100) NULL);
            INSERT INTO dbo.[{table}] (FirstName, LastName, Email) VALUES
                (N'ORIGINAL', N'ORIGINAL', N'original1@real.se'),
                (N'ORIGINAL', N'ORIGINAL', NULL),
                (N'ORIGINAL', N'ORIGINAL', N''),
                (N'ORIGINAL', N'ORIGINAL', N'admin@corp.se'),
                (N'ORIGINAL', N'ORIGINAL', N'original2@real.se');
            """);

        var ok = await _service.ExecuteReplaceAsync(new[]
        {
            Replace(table, "FirstName", ReplaceTypes.FirstName),
            Replace(table, "LastName", ReplaceTypes.LastName),
            // Different keep list than the name columns: rows must still line up.
            Replace(table, "Email", ReplaceTypes.Email, keep: "ADMIN@corp.se")
        }, _db.ConnectionString, TestContext.Current.CancellationToken);

        Assert.True(ok, string.Join("\n", _messages));
        var rows = await _db.QueryAsync($"SELECT FirstName, LastName, Email FROM dbo.[{table}] ORDER BY Id");
        Assert.All(rows, r => Assert.NotEqual("ORIGINAL", r[0]));
        Assert.All(rows, r => Assert.NotEqual("ORIGINAL", r[1]));
        Assert.Null(rows[1][2]);
        Assert.Equal("", rows[2][2]);
        // Keep values follow the column's (case-insensitive) collation.
        Assert.Equal("admin@corp.se", rows[3][2]);
        foreach (var row in new[] { rows[0], rows[4] })
        {
            var expectedStart = $"{FakePersonGenerator.ToAscii((string)row[0]!)}.{FakePersonGenerator.ToAscii((string)row[1]!)}";
            Assert.StartsWith(expectedStart, (string)row[2]!);
            Assert.EndsWith("@example.com", (string)row[2]!);
        }
    }

    [Fact]
    public async Task Fills_empty_values_when_asked_to()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Empty");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Phone varchar(30) NULL);
            INSERT INTO dbo.[{table}] VALUES (1, NULL), (2, ''), (3, '0701234567');
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[] { Replace(table, "Phone", ReplaceTypes.PhoneNumber, replaceEmpty: true) }, _db.ConnectionString, TestContext.Current.CancellationToken));

        var rows = await _db.QueryAsync($"SELECT Phone FROM dbo.[{table}]");
        Assert.All(rows, r => Assert.False(string.IsNullOrEmpty((string?)r[0])));
        Assert.DoesNotContain(rows, r => (string?)r[0] == "0701234567");
    }

    [Fact]
    public async Task Personal_numbers_are_official_test_numbers()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Pnr");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Pnr char(13) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, '19800101-0000'), (2, '19800101-0000'), (3, '19800101-0000');
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[] { Replace(table, "Pnr", ReplaceTypes.PersonalNumber) }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

        var testNumbers = FakePersonGenerator.TestPersonalNumbers.ToHashSet();
        var rows = await _db.QueryAsync($"SELECT Pnr FROM dbo.[{table}]");
        Assert.All(rows, r => Assert.Contains((string)r[0]!, testNumbers));
        Assert.Equal(3, rows.Select(r => r[0]).Distinct().Count());
    }

    [Fact]
    public async Task Works_on_tables_without_a_primary_key_and_with_a_composite_key()
    {
        _db.SkipIfUnavailable();
        var heap = UniqueTable("Heap");
        var composite = UniqueTable("Composite");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{heap}] (Name nvarchar(100) NOT NULL);
            INSERT INTO dbo.[{heap}] VALUES (N'ORIGINAL'), (N'ORIGINAL'), (N'ORIGINAL');
            CREATE TABLE dbo.[{composite}] (A int NOT NULL, B int NOT NULL, Name nvarchar(100) NOT NULL, PRIMARY KEY (A, B));
            INSERT INTO dbo.[{composite}] VALUES (1, 1, N'ORIGINAL'), (1, 2, N'ORIGINAL'), (2, 1, N'ORIGINAL');
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[]
        {
            Replace(heap, "Name", ReplaceTypes.FirstAndLastName),
            Replace(composite, "Name", ReplaceTypes.FirstAndLastName)
        }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

        foreach (var table in new[] { heap, composite })
        {
            var rows = await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]");
            Assert.Equal(3, rows.Count);
            Assert.All(rows, r => Assert.Contains(" ", (string)r[0]!));
        }
    }

    [Fact]
    public async Task Cuts_values_to_the_column_length()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Short");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Email char(8) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, 'a@b.se'), (2, 'c@d.se');
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[] { Replace(table, "Email", ReplaceTypes.Email) }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

        var rows = await _db.QueryAsync($"SELECT Email FROM dbo.[{table}]");
        Assert.All(rows, r => Assert.Equal(8, ((string)r[0]!).Length));
        Assert.Contains(_messages, m => m.Contains("cut off"));
    }

    [Fact]
    public async Task Skipped_entries_stop_the_run_unless_allowed()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Mixed");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Age int NOT NULL, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, 42, N'ORIGINAL');
            """);
        var list = new[]
        {
            Replace(table, "Age", ReplaceTypes.FirstName),
            Replace(table, "Name", ReplaceTypes.FirstName)
        };

        Assert.False(await _service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken));
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]")).Single()[0]);
        Assert.Contains(_messages, m => m.StartsWith("Nothing was changed"));

        Assert.True(await _service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken, allowSkipped: true));

        var row = (await _db.QueryAsync($"SELECT Age, Name FROM dbo.[{table}]")).Single();
        Assert.Equal(42, row[0]);
        Assert.NotEqual("ORIGINAL", row[1]);
        Assert.Contains(_messages, m => m.Contains("only text columns"));
    }

    [Fact]
    public async Task Generated_emails_satisfy_a_unique_index()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Unique");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int IDENTITY PRIMARY KEY, Email nvarchar(100) NOT NULL, Username nvarchar(100) NOT NULL);
            INSERT INTO dbo.[{table}] (Email, Username)
            SELECT TOP (25000) CONCAT(N'user', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), N'@real.se'), CONCAT(N'user', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)))
            FROM sys.all_objects a CROSS JOIN sys.all_objects b;
            CREATE UNIQUE INDEX UX_Email ON dbo.[{table}] (Email);
            CREATE UNIQUE INDEX UX_Username ON dbo.[{table}] (Username);
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[]
        {
            Replace(table, "Email", ReplaceTypes.Email),
            Replace(table, "Username", ReplaceTypes.Username)
        }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

        var count = (await _db.QueryAsync($"SELECT COUNT(*) FROM dbo.[{table}] WHERE Email LIKE N'%@real.se'")).Single()[0];
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Rolls_back_every_table_when_one_fails()
    {
        _db.SkipIfUnavailable();
        var first = UniqueTable("First");
        var second = UniqueTable("Second");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{first}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{first}] VALUES (1, N'ORIGINAL');
            CREATE TABLE dbo.[{second}] (Id int PRIMARY KEY, Email nvarchar(100) NOT NULL CHECK (Email LIKE N'%@corp.se'));
            INSERT INTO dbo.[{second}] VALUES (1, N'someone@corp.se');
            """);

        var ok = await _service.ExecuteReplaceAsync(new[]
        {
            Replace(first, "Name", ReplaceTypes.FirstName),
            Replace(second, "Email", ReplaceTypes.Email)
        }, _db.ConnectionString, TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{first}]")).Single()[0]);
        Assert.Equal("someone@corp.se", (await _db.QueryAsync($"SELECT Email FROM dbo.[{second}]")).Single()[0]);
        Assert.Contains(_messages, m => m.Contains("rolled back"));
    }

    [Fact]
    public async Task Cancelling_rolls_back()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Cancel");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL');
            """);
        using var cancellation = new CancellationTokenSource();
        var messageService = new MessageService();
        // Cancel as soon as the run starts generating values.
        messageService.MessageReceived += (_, e) =>
        {
            if (e.Message.StartsWith("Generating"))
            {
                cancellation.Cancel();
            }
            return Task.CompletedTask;
        };
        var messages = new List<string>();
        messageService.MessageReceived += (_, e) =>
        {
            messages.Add(e.Message);
            return Task.CompletedTask;
        };
        var service = CreateService(messageService);

        Assert.False(await service.ExecuteReplaceAsync(new[] { Replace(table, "Name", ReplaceTypes.FirstName) }, _db.ConnectionString, cancellation.Token));
        Assert.Contains("Cancelled, all changes were rolled back.", messages);
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]")).Single()[0]);
    }

    [Fact]
    public async Task Tables_that_differ_only_in_case_are_both_anonymized_in_a_case_sensitive_database()
    {
        _db.SkipIfUnavailable();
        var connectionString = await _db.CreateDatabaseAsync("Latin1_General_CS_AS");
        await _db.ExecuteInAsync(connectionString, """
            CREATE TABLE dbo.Users (Id int PRIMARY KEY, Email nvarchar(100) NOT NULL, email nvarchar(100) NOT NULL);
            CREATE TABLE dbo.users (Id int PRIMARY KEY, Email nvarchar(100) NOT NULL);
            INSERT INTO dbo.Users VALUES (1, N'real1@real.se', N'real2@real.se');
            INSERT INTO dbo.users VALUES (1, N'real3@real.se');
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[]
        {
            new ReplaceObject { TableName = "dbo.Users", ColumnName = "Email", ReplaceType = ReplaceTypes.Email },
            new ReplaceObject { TableName = "dbo.Users", ColumnName = "email", ReplaceType = ReplaceTypes.Email },
            new ReplaceObject { TableName = "dbo.users", ColumnName = "Email", ReplaceType = ReplaceTypes.Email }
        }, connectionString, TestContext.Current.CancellationToken), Messages);

        var upper = (await _db.QueryInAsync(connectionString, "SELECT Email, email FROM dbo.Users")).Single();
        var lower = (await _db.QueryInAsync(connectionString, "SELECT Email FROM dbo.users")).Single();
        Assert.All(new[] { upper[0], upper[1], lower[0] }, v => Assert.EndsWith("@example.com", (string)v!));
    }

    [Fact]
    public async Task Tables_with_row_level_security_are_skipped()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Rls");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL'), (2, N'ORIGINAL');
            """);
        await _db.ExecuteAsync($"CREATE FUNCTION dbo.[fn_{table}](@Id int) RETURNS TABLE WITH SCHEMABINDING AS RETURN SELECT 1 AS ok WHERE @Id = 1;");
        await _db.ExecuteAsync($"CREATE SECURITY POLICY [p_{table}] ADD FILTER PREDICATE dbo.[fn_{table}](Id) ON dbo.[{table}] WITH (STATE = ON);");

        var list = new[] { Replace(table, "Name", ReplaceTypes.FirstName) };
        var preview = await _service.PreviewReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken);
        Assert.Contains("row-level security", preview.Skipped.Single().Reason);

        Assert.False(await _service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken, allowSkipped: true));
        await _db.ExecuteAsync($"ALTER SECURITY POLICY [p_{table}] WITH (STATE = OFF);");
        Assert.All(await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]"), r => Assert.Equal("ORIGINAL", r[0]));
    }

    [Fact]
    public async Task Tables_without_personal_numbers_do_not_use_up_the_test_numbers()
    {
        _db.SkipIfUnavailable();
        var big = UniqueTable("Big");
        var pnr = UniqueTable("Pnr");
        // Leaves 500 unused numbers, so a run that wasted numbers on this table would
        // have to reuse some for the 2000 rows that need them.
        var bigRows = FakePersonGenerator.TestPersonalNumbers.Count - 500;
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{big}] (Id int IDENTITY PRIMARY KEY, Email nvarchar(100) NOT NULL);
            INSERT INTO dbo.[{big}] (Email) SELECT TOP ({bigRows}) N'real@real.se' FROM sys.all_objects a CROSS JOIN sys.all_objects b;
            CREATE TABLE dbo.[{pnr}] (Id int IDENTITY PRIMARY KEY, Pnr char(13) NOT NULL);
            INSERT INTO dbo.[{pnr}] (Pnr) SELECT TOP (2000) CONCAT('1980', RIGHT(CONCAT('0000', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), 4), '-0000') FROM sys.all_objects;
            CREATE UNIQUE INDEX UX_Pnr ON dbo.[{pnr}] (Pnr);
            """);

        Assert.True(await _service.ExecuteReplaceAsync(new[]
        {
            Replace(big, "Email", ReplaceTypes.Email),
            Replace(pnr, "Pnr", ReplaceTypes.PersonalNumber)
        }, _db.ConnectionString, TestContext.Current.CancellationToken), Messages);
        Assert.DoesNotContain(_messages, m => m.Contains("repeat"));
    }

    [Fact]
    public async Task Preview_reports_rows_skipped_entries_and_warnings_without_changing_anything()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Preview");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL, Age int NOT NULL,
                ValidFrom datetime2 GENERATED ALWAYS AS ROW START NOT NULL, ValidTo datetime2 GENERATED ALWAYS AS ROW END NOT NULL,
                PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo))
                WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.[{table}_h]));
            INSERT INTO dbo.[{table}] (Id, Name, Age) VALUES (1, N'ORIGINAL', 1), (2, N'ORIGINAL', 2);
            """);
        await _db.ExecuteAsync($"CREATE TRIGGER dbo.[tr_{table}] ON dbo.[{table}] AFTER UPDATE AS SET NOCOUNT ON;");

        var preview = await _service.PreviewReplaceAsync(new[]
        {
            Replace(table, "Name", ReplaceTypes.FirstName),
            Replace(table, "Age", ReplaceTypes.FirstName)
        }, _db.ConnectionString, TestContext.Current.CancellationToken);

        Assert.Null(preview.Error);
        var tablePreview = preview.Tables.Single();
        Assert.Equal(2, tablePreview.Rows);
        Assert.Equal(new[] { "Name" }, tablePreview.Columns);
        Assert.Equal("Age", preview.Skipped.Single().Entry.ColumnName);
        Assert.Contains(preview.Warnings, w => w.Contains("history table"));
        Assert.Contains(preview.Warnings, w => w.Contains("1 enabled trigger(s)"));
        Assert.All(await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]"), r => Assert.Equal("ORIGINAL", r[0]));
    }

    [Fact]
    public async Task Runs_over_the_row_limit_are_refused()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Limit");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL'), (2, N'ORIGINAL'), (3, N'ORIGINAL');
            """);
        var service = CreateService(_messageService, new AnonymizerOptions { MaxRowsPerRun = 2 });
        var list = new[] { Replace(table, "Name", ReplaceTypes.FirstName) };

        var preview = await service.PreviewReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken);
        Assert.Contains("at most 2 rows", preview.Error);

        Assert.False(await service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken));
        Assert.All(await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]"), r => Assert.Equal("ORIGINAL", r[0]));
        Assert.Contains(_messages, m => m.Contains("at most 2 rows"));
    }

    [Fact]
    public async Task Row_limit_counts_rows_of_earlier_tables_in_the_same_run()
    {
        _db.SkipIfUnavailable();
        var first = UniqueTable("LimitA");
        var second = UniqueTable("LimitB");
        foreach (var table in new[] { first, second })
        {
            await _db.ExecuteAsync($"""
                CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
                INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL'), (2, N'ORIGINAL');
                """);
        }
        // Each table alone (2 rows) is under the limit; together (4 rows) they are over it.
        var service = CreateService(_messageService, new AnonymizerOptions { MaxRowsPerRun = 3 });
        var list = new[] { Replace(first, "Name", ReplaceTypes.FirstName), Replace(second, "Name", ReplaceTypes.FirstName) };

        Assert.False(await service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken));

        foreach (var table in new[] { first, second })
        {
            Assert.All(await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]"), r => Assert.Equal("ORIGINAL", r[0]));
        }
        Assert.Contains(_messages, m => m.Contains("at most 3 rows"));
    }

    [Fact]
    public async Task Runs_wait_for_a_free_slot_on_the_server()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Slots");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL');
            """);
        var options = new AnonymizerOptions { MaxConcurrentRuns = 1 };
        using var limiter = new RunLimiter(Microsoft.Extensions.Options.Options.Create(options));
        var service = CreateService(_messageService, options, limiter);
        var list = new[] { Replace(table, "Name", ReplaceTypes.FirstName) };

        Assert.True(limiter.TryEnter());
        Assert.False(await service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken));
        Assert.Contains(_messages, m => m.StartsWith("Too many anonymizations"));

        limiter.Exit();
        Assert.True(await service.ExecuteReplaceAsync(list, _db.ConnectionString, TestContext.Current.CancellationToken), Messages);
    }

    [Fact]
    public async Task Restricted_servers_refuse_local_connections()
    {
        _db.SkipIfUnavailable();
        var service = CreateService(_messageService, new AnonymizerOptions { RestrictConnections = true });

        var result = await service.ConnectToDatabaseAsync(_db.ConnectionString);

        Assert.False(result.Connected);
        Assert.Contains(_messages, m => m.Contains("not allowed"));
        Assert.False(await service.ExecuteReplaceAsync(new[] { Replace("x", "y", ReplaceTypes.Email) }, _db.ConnectionString, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Connect_reports_server_and_database()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Connect");
        await _db.ExecuteAsync($"CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY);");

        var result = await _service.ConnectToDatabaseAsync(_db.ConnectionString);

        Assert.True(result.Connected);
        Assert.Equal(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_db.ConnectionString).InitialCatalog, result.Database);
        Assert.False(string.IsNullOrEmpty(result.Server));
        Assert.Contains($"dbo.{table}", result.Tables);
    }

    [Fact]
    public async Task A_failed_commit_is_reported_as_unknown_not_as_rolled_back()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Commit");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL');
            """);
        var appName = $"commit-test-{Guid.NewGuid():N}";
        var connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_db.ConnectionString) { ApplicationName = appName, Pooling = false }.ConnectionString;
        var messageService = new MessageService();
        var messages = new List<string>();
        messageService.MessageReceived += (_, e) =>
        {
            messages.Add(e.Message);
            // The last table is done and the commit comes next: kill the session now.
            if (e.Message.StartsWith("Anonymized"))
            {
                using var killer = new Microsoft.Data.SqlClient.SqlConnection(_db.ConnectionString);
                killer.Open();
                using var find = new Microsoft.Data.SqlClient.SqlCommand("SELECT session_id FROM sys.dm_exec_sessions WHERE program_name = @app", killer);
                find.Parameters.AddWithValue("@app", appName);
                var sessionId = (short)find.ExecuteScalar()!;
                using var kill = new Microsoft.Data.SqlClient.SqlCommand($"KILL {sessionId}", killer);
                kill.ExecuteNonQuery();
            }
            return Task.CompletedTask;
        };
        var service = CreateService(messageService);

        Assert.False(await service.ExecuteReplaceAsync(new[] { Replace(table, "Name", ReplaceTypes.FirstName) }, connectionString, TestContext.Current.CancellationToken));

        Assert.Contains(messages, m => m.StartsWith("The commit failed") && m.Contains("may or may not have been saved"));
        Assert.DoesNotContain(messages, m => m.Contains("rolled back"));
        // A killed session is rolled back by the server.
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]")).Single()[0]);
    }

    [Fact]
    public async Task Preview_of_current_values_works_for_any_column_type()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Types");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Picture image NULL, Data varbinary(max) NULL, Place geography NULL, Notes ntext NULL, Name nvarchar(50) NULL);
            INSERT INTO dbo.[{table}] VALUES (1, NULL, NULL, NULL, N'', N''),
                (2, 0x0102FF, 0x{new string('A', 100)}, geography::Point(59.33, 18.07, 4326), N'Some notes', N'Emma');
            """);

        async Task<string> Before(string column) =>
            (await _service.ShowExampleAsync(ReplaceTypes.FirstName, column, $"dbo.{table}", _db.ConnectionString)).before;

        Assert.Equal("0x0102FF", await Before("Picture"));
        Assert.Equal("0x" + new string('A', 64) + "...", await Before("Data"));
        Assert.StartsWith("POINT (18.07 59.33", await Before("Place"));
        Assert.Equal("Some notes", await Before("Notes"));
        Assert.Equal("Emma", await Before("Name"));
    }

    [Fact]
    public async Task Schema_names_with_dots_work_and_ambiguous_names_are_skipped()
    {
        _db.SkipIfUnavailable();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var dotted = $"a{suffix}.b";
        await _db.ExecuteAsync($"EXEC('CREATE SCHEMA [{dotted}]'); EXEC('CREATE SCHEMA [a{suffix}]');");
        await _db.ExecuteAsync($"""
            CREATE TABLE [{dotted}].[T] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO [{dotted}].[T] VALUES (1, N'ORIGINAL');
            CREATE TABLE [{dotted}].[U] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            CREATE TABLE [a{suffix}].[b.U] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            """);

        var columns = await _service.GetColumnsAsync($"{dotted}.T", _db.ConnectionString);
        Assert.Contains(columns, c => c.Name == "Name");

        var preview = await _service.PreviewReplaceAsync(new[]
        {
            new ReplaceObject { TableName = $"{dotted}.T", ColumnName = "Name", ReplaceType = ReplaceTypes.FirstName },
            new ReplaceObject { TableName = $"{dotted}.U", ColumnName = "Name", ReplaceType = ReplaceTypes.FirstName }
        }, _db.ConnectionString, TestContext.Current.CancellationToken);
        Assert.Equal($"{dotted}.T", preview.Tables.Single().TableName);
        Assert.Contains("matches more than one table", preview.Skipped.Single().Reason);

        Assert.True(await _service.ExecuteReplaceAsync(new[]
        {
            new ReplaceObject { TableName = $"{dotted}.T", ColumnName = "Name", ReplaceType = ReplaceTypes.FirstName }
        }, _db.ConnectionString, TestContext.Current.CancellationToken), Messages);
        Assert.NotEqual("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM [{dotted}].[T]")).Single()[0]);
    }

    [Fact]
    public async Task SqlClient_connects_with_a_pinned_address_and_the_name_for_the_certificate()
    {
        _db.SkipIfUnavailable();
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_db.ConnectionString);
        string host, suffix;
        try
        {
            (host, suffix) = ConnectionGuard.ParseDataSource(builder.DataSource);
        }
        catch (ConnectionRejectedException)
        {
            Assert.Skip("The test server is not reached over TCP (e.g. LocalDB).");
            return;
        }
        var addresses = IPAddress.TryParse(host, out var literal) ? new[] { literal } : await Dns.GetHostAddressesAsync(host, TestContext.Current.CancellationToken);
        builder.DataSource = ConnectionGuard.PinDataSource(ConnectionGuard.SelectAddress(addresses), suffix);
        builder.HostNameInCertificate = host;

        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        Assert.Equal(System.Data.ConnectionState.Open, connection.State);
    }

    [Fact]
    public async Task GetColumns_returns_types_lengths_and_computed_columns()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Columns");
        await _db.ExecuteAsync($"CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(40), Notes varchar(max), Upper AS UPPER(Name));");

        var columns = await _service.GetColumnsAsync($"dbo.{table}", _db.ConnectionString);

        Assert.Equal(new[]
        {
            new ColumnInfo("Id", "int", null),
            new ColumnInfo("Name", "nvarchar", 40),
            new ColumnInfo("Notes", "varchar", -1),
            new ColumnInfo("Upper", "nvarchar", 40, IsComputed: true)
        }, columns);
    }
}
