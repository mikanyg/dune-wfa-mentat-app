using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Mahdi.App.Services;

public enum ThemePreference
{
    System,
    Light,
    Dark,
}

/// <summary>Light "Desert Parchment" or dark "Arrakis Night", following the system unless overridden.</summary>
public sealed partial class ThemeService(IJSRuntime js, ILogger<ThemeService> logger)
{
    public ThemePreference Preference { get; private set; } = ThemePreference.System;

    public bool IsDark { get; private set; }

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        try
        {
            var stored = await js.InvokeAsync<string>("mahdi.getThemePreference");
            Preference = Enum.TryParse<ThemePreference>(stored, ignoreCase: true, out var preference) ? preference : ThemePreference.System;
            IsDark = await js.InvokeAsync<string>("mahdi.initTheme") == "dark";
        }
        catch (JSException ex)
        {
            // Without app.js the page keeps its default theme; the game itself does not depend on it.
            LogReadFailed(logger, ex);
        }

        Changed?.Invoke();
    }

    /// <summary>Flips between light and dark, storing an explicit preference.</summary>
    public Task ToggleAsync() => SetAsync(IsDark ? ThemePreference.Light : ThemePreference.Dark);

    public async Task SetAsync(ThemePreference preference)
    {
        try
        {
            IsDark = await js.InvokeAsync<string>("mahdi.setThemePreference", preference.ToString().ToLowerInvariant()) == "dark";
            Preference = preference;
        }
        catch (JSException ex)
        {
            LogApplyFailed(logger, ex);
        }

        Changed?.Invoke();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the theme")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not apply the theme")]
    private static partial void LogApplyFailed(ILogger logger, Exception exception);
}
