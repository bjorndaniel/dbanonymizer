using AngleSharp.Dom;
using Blazored.LocalStorage;
using Blazored.Modal;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Index = DBAnonymizer.Pages.Index;

namespace DBAnonymizer.Tests;

/// <summary>
/// Drives the main page against a real database. The browser's prompt() is faked, so
/// each test decides what the user types into the confirmation.
/// </summary>
public sealed class IndexPageTests : IClassFixture<SqlServerFixture>, IDisposable
{
    private readonly SqlServerFixture _db;
    private readonly BunitContext _context = new();

    public IndexPageTests(SqlServerFixture db)
    {
        _db = db;
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddBlazoredModal();
        _context.Services.AddBlazoredLocalStorage();
        _context.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new AnonymizerOptions()));
        _context.Services.AddSingleton<RunLimiter>();
        _context.Services.AddScoped<MessageService>();
        _context.Services.AddScoped<AnonymizerService>();
        _context.Services.AddScoped<ConfigStore>();
    }

    public void Dispose() => _context.Dispose();

    private string DatabaseName => new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_db.ConnectionString).InitialCatalog;

    private static IElement Button(IRenderedComponent<Index> page, string text) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == text);

    private async Task<(IRenderedComponent<Index> Page, string Table)> PageWithReplaceList()
    {
        var table = $"Ui_{Guid.NewGuid():N}"[..30];
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL, Email nvarchar(100) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'ORIGINAL', N'real@real.se');
            """);

        var page = _context.Render<Index>();
        await page.Find("#connectionString").ChangeAsync(new() { Value = _db.ConnectionString });
        await Button(page, "Connect").ClickAsync(new());
        page.WaitForAssertion(() => page.FindAll("td").Single(td => td.TextContent.Trim() == $"dbo.{table}"), TimeSpan.FromSeconds(30));

        await page.FindAll("td").Single(td => td.TextContent.Trim() == $"dbo.{table}").ClickAsync(new());
        foreach (var (column, type) in new[] { ("Name", ReplaceTypes.FirstName), ("Email", ReplaceTypes.Email) })
        {
            page.WaitForAssertion(() => page.FindAll("td").Single(td => td.TextContent.Trim().StartsWith($"{column} ")), TimeSpan.FromSeconds(30));
            await page.FindAll("td").Single(td => td.TextContent.Trim().StartsWith($"{column} ")).ClickAsync(new());
            await page.FindAll("a.dropdown-item").First(a => a.TextContent.Trim().StartsWith(type)).ClickAsync(new());
            await page.Find("button.btn-success.w-100").ClickAsync(new());
        }
        Assert.False(Button(page, "Execute").HasAttribute("disabled"));
        return (page, table);
    }

    [Fact]
    public async Task Execute_is_disabled_until_connected_and_after_the_connection_string_changes()
    {
        _db.SkipIfUnavailable();
        var fresh = _context.Render<Index>();
        Assert.True(Button(fresh, "Execute").HasAttribute("disabled"));

        var (page, _) = await PageWithReplaceList();
        Assert.Contains(DatabaseName, page.Markup);

        await page.Find("#connectionString").ChangeAsync(new() { Value = _db.ConnectionString + ";Application Name=Other" });
        Assert.True(Button(page, "Execute").HasAttribute("disabled"));
        Assert.Contains("The connection string has changed", page.Markup);
    }

    [Fact]
    public async Task Buttons_are_disabled_while_a_run_is_in_progress()
    {
        _db.SkipIfUnavailable();
        var (page, table) = await PageWithReplaceList();
        _context.JSInterop.Setup<string?>("prompt", _ => true).SetResult(null);

        // Hold an exclusive lock on the table, so the run blocks while it checks the list.
        await using var blocker = new Microsoft.Data.SqlClient.SqlConnection(_db.ConnectionString);
        await blocker.OpenAsync(Xunit.TestContext.Current.CancellationToken);
        await using var transaction = blocker.BeginTransaction();
        await using (var lockCommand = new Microsoft.Data.SqlClient.SqlCommand($"SELECT COUNT(*) FROM dbo.[{table}] WITH (TABLOCKX, HOLDLOCK);", blocker, transaction))
        {
            await lockCommand.ExecuteScalarAsync(Xunit.TestContext.Current.CancellationToken);
        }

        // Not awaited yet: the click only completes once the run gets past the lock.
        var click = Button(page, "Execute").ClickAsync(new());

        page.WaitForAssertion(() => Assert.Contains("Checking the replace list...", page.Markup), TimeSpan.FromSeconds(30));
        Assert.True(Button(page, "Execute").HasAttribute("disabled"));
        Assert.True(Button(page, "Connect").HasAttribute("disabled"));
        Assert.True(Button(page, "Load config").HasAttribute("disabled"));
        Assert.Empty(_context.JSInterop.Invocations["prompt"]);

        await transaction.RollbackAsync(Xunit.TestContext.Current.CancellationToken);
        await click.WaitAsync(TimeSpan.FromSeconds(30), Xunit.TestContext.Current.CancellationToken);
        page.WaitForAssertion(() => Assert.False(Button(page, "Execute").HasAttribute("disabled")), TimeSpan.FromSeconds(30));
        Assert.Single(_context.JSInterop.Invocations["prompt"]);
    }

    [Fact]
    public void A_broken_saved_config_is_reported_and_the_page_still_works()
    {
        _context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult("{ broken");

        var page = _context.Render<Index>();

        page.WaitForAssertion(() => Assert.Contains("The saved configs could not be read", page.Markup), TimeSpan.FromSeconds(10));
        Assert.Contains("No saved configs", page.Markup);
    }

    [Fact]
    public async Task Saved_configs_can_be_deleted()
    {
        var configs = new DBAnonymizerConfigs
        {
            Configs =
            {
                new DBAnonymizerConfig { Name = "Keep me" },
                new DBAnonymizerConfig { Name = "Delete me" }
            }
        };
        var stored = JsonSerializer.Serialize(configs);
        _context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(stored);
        _context.JSInterop.SetupVoid("localStorage.setItem", _ => true).SetVoidResult();
        _context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);

        var page = _context.Render<Index>();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("a.config-delete").Count), TimeSpan.FromSeconds(10));
        await page.FindAll("a.config-delete").Single(a => a.GetAttribute("title") == "Delete Delete me").ClickAsync(new());

        var saved = JsonSerializer.Deserialize<DBAnonymizerConfigs>((string)_context.JSInterop.Invocations["localStorage.setItem"].Last().Arguments[1]!)!;
        Assert.Equal(new[] { "Keep me" }, saved.Configs.Select(c => c.Name));
        Assert.Contains("Delete the saved config \"Delete me\"?", (string)_context.JSInterop.Invocations["confirm"].Single().Arguments[0]!);
    }

    [Fact]
    public async Task Nothing_changes_when_the_typed_database_name_is_wrong()
    {
        _db.SkipIfUnavailable();
        var (page, table) = await PageWithReplaceList();
        _context.JSInterop.Setup<string?>("prompt", _ => true).SetResult("not-the-database");

        await Button(page, "Execute").ClickAsync(new());

        page.WaitForAssertion(() => Assert.Contains("The database name didn't match", page.Markup), TimeSpan.FromSeconds(30));
        var prompt = (string)_context.JSInterop.Invocations["prompt"].Single().Arguments[0]!;
        Assert.Contains($"database \"{DatabaseName}\"", prompt);
        Assert.Contains($"dbo.{table} (1 rows): Name, Email", prompt);
        Assert.Equal("ORIGINAL", (await _db.QueryAsync($"SELECT Name FROM dbo.[{table}]")).Single()[0]);
    }

    [Fact]
    public async Task Confirmed_run_anonymizes_and_keeps_skipped_entries_in_the_list()
    {
        _db.SkipIfUnavailable();
        var (page, table) = await PageWithReplaceList();
        // The schema changes after the list was built: the Email entry can no longer run.
        await _db.ExecuteAsync($"EXEC sp_rename 'dbo.[{table}].Email', 'EmailAddress', 'COLUMN';");
        _context.JSInterop.Setup<string?>("prompt", _ => true).SetResult(DatabaseName);

        await Button(page, "Execute").ClickAsync(new());

        page.WaitForAssertion(() => Assert.Contains("skipped entries are still in the list", page.Markup), TimeSpan.FromSeconds(30));
        var prompt = (string)_context.JSInterop.Invocations["prompt"].Single().Arguments[0]!;
        Assert.Contains("SKIPPED, the real data in these columns stays:", prompt);
        Assert.Contains($"dbo.{table}.Email: the column was not found.", prompt);

        var row = (await _db.QueryAsync($"SELECT Name, EmailAddress FROM dbo.[{table}]")).Single();
        Assert.NotEqual("ORIGINAL", row[0]);
        Assert.Equal("real@real.se", row[1]);
        // Only the skipped entry is left in the Selected panel.
        var selected = page.FindAll("td").Where(td => td.TextContent.Contains($"(dbo.{table})")).ToList();
        Assert.Single(selected);
        Assert.StartsWith("Email", selected[0].TextContent.Trim());
    }
}
