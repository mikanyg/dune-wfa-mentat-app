using System.Text.Json;
using Mahdi.Engine.Modules;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Mahdi.App.Services;

/// <summary>
/// The edition and expansions the player owns, kept in the browser's localStorage next to the saved game.
/// It only decides what a new game offers; a game in progress never depends on it.
/// </summary>
public sealed class CollectionService(IJSRuntime js, ILogger<CollectionService> logger)
{
    public const string Key = "mahdi.collection.v1";

    private Task? loading;

    /// <summary>Null until the player has chosen something.</summary>
    public GameCollection? Chosen { get; private set; }

    /// <summary>What the player owns, assuming the base game until they have told us.</summary>
    public GameCollection Current => Chosen ?? GameCollection.BaseGame;

    public bool IsLoaded { get; private set; }

    /// <summary>The latest choice is not stored in the browser (storage full or blocked).</summary>
    public bool SaveFailed { get; private set; }

    public event Action? Changed;

    /// <summary>Reads the collection once per app start.</summary>
    public Task EnsureLoadedAsync() => loading ??= LoadAsync();

    public async Task SaveAsync(GameCollection collection)
    {
        Chosen = collection;
        SaveFailed = !await TryStoreAsync(collection);
        Changed?.Invoke();
    }

    private async Task LoadAsync()
    {
        try
        {
            if (await js.InvokeAsync<string?>("mahdi.storageGet", Key) is { Length: > 0 } json)
            {
                Chosen = GameCollection.FromJson(json);
            }
        }
        catch (Exception ex) when (ex is JSException or JsonException)
        {
            // The player can simply choose again.
            logger.LogWarning(ex, "Ignored the saved collection: it could not be read");
        }

        IsLoaded = true;
        Changed?.Invoke();
    }

    private async Task<bool> TryStoreAsync(GameCollection collection)
    {
        try
        {
            if (await js.InvokeAsync<bool>("mahdi.storageSet", Key, collection.ToJson()))
            {
                return true;
            }

            logger.LogError("Could not save the collection: the browser storage is full or blocked");
        }
        catch (JSException ex)
        {
            logger.LogError(ex, "Could not save the collection");
        }

        return false;
    }
}
