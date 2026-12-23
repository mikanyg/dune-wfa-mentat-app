using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Mahdi.App.Services;

/// <summary>
/// Makes every animated die roll a little different and lets it start just outside the left edge of the window.
/// Only for show: the result comes from the game's own seeded roll, and this randomness never touches the game.
/// </summary>
public sealed class DieThrower(IJSRuntime js, ILogger<DieThrower> logger)
{
    /// <summary>Extra distance that keeps the whole die, also when tilted, outside the window at the start.</summary>
    private const double Margin = 1.3;

    /// <summary>Keeps the speed believable on very wide windows; the die then fades in on its way.</summary>
    private const double MaxDistance = 1200;

    private sealed record DieSpot(double Left, double Size);

    /// <summary>The CSS variables for the next throw (see "Die roll animation" in game.css).</summary>
    public string NextStyle()
    {
        var variation = FormattableString.Invariant(
            $"--die-height: {Between(80, 140)}px; --die-hop: {Between(75, 125) / 100.0}; --die-yaw: {EitherWay(15, 42)}deg; --die-spin: {EitherWay(270, 450)}deg; --die-rock: {Between(8, 16)}deg;");
        if (MeasureSpot() is not { Size: > 0 } spot)
        {
            return variation; // the distance falls back to the default in game.css
        }

        var distance = Math.Min(spot.Left + (spot.Size * Margin), MaxDistance);

        // A quarter turn per die width, so the die rolls over the table instead of sliding.
        var roll = distance / spot.Size * 90;
        return variation + FormattableString.Invariant($" --die-throw: {distance:0}px; --die-roll: {roll:0}deg;");
    }

    private DieSpot? MeasureSpot()
    {
        try
        {
            // Synchronous (always possible in WebAssembly), so the roll starts in the same tap.
            return (js as IJSInProcessRuntime)?.Invoke<DieSpot?>("mahdi.dieSpot");
        }
        catch (JSException ex)
        {
            logger.LogWarning(ex, "Could not measure the die roll");
            return null;
        }
    }

    private static int Between(int min, int max) => Random.Shared.Next(min, max + 1);

    private static int EitherWay(int min, int max) => Random.Shared.Next(2) == 0 ? Between(min, max) : -Between(min, max);
}
