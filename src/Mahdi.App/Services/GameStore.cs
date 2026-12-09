using Mahdi.Engine.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Mahdi.App.Services;

/// <summary>Keeps the current game in the browser's localStorage (seed plus event history).</summary>
public sealed partial class GameStore(IJSRuntime js, ILogger<GameStore> logger)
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
            LogReadFailed(logger, ex);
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
            LogWriteFailed(logger, ex);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the saved game")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not save the game")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception);
}
