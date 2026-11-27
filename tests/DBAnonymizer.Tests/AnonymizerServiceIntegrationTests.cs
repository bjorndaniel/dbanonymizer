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
        _service = new AnonymizerService(messageService) { GeneratorFactory = () => new FakePersonGenerator(seed: 123) };
    }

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

        var ok = await _service.ExecuteReplace(new[]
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

        Assert.True(await _service.ExecuteReplace(new[] { Replace(table, "Phone", ReplaceTypes.PhoneNumber, replaceEmpty: true) }, _db.ConnectionString, TestContext.Current.CancellationToken));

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

        Assert.True(await _service.ExecuteReplace(new[] { Replace(table, "Pnr", ReplaceTypes.PersonalNumber) }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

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

        Assert.True(await _service.ExecuteReplace(new[]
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

        Assert.True(await _service.ExecuteReplace(new[] { Replace(table, "Email", ReplaceTypes.Email) }, _db.ConnectionString, TestContext.Current.CancellationToken), string.Join("\n", _messages));

        var rows = await _db.QueryAsync($"SELECT Email FROM dbo.[{table}]");
        Assert.All(rows, r => Assert.Equal(8, ((string)r[0]!).Length));
        Assert.Contains(_messages, m => m.Contains("cut off"));
    }

    [Fact]
    public async Task Skips_columns_that_are_not_text_and_runs_the_rest()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Mixed");
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Age int NOT NULL, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, 42, N'ORIGINAL');
            """);

        Assert.True(await _service.ExecuteReplace(new[]
        {
            Replace(table, "Age", ReplaceTypes.FirstName),
            Replace(table, "Name", ReplaceTypes.FirstName)
        }, _db.ConnectionString, TestContext.Current.CancellationToken));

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

        Assert.True(await _service.ExecuteReplace(new[]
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

        var ok = await _service.ExecuteReplace(new[]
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
        var service = new AnonymizerService(messageService);

        Assert.False(await service.ExecuteReplace(new[] { Replace(table, "Name", ReplaceTypes.FirstName) }, _db.ConnectionString, cancellation.Token));
        Assert.Contains("Cancelled, all changes were rolled back.", messages);
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]")).Single()[0]);
    }

    [Fact]
    public async Task GetColumns_returns_types_lengths_and_computed_columns()
    {
        _db.SkipIfUnavailable();
        var table = UniqueTable("Columns");
        await _db.ExecuteAsync($"CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(40), Notes varchar(max), Upper AS UPPER(Name));");

        var columns = await _service.GetColumns($"dbo.{table}", _db.ConnectionString);

        Assert.Equal(new[]
        {
            new ColumnInfo("Id", "int", null),
            new ColumnInfo("Name", "nvarchar", 40),
            new ColumnInfo("Notes", "varchar", -1),
            new ColumnInfo("Upper", "nvarchar", 40, IsComputed: true)
        }, columns);
    }
}
