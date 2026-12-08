using System.Collections.Immutable;
using Mahdi.Engine.Model;
using Mahdi.Engine.Rules;

namespace Mahdi.Engine.Tests;

public class SpiceRulesTests
{
    private static GameContent Content => TestGame.Content;

    private static ImmutableDictionary<ImperiumPower, int> Markers(int choam, int guild, int landsraad) =>
        new Dictionary<ImperiumPower, int>
        {
            [ImperiumPower.Choam] = choam,
            [ImperiumPower.SpacingGuild] = guild,
            [ImperiumPower.Landsraad] = landsraad,
        }.ToImmutableDictionary();

    private static MarkerOutcome Marker(SpiceResult result, ImperiumPower power) => result.Markers.Single(m => m.Power == power);

    [Test]
    public void Collected_DesertAndDeepDesertHarvesters_CountsOneAndTwoSpiceEach()
    {
        Assert.That(SpiceRules.Collected(desertHarvesters: 2, deepDesertHarvesters: 3), Is.EqualTo(8));
    }

    [Test]
    public void Resolve_NoSpice_DropsEveryMarker()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 5, 5), 0, 0);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Markers.Select(m => m.Change), Is.All.EqualTo(MarkerChange.Dropped));
            Assert.That(result.Markers.Select(m => m.To), Is.All.EqualTo(4));
        }
    }

    [Test]
    public void Resolve_NotEnoughToKeepEveryMarker_KeepsFromTheLowestMarker()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 3, 4), 0, 4);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.Dropped));
        }
    }

    [Test]
    public void Resolve_SpiceBeyondKeeping_RaisesTheLowestMarkers()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 3, 4), 0, 8);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).To, Is.EqualTo(4));
            Assert.That(Marker(result, ImperiumPower.Landsraad).To, Is.EqualTo(5));
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.Zero);
        }
    }

    [Test]
    public void Resolve_SevenSpiceWithEveryMarkerOnTop_ScoresSupremacy()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 5, 5), 0, 7);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.SupremacyGained, Is.True);
            Assert.That(result.Markers.Select(m => m.Change), Is.All.EqualTo(MarkerChange.Kept));
        }
    }

    [Test]
    public void Resolve_SixSpiceWithEveryMarkerOnTop_OnlyKeeps()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 5, 5), 0, 6);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.SupremacyGained, Is.False);
            Assert.That(result.NewReserve, Is.Zero);
        }
    }

    [Test]
    public void Resolve_UnspendableSpice_GoesToTheReserveUpToOne()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 5, 5), 0, 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.NewReserve, Is.EqualTo(1));
            Assert.That(result.Wasted, Is.Zero);
            Assert.That(result.Markers.Count(m => m.Change == MarkerChange.Dropped), Is.EqualTo(1));
        }
    }

    [Test]
    public void Resolve_SpiceInTheReserve_SpentWithTheHarvest()
    {
        var result = SpiceRules.Resolve(Content, Markers(5, 5, 5), 1, 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ReserveUsed, Is.EqualTo(1));
            Assert.That(result.Markers.Select(m => m.Change), Is.All.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.Zero);
        }
    }

    [Test]
    public void Resolve_MarkerOnTheBottomStep_StaysThere()
    {
        var result = SpiceRules.Resolve(Content, Markers(1, 5, 5), 0, 0);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.Choam).To, Is.EqualTo(1));
        }
    }

    [Test]
    public void Resolve_MarkersAt345With5Spice_RaisesNothingWhileAMarkerDrops()
    {
        // 3, 4, 5 with 5 spice: keep 3 and 4; the 5 drops, so the last 1 goes to the Reserve instead of a raise.
        var result = SpiceRules.Resolve(Content, Markers(3, 4, 5), 0, 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Dropped));
            Assert.That(result.Markers.Count(m => m.Change == MarkerChange.Raised), Is.Zero);
            Assert.That(result.NewReserve, Is.EqualTo(1));
            Assert.That(result.Wasted, Is.Zero);
        }
    }

    [Test]
    public void Resolve_ExactlyEnoughToKeepEveryMarker_LeavesNothing()
    {
        var result = SpiceRules.Resolve(Content, Markers(3, 4, 5), 0, 6);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Markers.Select(m => m.Change), Is.All.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.Zero);
            Assert.That(result.Wasted, Is.Zero);
        }
    }

    [Test]
    public void Resolve_ExcessAfterKeepingEveryMarker_RaisesLowestFirst()
    {
        // 3, 4, 5 with 9 spice: keep all three (6), raise the 3 (+1) and the 4 (+1); the 5 is on top; 1 to the Reserve.
        var result = SpiceRules.Resolve(Content, Markers(3, 4, 5), 0, 9);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).To, Is.EqualTo(4));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).To, Is.EqualTo(5));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.EqualTo(1));
            Assert.That(result.Wasted, Is.Zero);
        }
    }

    [Test]
    public void Resolve_BottomMarkerWhileAnotherMarkerDrops_IsNotRaised()
    {
        // 1, 3, 3 with 3 spice: keep one marker at 3; the other drops, so the bottom marker is not raised.
        var result = SpiceRules.Resolve(Content, Markers(1, 3, 3), 0, 3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Dropped));
            Assert.That(result.NewReserve, Is.EqualTo(1));
        }
    }

    [Test]
    public void Resolve_BottomMarkerAndTwoHigherMarkers_KeepsTheHigherMarkersInstead()
    {
        // 1, 3, 3 with 4 spice: keeping the bottom marker would protect nothing and let a marker at 3 drop.
        var result = SpiceRules.Resolve(Content, Markers(1, 3, 3), 0, 4);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.Choam).Spent, Is.Zero);
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.Zero);
            Assert.That(result.Wasted, Is.Zero);
        }
    }

    [Test]
    public void Resolve_LeftoverTooSmallToRaiseABottomMarker_GoesToTheReserve()
    {
        var result = SpiceRules.Resolve(Content, Markers(1, 3, 3), 0, 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.EqualTo(1));
            Assert.That(result.Wasted, Is.Zero);
        }
    }

    [Test]
    public void Resolve_ExcessSpiceWithABottomMarker_RaisesItForTheFullCost()
    {
        var result = SpiceRules.Resolve(Content, Markers(1, 3, 3), 0, 7);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.Raised));
            Assert.That(Marker(result, ImperiumPower.Choam).Spent, Is.EqualTo(SpiceRules.RaiseCost));
            Assert.That(Marker(result, ImperiumPower.Choam).To, Is.EqualTo(2));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.Zero);
        }
    }

    [Test]
    public void Resolve_TwoBottomMarkers_LeaveTheSpiceForTheMarkerThatCanDrop()
    {
        var result = SpiceRules.Resolve(Content, Markers(1, 1, 3), 0, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
        }
    }

    [Test]
    public void Resolve_BottomMarkerPresent_KeepingStartsFromTheLowestMarkerThatCanDrop()
    {
        var result = SpiceRules.Resolve(Content, Markers(1, 2, 3), 0, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Dropped));
            Assert.That(Marker(result, ImperiumPower.Landsraad).To, Is.EqualTo(2));
        }
    }

    [Test]
    public void Resolve_TiedBottomMarkers_RaisedInImperiumOrder()
    {
        // 1, 1, 3 with 7 spice: keep the Landsraad (2), raise CHOAM (3), and the 2 left cannot raise the Guild.
        var result = SpiceRules.Resolve(Content, Markers(1, 1, 3), 0, 7);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Marker(result, ImperiumPower.Choam).Change, Is.EqualTo(MarkerChange.Raised));
            Assert.That(Marker(result, ImperiumPower.SpacingGuild).Change, Is.EqualTo(MarkerChange.StayedAtBottom));
            Assert.That(Marker(result, ImperiumPower.Landsraad).Change, Is.EqualTo(MarkerChange.Kept));
            Assert.That(result.NewReserve, Is.EqualTo(1));
            Assert.That(result.Wasted, Is.EqualTo(1));
        }
    }
}
