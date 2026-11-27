namespace DBAnonymizer;

public class DBAnonymizerConfigs
{
    public List<DBAnonymizerConfig> Configs { get; set; } = new List<DBAnonymizerConfig>();
}

public class DBAnonymizerConfig
{
    public string Name { get; set; } = "";
    public List<ReplaceObject> ReplaceObjects { get; set; } = new List<ReplaceObject>();
}

/// <summary>
/// Saved configs in the browser's local storage, all under one key. Reading never throws:
/// broken or unreadable data is reported instead, so it can't break the page.
/// </summary>
public sealed class ConfigStore
{
    public const string Key = nameof(DBAnonymizerConfigs);

    /// <summary>
    /// Keeps the stored data well below the SignalR message limit (see Startup), because
    /// reading it sends it from the browser to the server in one message.
    /// </summary>
    public const int MaxBytes = 256 * 1024;

    private readonly ILocalStorageService _storage;

    public ConfigStore(ILocalStorageService storage)
    {
        _storage = storage;
    }

    /// <returns>The saved configs, and an error message when they could not be read.</returns>
    public async Task<(DBAnonymizerConfigs Configs, string? Error)> LoadAsync()
    {
        try
        {
            return (await _storage.GetItemAsync<DBAnonymizerConfigs>(Key).ConfigureAwait(false) ?? new DBAnonymizerConfigs(), null);
        }
        catch (Exception e) when (e is not OperationCanceledException and not Microsoft.JSInterop.JSDisconnectedException)
        {
            return (new DBAnonymizerConfigs(), $"The saved configs could not be read ({e.Message}). Saving a config replaces them.");
        }
    }

    /// <summary>Saves a copy of the config. A saved config with the same name is replaced.</summary>
    /// <returns>An error message, or null when the config was saved.</returns>
    public async Task<string?> SaveAsync(DBAnonymizerConfig config)
    {
        var name = config.Name.Trim();
        if (name.Length == 0)
        {
            return "Enter a name for the config.";
        }
        var copy = JsonSerializer.Deserialize<DBAnonymizerConfig>(JsonSerializer.Serialize(config))!;
        copy.Name = name;

        var (saved, _) = await LoadAsync().ConfigureAwait(false);
        saved.Configs.RemoveAll(c => string.Equals(c.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
        saved.Configs.Add(copy);

        var size = JsonSerializer.SerializeToUtf8Bytes(saved).Length;
        if (size > MaxBytes)
        {
            return $"The saved configs would take {size / 1024} KB, and the limit is {MaxBytes / 1024} KB. Delete some saved configs, or use fewer values to keep.";
        }
        await _storage.SetItemAsync(Key, saved).ConfigureAwait(false);
        return null;
    }

    public async Task DeleteAsync(string name)
    {
        var (saved, _) = await LoadAsync().ConfigureAwait(false);
        saved.Configs.RemoveAll(c => c.Name == name);
        await _storage.SetItemAsync(Key, saved).ConfigureAwait(false);
    }
}
