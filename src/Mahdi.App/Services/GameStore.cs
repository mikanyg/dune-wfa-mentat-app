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
            if (save.Version == SaveData.CurrentVersion)
            {
                return save;
            }

            logger.LogWarning("Ignored the saved game: its version is {Version}, expected {Expected}", save.Version, SaveData.CurrentVersion);
            return null;
        }
        catch (System.Text.Json.JsonException ex)
        {
            // A corrupt save is ignored rather than breaking the app.
            logger.LogWarning(ex, "Ignored the saved game: it is corrupt");
            return null;
        }
    }

    /// <summary>Returns false when the save could not be stored.</summary>
    public async Task<bool> SaveAsync(SaveData save)
    {
        try
        {
            if (await js.InvokeAsync<bool>("mahdi.storageSet", Key, save.ToJson()))
            {
                return true;
            }

            // app.js returns false when localStorage is full or blocked.
            logger.LogError("Could not save the game: the browser storage is full or blocked");
            return false;
        }
        catch (JSException ex)
        {
            logger.LogError(ex, "Could not save the game");
            return false;
        }
    }
}
