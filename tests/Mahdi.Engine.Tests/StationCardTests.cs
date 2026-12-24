using Mahdi.Engine.Commands;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;
using Mahdi.Engine.Modules;
using Mahdi.Engine.Persistence;

namespace Mahdi.Engine.Tests;

/// <summary>The Ecological Testing Station cards, an optional module.</summary>
public class StationCardTests
{
    private const string WaitingCard = "secret-palmary";
    private const string PlayerReminder = "If a Testing Station card left its token on the board";

    private static Game NewGame(DiceMode mode = DiceMode.AppRolls, int seed = 1)
    {
        var game = new Game(TestGame.Content, mode, seed, ModuleId.EcologicalTestingStations);
        game.Execute(new CompleteSetup());
        return game;
    }

    private static void DrawAll(Game game)
    {
        for (var i = 0; i < TestGame.Content.StationCards.Length; i++)
        {
            game.Execute(new DrawStationCard());
        }
    }

    private static string FirstEndStep(Game game) => new GuidanceBuilder(TestGame.Content).EndOfRound(game.State).Steps[0].Text;

    [Test]
    public void StationCards_Content_HasSixCardsAndOneThatKeepsItsToken()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TestGame.Content.StationCards.Select(c => c.Id).Distinct().Count(), Is.EqualTo(6));
            Assert.That(TestGame.Content.StationCards.Single(c => c.KeepsToken).Id, Is.EqualTo(WaitingCard));
        }
    }

    [Test]
    public void DrawStationCard_SixTimes_DrawsEveryCardOnceAndThenIsRejected()
    {
        var game = NewGame();

        DrawAll(game);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.StationCards.Select(c => c.CardId), Is.EquivalentTo(TestGame.Content.StationCards.Select(c => c.Id)));
            Assert.That(() => game.Execute(new DrawStationCard()), Throws.TypeOf<CommandRejectedException>());
        }
    }

    [Test]
    public void DrawStationCard_ModuleNotInPlay_IsRejected()
    {
        var game = TestGame.InActionResolution();

        Assert.That(() => game.Execute(new DrawStationCard()), Throws.TypeOf<CommandRejectedException>());
    }

    [Test]
    public void DrawStationCard_PlayerDriven_IsRejected()
    {
        var game = NewGame(DiceMode.Physical);

        Assert.That(() => game.Execute(new DrawStationCard()), Throws.TypeOf<CommandRejectedException>());
    }

    [Test]
    public void Undo_AfterDrawingAStationCard_DrawsTheSameCardAgain()
    {
        var game = NewGame(seed: 5);
        game.Execute(new DrawStationCard());
        var first = game.State.StationCards[0].CardId;

        game.Undo();
        Assert.That(game.State.StationCards, Is.Empty);
        game.Execute(new DrawStationCard());

        Assert.That(game.State.StationCards[0].CardId, Is.EqualTo(first));
    }

    [Test]
    public void DrawStationCard_LastWasUsedAtTheTable_MarksItAndDrawsAnother()
    {
        var game = NewGame(DiceMode.Physical);
        game.Execute(new ChangeDiceMode(DiceMode.AppRolls));
        game.Execute(new DrawStationCard());

        game.Execute(new DrawStationCard(LastWasUsed: true));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.StationCards[0].UsedBefore, Is.True);
            Assert.That(game.State.StationCards[1].UsedBefore, Is.False);
            Assert.That(game.State.StationCards[1].CardId, Is.Not.EqualTo(game.State.StationCards[0].CardId));
        }
    }

    [Test]
    public void DrawStationCard_LastWasUsedInAFullyAppDrivenGame_IsRejected()
    {
        var game = NewGame();
        game.Execute(new DrawStationCard());

        Assert.That(() => game.Execute(new DrawStationCard(LastWasUsed: true)), Throws.TypeOf<CommandRejectedException>());
    }

    [Test]
    public void FromSave_GameWithStationCards_KeepsTheModuleAndTheCards()
    {
        var game = NewGame();
        game.Execute(new DrawStationCard());

        var loaded = Game.FromSave(TestGame.Content, SaveData.FromJson(game.ToSave().ToJson()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(loaded.State.Modules, Is.EqualTo(new[] { ModuleId.EcologicalTestingStations }));
            Assert.That(loaded.State.StationCards, Is.EqualTo(game.State.StationCards));
        }
    }

    [Test]
    public void FromSave_SaveFromBeforeModules_LoadsWithoutModules()
    {
        var json = TestGame.InActionResolution().ToSave().ToJson();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json, Does.Not.Contain("modules"));
            Assert.That(Game.FromSave(TestGame.Content, SaveData.FromJson(json)).State.Modules, Is.Empty);
        }
    }

    [Test]
    public void Setup_StationCards_AddsAStepForTheModeOnlyWhenInPlay()
    {
        static string LastStep(GameState state) => GuidanceBuilder.Setup(state).Steps[^1].Text;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(LastStep(NewGame().State), Does.Contain("the app draws them for you"));
            Assert.That(LastStep(NewGame(DiceMode.Physical).State), Does.StartWith("Shuffle the 6 Ecological Testing Station cards"));
            Assert.That(LastStep(TestGame.New().State), Does.StartWith("Leader cards in play"));
        }
    }

    [Test]
    public void EndOfRound_WaitingCardDrawnByTheApp_RemindsFirstAndOnlyInThatRound()
    {
        var game = NewGame();
        Assert.That(FirstEndStep(game), Does.StartWith("Atreides: claim"));

        DrawAll(game);
        Assert.That(FirstEndStep(game), Does.StartWith("Secret Palmary:"));

        TestGame.AdvanceToRound(game, 2);
        Assert.That(FirstEndStep(game), Does.StartWith("Atreides: claim"));
    }

    [Test]
    public void EndOfRound_PlayerDriven_RemindsWithoutNamingTheCard()
    {
        var game = NewGame(DiceMode.Physical);

        Assert.That(FirstEndStep(game), Does.StartWith(PlayerReminder));
    }

    [Test]
    public void EndOfRound_SwitchedToAppDriven_KeepsThePlayerReminderForThatRoundOnly()
    {
        var game = NewGame(DiceMode.Physical);
        game.Execute(new ChangeDiceMode(DiceMode.AppRolls));
        Assert.That(FirstEndStep(game), Does.StartWith(PlayerReminder));

        TestGame.AdvanceToRound(game, 2);
        Assert.That(FirstEndStep(game), Does.StartWith("Atreides: claim"));
    }

    [Test]
    public void EndOfRound_WaitingCardUsedEarlierAtTheTable_DoesNotNameIt()
    {
        var game = NewGame(DiceMode.Physical);
        TestGame.AdvanceToRound(game, 2);
        game.Execute(new ChangeDiceMode(DiceMode.AppRolls));
        TestGame.AdvanceToRound(game, 3);

        // Every card but the last turns out to be used already, so the waiting card is one of them unless it came last.
        game.Execute(new DrawStationCard());
        while (game.State.StationCards[^1].CardId != WaitingCard)
        {
            game.Execute(new DrawStationCard(LastWasUsed: true));
        }

        Assert.That(FirstEndStep(game), Does.StartWith("Secret Palmary:"));
        if (game.State.StationCards.Length < TestGame.Content.StationCards.Length)
        {
            game.Execute(new DrawStationCard(LastWasUsed: true));
            Assert.That(FirstEndStep(game), Does.StartWith("Atreides: claim"));
        }
    }
}
