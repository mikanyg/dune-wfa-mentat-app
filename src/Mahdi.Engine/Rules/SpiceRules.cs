using System.Collections.Immutable;
using Mahdi.Engine.Model;

namespace Mahdi.Engine.Rules;

/// <summary>
/// Solo Spice Harvesting (rulebook p. 38): spend all spice, including the Reserve, first to keep every
/// Imperium marker from dropping (lowest first; a marker on the bottom step cannot drop, so it is not kept),
/// then, only when every marker that could drop is kept, to raise the lowest ones. With all markers on the
/// top step and 7+ spice, the excess scores 1 Supremacy instead. No Stockpiling; Reserve only for spice
/// that cannot be spent.
/// </summary>
public static class SpiceRules
{
    public const int KeepCost = 2;
    public const int RaiseCost = 3;
    public const int SupremacyThreshold = 7;
    public const int MaxReserve = 1;

    public static int Collected(int desertHarvesters, int deepDesertHarvesters) =>
        desertHarvesters + (2 * deepDesertHarvesters);

    public static SpiceResult Resolve(GameContent content, ImmutableDictionary<ImperiumPower, int> imperium, int reserve, int collected)
    {
        var available = collected + reserve;
        var order = imperium.OrderBy(m => m.Value).ThenBy(m => m.Key).Select(m => m.Key).ToList();
        var spent = order.ToDictionary(p => p, _ => 0);
        var allAtTop = imperium.Values.All(step => step == content.TopStep);

        // A marker on the bottom step cannot drop (p. 21), so keeping it would protect nothing.
        foreach (var power in order.Where(p => imperium[p] > content.BottomStep))
        {
            if (available < KeepCost)
            {
                break;
            }

            spent[power] = KeepCost;
            available -= KeepCost;
        }

        // Only spice beyond what keeps ALL the markers that could drop raises markers (p. 38); otherwise the rest
        // goes to the Reserve. Raise the lowermost markers in order: a kept marker costs the difference, a
        // bottom-step marker (not kept) the full raise. Strictly lowest first: when the lowermost cannot be
        // raised, the rest goes to the Reserve.
        var allKept = order.All(p => imperium[p] == content.BottomStep || spent[p] == KeepCost);
        var raisable = allKept
            ? order.Where(p => imperium[p] < content.TopStep && (spent[p] == KeepCost || imperium[p] == content.BottomStep))
            : [];
        foreach (var power in raisable)
        {
            var cost = RaiseCost - spent[power];
            if (available < cost)
            {
                break;
            }

            spent[power] = RaiseCost;
            available -= cost;
        }

        var supremacy = allAtTop && collected + reserve >= SupremacyThreshold;
        if (supremacy)
        {
            available = 0;
        }

        var markers = order.Select(power => Outcome(content, power, imperium[power], spent[power])).ToImmutableArray();
        var newReserve = Math.Min(MaxReserve, available);

        return new SpiceResult(collected, reserve, markers, supremacy, newReserve, available - newReserve);
    }

    private static MarkerOutcome Outcome(GameContent content, ImperiumPower power, int from, int spent) => spent switch
    {
        RaiseCost => new MarkerOutcome(power, from, from + 1, spent, MarkerChange.Raised),
        KeepCost => new MarkerOutcome(power, from, from, spent, MarkerChange.Kept),
        _ when from > content.BottomStep => new MarkerOutcome(power, from, from - 1, 0, MarkerChange.Dropped),
        _ => new MarkerOutcome(power, from, from, 0, MarkerChange.StayedAtBottom),
    };
}
