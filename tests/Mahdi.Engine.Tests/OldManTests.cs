using Mahdi.Engine.Commands;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;
using Mahdi.Engine.Modules;
using Mahdi.Engine.Persistence;
using Mahdi.Engine.Rules;

namespace Mahdi.Engine.Tests;

/// <summary>The Old Man of the Desert, an optional module that only changes reminders and help.</summary>
public class OldManTests
{
    private const string AtreidesToken = "the Atreides take 1 Bene Gesserit token";

    private static readonly GuidanceBuilder Builder = new(TestGame.Content);

    private static Game NewGame(params ModuleId[] modules)
    {
        var game = new Game(TestGame.Content, DiceMode.AppRolls, 1, [.. modules]);
        game.Execute(new CompleteSetup());
        return game;
    }

    /// <summary>Destroys Sietches that are not the Target until Supremacy has gone up by the given ranks.</summary>
    private static void DestroySietches(Game game, params int[] ranks)
    {
        foreach (var rank in ranks)
        {
            var tactical = game.State.Tactical;
            var card = TestGame.Content.TacticalCards.First(c => c.Id != tactical.TargetCardId && !tactical.DestroyedSietches.Contains(c.Id));
            game.Execute(new DestroySietch(card.Id, rank));
        }
    }

    private static int AtreidesTokenNotices(Game game) =>
        game.State.Notices.Count(n => n.Text.Contains(AtreidesToken, StringComparison.OrdinalIgnoreCase));

    private static bool EndOfRoundGivesToken(Game game) =>
        Builder.EndOfRound(game.State).Steps.Any(s => s.Text.Contains(AtreidesToken, StringComparison.OrdinalIgnoreCase));

    [Test]
    public void Setup_OldMan_TellsThePlayerToLeaveTheStartingToken()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GuidanceBuilder.Setup(NewGame(ModuleId.OldManOfTheDesert).State).Steps[^1].Text, Does.Contain("Do not take your starting Bene Gesserit token"));
            Assert.That(GuidanceBuilder.Setup(NewGame().State).Steps.Select(s => s.Text), Has.None.Contain("Old Man"));
        }
    }

    [TestCase(3)]
    [TestCase(3, 3)]
    public void AdvanceSupremacy_TokenStepReached_RemindsOnlyWithoutTheOldMan(params int[] ranks)
    {
        var withOldMan = NewGame(ModuleId.OldManOfTheDesert);
        var without = NewGame();

        foreach (var game in new[] { withOldMan, without })
        {
            DestroySietches(game, ranks);
        }

        // Supremacy 3 or 6: the next End of the Round reaches step 4 or 7.
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withOldMan.State.Supremacy, Is.EqualTo(ranks.Sum()));
            Assert.That(EndOfRoundGivesToken(withOldMan), Is.False);
            Assert.That(EndOfRoundGivesToken(without), Is.True);
        }

        DestroySietches(withOldMan, 1);
        DestroySietches(without, 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(AtreidesTokenNotices(withOldMan), Is.Zero);
            Assert.That(AtreidesTokenNotices(without), Is.Positive);
        }
    }

    [Test]
    public void GainBeneGesserit_OldManInPlay_StillHelpsTheHarkonnens()
    {
        var withOldMan = NewGame(ModuleId.OldManOfTheDesert);
        var without = NewGame();

        withOldMan.Execute(new GainBeneGesserit());
        without.Execute(new GainBeneGesserit());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withOldMan.State.Notices.Select(n => n.Text), Has.Some.StartWith("Bene Gesserit token:"));
            Assert.That(withOldMan.State.Dice.Unused, Is.EqualTo(without.State.Dice.Unused));
            Assert.That(withOldMan.State.Supremacy, Is.EqualTo(without.State.Supremacy));
        }
    }

    [Test]
    public void DesertHazards_OldMan_StartsByRemovingHim()
    {
        var sections = Builder.DesertHazards(NewGame(ModuleId.OldManOfTheDesert).State).Sections;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sections[0].Key, Is.EqualTo("OldMan"));
            Assert.That(sections[1].Key, Is.EqualTo("Wormsigns"));
            Assert.That(Builder.DesertHazards(NewGame().State).Sections[0].Key, Is.EqualTo("Wormsigns"));
        }
    }

    [Test]
    public void StationCardNote_SandwormNest_OnlyWithTheOldManInPlay()
    {
        var both = NewGame(ModuleId.EcologicalTestingStations, ModuleId.OldManOfTheDesert).State;
        var stationsOnly = NewGame(ModuleId.EcologicalTestingStations).State;
        var nest = TestGame.Content.StationCard("sandworm-nest");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(OldManRules.StationCardNote(both, nest), Does.Contain("no effect"));
            Assert.That(OldManRules.StationCardNote(stationsOnly, nest), Is.Null);
            Assert.That(TestGame.Content.StationCards.Count(c => OldManRules.StationCardNote(both, c) is not null), Is.EqualTo(1));
        }
    }

    [Test]
    public void OldManHelp_Attack_UsesTheWildMakersDice() =>
        Assert.That(OldManHelp.Sections.Single(s => s.Help == HazardAttack.WildMaker).Lines, Has.Some.Contain("6 Combat dice"));

    [Test]
    public void FromSave_GameWithBothModules_KeepsThem()
    {
        var game = NewGame(ModuleId.EcologicalTestingStations, ModuleId.OldManOfTheDesert);

        var loaded = Game.FromSave(TestGame.Content, SaveData.FromJson(game.ToSave().ToJson()));

        Assert.That(loaded.State.Modules, Is.EqualTo(game.State.Modules));
    }
}
