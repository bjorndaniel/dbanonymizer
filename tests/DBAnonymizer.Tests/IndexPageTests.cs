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

    /// <summary>The button inside the first list row whose text matches.</summary>
    private static IElement RowButton(IRenderedComponent<Index> page, Func<string, bool> predicate) =>
        page.FindAll("button.list-item-button").First(b => predicate(b.TextContent.Trim()));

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

        await RowButton(page, text => text == $"dbo.{table}").ClickAsync(new());
        foreach (var (column, type) in new[] { ("Name", ReplaceTypes.FirstName), ("Email", ReplaceTypes.Email) })
        {
            page.WaitForAssertion(() => page.FindAll("td").Single(td => td.TextContent.Trim().StartsWith($"{column} ")), TimeSpan.FromSeconds(30));
            await RowButton(page, text => text.StartsWith($"{column} ")).ClickAsync(new());
            await page.FindAll("a.dropdown-item").First(a => a.TextContent.Trim().StartsWith(type)).ClickAsync(new());
            await page.Find("button.btn-success.w-100").ClickAsync(new());
        }
        Assert.False(Button(page, "Execute").HasAttribute("disabled"));
        return (page, table);
    }

    [Fact]
    public async Task Tables_rows_are_buttons_that_select_the_table()
    {
        _db.SkipIfUnavailable();
        var table = $"Ui_{Guid.NewGuid():N}"[..30];
        await _db.ExecuteAsync($"CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);");
        var page = _context.Render<Index>();
        await page.Find("#connectionString").ChangeAsync(new() { Value = _db.ConnectionString });
        await Button(page, "Connect").ClickAsync(new());
        page.WaitForAssertion(() => RowButton(page, text => text == $"dbo.{table}"), TimeSpan.FromSeconds(30));

        var row = RowButton(page, text => text == $"dbo.{table}");
        Assert.Equal("button", row.LocalName);
        Assert.Equal("button", row.GetAttribute("type"));
        await row.ClickAsync(new());

        var selected = RowButton(page, text => text == $"dbo.{table}");
        Assert.Contains("row-selected", selected.Closest("tr")!.ClassName);
        Assert.Equal("true", selected.GetAttribute("aria-current"));
        page.WaitForAssertion(() => RowButton(page, text => text.StartsWith("Id ")), TimeSpan.FromSeconds(30));

        await RowButton(page, text => text.StartsWith("Id ")).ClickAsync(new());
        var id = RowButton(page, text => text.StartsWith("Id "));
        var name = RowButton(page, text => text.StartsWith("Name "));
        Assert.Equal("true", id.GetAttribute("aria-current"));
        Assert.NotNull(id.QuerySelector(".oi-check"));
        Assert.False(name.HasAttribute("aria-current"));
        Assert.Null(name.QuerySelector(".oi-check"));
    }

    [Fact]
    public async Task Example_button_shows_the_value_of_the_selected_column()
    {
        _db.SkipIfUnavailable();
        var table = $"Ui_{Guid.NewGuid():N}"[..30];
        await _db.ExecuteAsync($"""
            CREATE TABLE dbo.[{table}] (Id int PRIMARY KEY, Name nvarchar(50) NOT NULL);
            INSERT INTO dbo.[{table}] VALUES (1, N'EXAMPLEVALUE');
            """);
        var page = _context.Render<Index>();
        await page.Find("#connectionString").ChangeAsync(new() { Value = _db.ConnectionString });
        await Button(page, "Connect").ClickAsync(new());
        page.WaitForAssertion(() => RowButton(page, text => text == $"dbo.{table}"), TimeSpan.FromSeconds(30));
        await RowButton(page, text => text == $"dbo.{table}").ClickAsync(new());
        page.WaitForAssertion(() => RowButton(page, text => text.StartsWith("Name ")), TimeSpan.FromSeconds(30));
        await RowButton(page, text => text.StartsWith("Name ")).ClickAsync(new());
        await page.FindAll("a.dropdown-item").First(a => a.TextContent.Trim().StartsWith(ReplaceTypes.FirstName)).ClickAsync(new());

        await page.Find("button.btn-primary.w-100").ClickAsync(new());

        page.WaitForAssertion(() => Assert.Equal("EXAMPLEVALUE", BeforeValue(page)), TimeSpan.FromSeconds(30));
    }

    private static string BeforeValue(IRenderedComponent<Index> page) =>
        page.FindAll("label").Single(l => l.TextContent.Trim() == "Before:").ParentElement!.QuerySelector("h5")!.TextContent.Trim();

    [Fact]
    public async Task Only_buttons_and_links_have_click_handlers()
    {
        _db.SkipIfUnavailable();
        var (page, _) = await PageWithReplaceList();

        var clickable = page.FindAll("*").Where(e => e.Attributes.Any(a => a.Name == "blazor:onclick")).ToList();

        Assert.NotEmpty(clickable);
        Assert.All(clickable, e => Assert.True(
            e.LocalName == "button" || (e.LocalName == "a" && e.HasAttribute("href")),
            $"<{e.LocalName}> has a click handler but is not a button or a link: {e.OuterHtml}"));
    }

    [Fact]
    public void Icon_buttons_have_names_matching_their_help()
    {
        var page = _context.Render<Index>();

        foreach (var (selector, name) in new[]
        {
            ("button.btn-success.w-100", "Add to replace list"),
            ("button.btn-warning.w-100", "Remove from replace list"),
            ("button.btn-primary.w-100", "Show example for column"),
            ("button.btn-secondary.w-100:not(.dropdown-toggle)", "Add values to keep")
        })
        {
            var button = page.Find(selector);
            Assert.Equal(name, button.GetAttribute("aria-label"));
            Assert.Equal(name, button.GetAttribute("title"));
            Assert.Equal("true", button.QuerySelector("i.oi")!.GetAttribute("aria-hidden"));
            Assert.Contains(name + ".", page.Markup);
        }

        var describedBy = page.Find("button.btn-success.w-100").GetAttribute("aria-describedby");
        Assert.Equal("addHelp", describedBy);
        Assert.NotNull(page.Find("#addHelp"));
    }

    [Fact]
    public void Inputs_have_unique_labels()
    {
        var page = _context.Render<Index>();

        Assert.Equal("Filter tables", page.Find("input[placeholder^='Filter tables']").GetAttribute("aria-label"));
        Assert.Equal("Filter columns", page.Find("input[placeholder^='Filter columns']").GetAttribute("aria-label"));
        foreach (var label in page.FindAll("label[for]"))
        {
            Assert.NotEmpty(page.FindAll("#" + label.GetAttribute("for")));
        }
        Assert.NotEmpty(page.FindAll("button#replaceType"));
        var names = page.FindAll("[aria-label]").Select(e => e.GetAttribute("aria-label")).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Empty(page.FindAll(".oi-question-mark"));
    }

    [Fact]
    public void Add_values_to_keep_is_secondary()
    {
        var page = _context.Render<Index>();

        var button = page.FindAll("button").Single(b => b.GetAttribute("aria-label") == "Add values to keep");

        Assert.Contains("btn-secondary", button.ClassName);
        Assert.DoesNotContain("btn-danger", button.ClassName);
    }

    [Fact]
    public async Task Selected_entry_is_marked_by_class_icon_and_aria_current()
    {
        var configs = new DBAnonymizerConfigs
        {
            Configs =
            {
                new DBAnonymizerConfig
                {
                    Name = "Two",
                    ReplaceObjects =
                    {
                        new ReplaceObject { TableName = "dbo.A", ColumnName = "First", ReplaceType = ReplaceTypes.FirstName },
                        new ReplaceObject { TableName = "dbo.A", ColumnName = "Second", ReplaceType = ReplaceTypes.Email }
                    }
                }
            }
        };
        _context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(JsonSerializer.Serialize(configs));
        var page = _context.Render<Index>();
        page.WaitForAssertion(() => Assert.Single(page.FindAll("a.config-load")), TimeSpan.FromSeconds(10));
        await page.Find("a.config-load").ClickAsync(new());

        await RowButton(page, text => text.StartsWith("Second")).ClickAsync(new());

        var rows = page.FindAll("button.list-item-button");
        Assert.Equal(2, rows.Count);
        var marked = rows.Where(b => b.Closest("tr")!.ClassName!.Contains("row-selected")).ToList();
        Assert.Single(marked);
        Assert.StartsWith("Second", marked[0].TextContent.Trim());
        Assert.Equal("true", marked[0].GetAttribute("aria-current"));
        Assert.NotNull(marked[0].QuerySelector("i.oi-check"));
        Assert.Single(rows, b => b.HasAttribute("aria-current"));
        Assert.False(page.Find("button.btn-warning.w-100").HasAttribute("disabled"));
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
