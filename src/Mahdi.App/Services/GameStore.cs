using Mahdi.Engine.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Mahdi.App.Services;

/// <summary>Keeps the current game in the browser's localStorage (seed plus event history).</summary>
public sealed class GameStore(IJSRuntime js, ILogger<GameStore> logger)
{
    public const string Key = "mahdi.save.v1";

    public async Task<SaveData?> LoadAsync()
    {
        string? json;
        try
        {
            json = await js.InvokeAsync<string?>("mahdi.storageGet", Key);
        }
        catch (JSException ex)
        {
            // app.js already returns null when localStorage is unavailable; this only happens if the script fails.
            logger.LogWarning(ex, "Could not read the saved game");
            return null;
        }

        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            var save = SaveData.FromJson(json);
            return save.Version == SaveData.CurrentVersion ? save : null;
        }
        catch (System.Text.Json.JsonException)
        {
            // A corrupt or incompatible save is ignored rather than breaking the app.
            return null;
        }
    }

    /// <summary>Returns false when the save could not be stored.</summary>
    public async Task<bool> SaveAsync(SaveData save)
    {
        try
        {
            return await js.InvokeAsync<bool>("mahdi.storageSet", Key, save.ToJson());
        }
        catch (JSException ex)
        {
            logger.LogError(ex, "Could not save the game");
            return false;
        }
    }
}
