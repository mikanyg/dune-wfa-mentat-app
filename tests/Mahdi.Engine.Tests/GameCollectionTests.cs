using System.Text.Json;
using Mahdi.Engine.Modules;

namespace Mahdi.Engine.Tests;

public class GameCollectionTests
{
    private static GameCollection Collection(GameEdition edition, params ModuleId[] extras) => new(edition, [.. extras]);

    [Test]
    public void OfferedTo_BaseGameOnly_OffersNothing()
    {
        Assert.That(ModuleCatalog.OfferedTo(GameCollection.BaseGame), Is.Empty);
    }

    [Test]
    public void OfferedTo_ExclusiveEdition_OffersItsOwnModules()
    {
        Assert.That(
            ModuleCatalog.OfferedTo(Collection(GameEdition.Exclusive)).Select(m => m.Id),
            Is.EqualTo(new[] { ModuleId.OldManOfTheDesert, ModuleId.PossibleFutures }));
    }

    [TestCase(GameEdition.Base)]
    [TestCase(GameEdition.Exclusive)]
    public void OfferedTo_TestingStationCardsOwned_OffersThemWithEitherEdition(GameEdition edition)
    {
        var offered = ModuleCatalog.OfferedTo(Collection(edition, ModuleId.EcologicalTestingStations));

        Assert.That(offered.Select(m => m.Id), Does.Contain(ModuleId.EcologicalTestingStations));
    }

    [Test]
    public void OfferedTo_EverythingOwned_LeavesOutTheExpansionsThatRuleOutSolo()
    {
        var offered = ModuleCatalog.OfferedTo(Collection(GameEdition.Exclusive, Enum.GetValues<ModuleId>())).Select(m => m.Id).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(offered, Does.Contain(ModuleId.Smugglers));
            Assert.That(offered, Does.Not.Contain(ModuleId.SpacingGuild));
            Assert.That(offered, Does.Not.Contain(ModuleId.DesertWar));
        }
    }

    [Test]
    public void All_EveryModule_IsListedOnce()
    {
        Assert.That(ModuleCatalog.All.Select(m => m.Id), Is.EquivalentTo(Enum.GetValues<ModuleId>()));
    }

    [Test]
    public void NotCompatibleNotice_OwnedExpansions_NamesOnlyThoseThatRuleOutSolo()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ModuleCatalog.NotCompatibleNotice(Collection(GameEdition.Base, ModuleId.Smugglers)), Is.Null);
            Assert.That(ModuleCatalog.NotCompatibleNotice(Collection(GameEdition.Base, ModuleId.DesertWar)),
                Does.StartWith("Leave Desert War in the box: its rulebook"));
            Assert.That(ModuleCatalog.NotCompatibleNotice(Collection(GameEdition.Base, ModuleId.DesertWar, ModuleId.SpacingGuild)),
                Does.StartWith("Leave The Spacing Guild and Desert War in the box: their rulebooks"));
        }
    }

    [Test]
    public void Toggle_Twice_RemovesTheModuleAgain()
    {
        var once = GameCollection.BaseGame.Toggle(ModuleId.Smugglers);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(once.Extras, Is.EqualTo(new[] { ModuleId.Smugglers }));
            Assert.That(once.Toggle(ModuleId.Smugglers).Extras, Is.Empty);
        }
    }

    [Test]
    public void Summary_EditionAndExtras_CountsTheExtras()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GameCollection.BaseGame.Summary, Is.EqualTo("Base game"));
            Assert.That(Collection(GameEdition.Exclusive, ModuleId.Smugglers, ModuleId.DesertWar).Summary, Is.EqualTo("Exclusive Edition + 2"));
        }
    }

    [Test]
    public void FromJson_SavedCollection_RoundTripsByName()
    {
        var json = Collection(GameEdition.Exclusive, ModuleId.Smugglers).ToJson();
        var loaded = GameCollection.FromJson(json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json, Does.Contain("Smugglers"));
            Assert.That(loaded.Edition, Is.EqualTo(GameEdition.Exclusive));
            Assert.That(loaded.Extras, Is.EqualTo(new[] { ModuleId.Smugglers }));
        }
    }

    [Test]
    public void FromJson_ExtrasMissing_LoadsWithoutExtras()
    {
        Assert.That(GameCollection.FromJson("""{"edition":"Exclusive"}""").Extras, Is.Empty);
    }

    [TestCase("null")]
    [TestCase("{ not json")]
    [TestCase("""{"edition":"Exclusive","extras":["Unknown"]}""")]
    public void FromJson_NotACollection_Throws(string json)
    {
        Assert.That(() => GameCollection.FromJson(json), Throws.InstanceOf<JsonException>());
    }
}
