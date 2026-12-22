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
public sealed class ThemeService(IJSRuntime js, ILogger<ThemeService> logger)
{
    public ThemePreference Preference { get; private set; } = ThemePreference.System;

    public bool IsDark { get; private set; }

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        try
        {
            var stored = await js.InvokeAsync<string>("mahdi.getThemePreference");
            var theme = await js.InvokeAsync<string>("mahdi.initTheme");

            // Assigned together, so a failed call leaves both at their defaults.
            Preference = Enum.TryParse<ThemePreference>(stored, ignoreCase: true, out var preference) ? preference : ThemePreference.System;
            IsDark = theme == "dark";
        }
        catch (JSException ex)
        {
            // Without app.js the page keeps its default theme; the game itself does not depend on it.
            logger.LogWarning(ex, "Could not read the theme");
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
            logger.LogWarning(ex, "Could not apply the theme");
        }

        Changed?.Invoke();
    }
}
