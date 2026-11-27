using Blazored.LocalStorage;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace DBAnonymizer.Tests;

/// <summary>ConfigStore against Blazored.LocalStorage, with the browser's localStorage faked by bUnit.</summary>
public sealed class ConfigStoreTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly ConfigStore _store;

    public ConfigStoreTests()
    {
        _context.Services.AddBlazoredLocalStorage();
        _context.Services.AddScoped<ConfigStore>();
        _context.JSInterop.SetupVoid("localStorage.setItem", _ => true).SetVoidResult();
        _store = _context.Services.GetRequiredService<ConfigStore>();
    }

    public void Dispose() => _context.Dispose();

    private void Stored(string? json) => _context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(json);

    /// <summary>The JSON passed to the last localStorage.setItem call.</summary>
    private DBAnonymizerConfigs LastSaved()
    {
        var call = _context.JSInterop.Invocations["localStorage.setItem"].Last();
        Assert.Equal(ConfigStore.Key, call.Arguments[0]);
        return JsonSerializer.Deserialize<DBAnonymizerConfigs>((string)call.Arguments[1]!)!;
    }

    private static DBAnonymizerConfig Config(string name, int entries = 1) => new()
    {
        Name = name,
        ReplaceObjects = Enumerable.Range(0, entries).Select(i => new ReplaceObject { TableName = "dbo.T", ColumnName = $"C{i}", ReplaceType = ReplaceTypes.Email }).ToList()
    };

    [Fact]
    public async Task Nothing_stored_gives_an_empty_list()
    {
        Stored(null);
        var (configs, error) = await _store.LoadAsync();
        Assert.Empty(configs.Configs);
        Assert.Null(error);
    }

    [Fact]
    public async Task Broken_data_is_reported_instead_of_thrown()
    {
        Stored("{ this is not json");
        var (configs, error) = await _store.LoadAsync();
        Assert.Empty(configs.Configs);
        Assert.Contains("could not be read", error);
    }

    [Fact]
    public async Task Saving_with_an_existing_name_replaces_that_config()
    {
        Stored(JsonSerializer.Serialize(new DBAnonymizerConfigs { Configs = { Config("Test", 1), Config("Other", 1) } }));

        Assert.Null(await _store.SaveAsync(Config(" test ", 3)));

        var saved = LastSaved();
        Assert.Equal(new[] { "Other", "test" }, saved.Configs.Select(c => c.Name));
        Assert.Equal(3, saved.Configs.Single(c => c.Name == "test").ReplaceObjects.Count);
    }

    [Fact]
    public async Task A_name_is_required()
    {
        Stored(null);
        Assert.Equal("Enter a name for the config.", await _store.SaveAsync(Config("  ")));
        Assert.Empty(_context.JSInterop.Invocations["localStorage.setItem"]);
    }

    [Fact]
    public async Task Configs_over_the_size_limit_are_refused()
    {
        Stored(null);
        var error = await _store.SaveAsync(Config("Huge", 5_000));
        Assert.Contains("the limit is 256 KB", error);
        Assert.Empty(_context.JSInterop.Invocations["localStorage.setItem"]);
    }

    [Fact]
    public async Task Saved_config_is_a_copy()
    {
        Stored(null);
        var config = Config("Copy");
        Assert.Null(await _store.SaveAsync(config));
        config.ReplaceObjects.Clear();
        Assert.Single(LastSaved().Configs.Single().ReplaceObjects);
    }

    [Fact]
    public async Task Delete_removes_only_that_config()
    {
        Stored(JsonSerializer.Serialize(new DBAnonymizerConfigs { Configs = { Config("A"), Config("B") } }));
        await _store.DeleteAsync("A");
        Assert.Equal(new[] { "B" }, LastSaved().Configs.Select(c => c.Name));
    }
}
