using System.Collections.Immutable;
using Mahdi.Engine.Commands;
using Mahdi.Engine.Events;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;
using Mahdi.Engine.Persistence;
using Mahdi.Engine.Rules;

namespace Mahdi.Engine.Tests;

public class LeaderTests
{
    [Test]
    public void Leaders_NewGame_OnlyTheStartingLeadersAreInReserve()
    {
        var state = TestGame.New().State;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(state.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(state.Leaders[LeaderId.BeastRabban].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(state.Leaders[LeaderId.CaptainAramsham].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(state.Leaders[LeaderId.ThufirHawat].Status, Is.EqualTo(LeaderStatus.NotInPlay));
            Assert.That(state.Leaders[LeaderId.FeydRautha].Status, Is.EqualTo(LeaderStatus.NotInPlay));
        }
    }

    [Test]
    public void LeaderSpecial_HouseResult_ReplacesTheRegularActionAndSpendsTheCard()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.House));
        Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.EqualTo(LeaderId.BaronHarkonnen));
        game.Execute(new CompleteHarkonnenTurn());
        Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].CardSpent, Is.True);

        game.Execute(new EnterHarkonnenDie(DieFace.House));
        Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.Null);
    }

    [Test]
    public void CompleteHarkonnenTurn_SpecialNotUsed_KeepsTheCard()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.House));
        game.Execute(new CompleteHarkonnenTurn(SpecialUsed: false));

        Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].CardSpent, Is.False);
    }

    [Test]
    public void RabbanSpecial_RabbanInReserve_OfferedOnlyOnceHeIsOnTheBoard()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.Leadership));
        Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.Null);
        game.Execute(new CompleteHarkonnenTurn());

        // Deployment puts Rabban on the board first (he deploys before other Named Leaders).
        game.Execute(new EnterHarkonnenDie(DieFace.Deployment));
        Assert.That(game.State.Dice.Pending!.DeployLeader, Is.EqualTo(LeaderId.BeastRabban));
        game.Execute(new CompleteHarkonnenTurn());
        Assert.That(game.State.Leaders[LeaderId.BeastRabban].Status, Is.EqualTo(LeaderStatus.OnBoard));

        game.Execute(new EnterHarkonnenDie(DieFace.Leadership));
        Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.EqualTo(LeaderId.BeastRabban));
    }

    [Test]
    public void DeployCandidates_NamedLeadersDeployedOneByOne_RabbanFirstThenNoneLeft()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        var deployed = new List<LeaderId?>();

        for (var i = 0; i < 4; i++)
        {
            game.Execute(new EnterHarkonnenDie(i < 2 ? DieFace.Deployment : DieFace.Strategy));
            deployed.Add(game.State.Dice.Pending!.DeployLeader);
            game.Execute(new CompleteHarkonnenTurn());
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(deployed[0], Is.EqualTo(LeaderId.BeastRabban));
            Assert.That(deployed[1], Is.Not.Null.And.Not.EqualTo(LeaderId.BeastRabban));
        }

        var state = game.State with
        {
            Leaders = game.State.Leaders.ToDictionary(l => l.Key, l => l.Value.Status == LeaderStatus.InReserve
                ? l.Value with { Status = LeaderStatus.OnBoard }
                : l.Value).ToImmutableDictionary(),
        };
        Assert.That(LeaderRules.DeployCandidates(TestGame.Content, state), Is.Empty);
    }

    [Test]
    public void LeaderCard_SpentThisRound_RefreshesAtTheEndOfTheRound()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new EnterHarkonnenDie(DieFace.House));
        game.Execute(new CompleteHarkonnenTurn());

        TestGame.AdvanceToRound(game, 2);

        Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].CardSpent, Is.False);
    }

    [Test]
    public void KillLeader_EmptyTank_ReturnsAfterFiveHarkonnenTurnsWithCardReady()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new KillLeader(LeaderId.BaronHarkonnen));
        Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(LeaderStatus.InTank));

        for (var turn = 1; turn <= 5; turn++)
        {
            game.Execute(new EnterHarkonnenDie(turn % 2 == 0 ? DieFace.Mentat : DieFace.Leadership));
            Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.Not.EqualTo(LeaderId.BaronHarkonnen));
            game.Execute(new CompleteHarkonnenTurn());

            var expected = turn < 5 ? LeaderStatus.InTank : LeaderStatus.InReserve;
            Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(expected), $"after turn {turn}");
        }

        Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].CardSpent, Is.False);
    }

    [Test]
    public void KillLeader_StartSpaceOccupied_BumpsTheLeaderThere()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new KillLeader(LeaderId.BaronHarkonnen));
        game.Execute(new KillLeader(LeaderId.CaptainAramsham));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TankPosition(game, LeaderId.BaronHarkonnen), Is.EqualTo(4));
            Assert.That(TankPosition(game, LeaderId.CaptainAramsham), Is.EqualTo(GameReducer.TankStart));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Baron Harkonnen is bumped"));
        }

        for (var turn = 1; turn <= 5; turn++)
        {
            HarkonnenTurn(game, turn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status,
                    Is.EqualTo(turn < 4 ? LeaderStatus.InTank : LeaderStatus.InReserve), $"Baron after turn {turn}");
                Assert.That(game.State.Leaders[LeaderId.CaptainAramsham].Status,
                    Is.EqualTo(turn < 5 ? LeaderStatus.InTank : LeaderStatus.InReserve), $"Aramsham after turn {turn}");
            }
        }
    }

    [Test]
    public void KillLeader_StartSpaceFree_BumpsNoLeader()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new KillLeader(LeaderId.BaronHarkonnen));
        HarkonnenTurn(game, 1);
        Assert.That(TankPosition(game, LeaderId.BaronHarkonnen), Is.EqualTo(4));

        game.Execute(new KillLeader(LeaderId.CaptainAramsham));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TankPosition(game, LeaderId.BaronHarkonnen), Is.EqualTo(4));
            Assert.That(TankPosition(game, LeaderId.CaptainAramsham), Is.EqualTo(GameReducer.TankStart));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.None.Contains("bumped"));
        }
    }

    [Test]
    public void KillLeader_ContiguousSpacesOccupied_BumpsCascade()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new KillLeader(LeaderId.BaronHarkonnen));
        game.Execute(new KillLeader(LeaderId.BeastRabban));
        game.Execute(new KillLeader(LeaderId.CaptainAramsham));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TankPosition(game, LeaderId.BaronHarkonnen), Is.EqualTo(3));
            Assert.That(TankPosition(game, LeaderId.BeastRabban), Is.EqualTo(4));
            Assert.That(TankPosition(game, LeaderId.CaptainAramsham), Is.EqualTo(5));
        }

        for (var turn = 1; turn <= 3; turn++)
        {
            HarkonnenTurn(game, turn);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(TankPosition(game, LeaderId.BeastRabban), Is.EqualTo(1));
            Assert.That(TankPosition(game, LeaderId.CaptainAramsham), Is.EqualTo(2));
        }
    }

    [Test]
    public void LeaderKilled_GapBehindOccupiedSpaces_CascadeStopsAtTheFirstFreeSpace()
    {
        var state = WithTank(TestGame.InActionResolution(DiceMode.Physical).State,
            (LeaderId.BaronHarkonnen, 5), (LeaderId.BeastRabban, 4), (LeaderId.CaptainAramsham, 2));

        state = GameReducer.Apply(TestGame.Content, state, new LeaderKilled(LeaderId.ThufirHawat));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(state.Leaders[LeaderId.ThufirHawat].TankPosition, Is.EqualTo(5));
            Assert.That(state.Leaders[LeaderId.BaronHarkonnen].TankPosition, Is.EqualTo(4));
            Assert.That(state.Leaders[LeaderId.BeastRabban].TankPosition, Is.EqualTo(3));
            Assert.That(state.Leaders[LeaderId.CaptainAramsham].TankPosition, Is.EqualTo(2));
        }
    }

    [Test]
    public void LeaderKilled_EverySpaceOccupied_LeaderBumpedOffTheLastSpaceLeavesTheTank()
    {
        var state = WithTank(TestGame.InActionResolution(DiceMode.Physical).State,
            (LeaderId.BaronHarkonnen, 5), (LeaderId.BeastRabban, 4), (LeaderId.CaptainAramsham, 3),
            (LeaderId.ThufirHawat, 2), (LeaderId.FeydRautha, 1));
        state = state with { Leaders = state.Leaders.SetItem(LeaderId.ShaddamIV, LeaderState.InReserve) };

        state = GameReducer.Apply(TestGame.Content, state, new LeaderKilled(LeaderId.ShaddamIV));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(state.Leaders[LeaderId.FeydRautha], Is.EqualTo(LeaderState.InReserve));
            Assert.That(state.Leaders[LeaderId.ThufirHawat].TankPosition, Is.EqualTo(1));
            Assert.That(state.Leaders[LeaderId.BaronHarkonnen].TankPosition, Is.EqualTo(4));
            Assert.That(state.Leaders[LeaderId.ShaddamIV].TankPosition, Is.EqualTo(5));
            Assert.That(state.Notices.Select(n => n.Text), Has.Some.Contains("Feyd-Rautha leaves the Regeneration Tank"));
        }
    }

    [Test]
    public void EndBattle_SeveralLeadersKilled_EnterTheTankInListOrder()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new PlaceLeaderOnBoard(LeaderId.BaronHarkonnen));
        game.Execute(new PlaceLeaderOnBoard(LeaderId.CaptainAramsham));
        game.Execute(new StartBattle(Attacker.Atreides, BattleTarget.HarkonnenLegion));

        game.Execute(new EndBattle(BattleOutcome.DefenderDestroyed,
            KilledLeaders: [LeaderId.CaptainAramsham, LeaderId.BaronHarkonnen]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TankPosition(game, LeaderId.CaptainAramsham), Is.EqualTo(4));
            Assert.That(TankPosition(game, LeaderId.BaronHarkonnen), Is.EqualTo(GameReducer.TankStart));
        }
    }

    private static int TankPosition(Game game, LeaderId id)
    {
        var leader = game.State.Leaders[id];
        Assert.That(leader.Status, Is.EqualTo(LeaderStatus.InTank), $"{id} should be in the tank");
        return leader.TankPosition;
    }

    /// <summary>A Harkonnen turn whose face never triggers a special of the Leaders used in these tests.</summary>
    private static void HarkonnenTurn(Game game, int turn)
    {
        game.Execute(new EnterHarkonnenDie(turn % 2 == 0 ? DieFace.Mentat : DieFace.Leadership));
        game.Execute(new CompleteHarkonnenTurn());
    }

    private static GameState WithTank(GameState state, params (LeaderId Id, int Position)[] tank) =>
        state with
        {
            Leaders = tank.Aggregate(state.Leaders,
                (leaders, l) => leaders.SetItem(l.Id, new LeaderState(LeaderStatus.InTank, true, l.Position))),
        };

    [Test]
    public void Supremacy_ReachesOne_HawatEntersPlay()
    {
        var game = TestGame.New();

        TestGame.AdvanceToRound(game, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Supremacy, Is.EqualTo(1));
            Assert.That(game.State.Leaders[LeaderId.ThufirHawat].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Thufir Hawat enters play"));
        }
    }

    [Test]
    public void BringLeaderIntoPlay_FeydNotInPlay_RemovesRabbanAndPutsFeydInReserve()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new BringLeaderIntoPlay(LeaderId.FeydRautha));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Leaders[LeaderId.FeydRautha], Is.EqualTo(LeaderState.InReserve));
            Assert.That(game.State.Leaders[LeaderId.BeastRabban].Status, Is.EqualTo(LeaderStatus.Removed));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Feyd-Rautha enters play"));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Beast Rabban is removed from the game"));
        }
    }

    [Test]
    public void BringLeaderIntoPlay_FeydAlreadyInPlay_IsRejected()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new BringLeaderIntoPlay(LeaderId.FeydRautha));

        Assert.Throws<CommandRejectedException>(() => game.Execute(new BringLeaderIntoPlay(LeaderId.FeydRautha)));
    }

    [Test]
    public void BringLeaderIntoPlay_OtherLeader_IsRejected()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        Assert.Throws<CommandRejectedException>(() => game.Execute(new BringLeaderIntoPlay(LeaderId.ThufirHawat)));
    }

    [Test]
    public void SupremacyStepSix_FeydBroughtInEarly_DoesNotEnterAgain()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new BringLeaderIntoPlay(LeaderId.FeydRautha));
        game.Execute(new PlaceLeaderOnBoard(LeaderId.FeydRautha));
        var target = game.State.Tactical.TargetCardId;

        foreach (var card in TestGame.Content.TacticalCards.Where(c => c.Id != target).Take(2))
        {
            game.Execute(new DestroySietch(card.Id, 3));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Supremacy, Is.EqualTo(6));
            Assert.That(game.State.Leaders[LeaderId.FeydRautha].Status, Is.EqualTo(LeaderStatus.OnBoard));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.None.Contains("Feyd-Rautha enters play"));
        }
    }

    [Test]
    public void FromSave_FeydBroughtInEarly_ReplaysTheSameLeaders()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new BringLeaderIntoPlay(LeaderId.FeydRautha));

        var loaded = Game.FromSave(TestGame.Content, SaveData.FromJson(game.ToSave().ToJson()));

        Assert.That(loaded.State.Leaders, Is.EqualTo(game.State.Leaders));
    }

    [Test]
    public void Supremacy_ReachesSix_FeydRauthaEntersAndRabbanIsRemoved()
    {
        var game = TestGame.InActionResolution();

        game.Execute(new DestroySietch("windgap", 3));
        game.Execute(new DestroySietch("hobars-gap", 3));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Supremacy, Is.EqualTo(6));
            Assert.That(game.State.Leaders[LeaderId.FeydRautha].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(game.State.Leaders[LeaderId.BeastRabban].Status, Is.EqualTo(LeaderStatus.Removed));
        }
    }

    [Test]
    public void Supremacy_ReachesFour_RemindsTheAtreidesOfTheBeneGesseritToken()
    {
        var game = TestGame.InActionResolution();

        game.Execute(new DestroySietch("windgap", 3));
        game.Execute(new DestroySietch("hobars-gap", 1));

        Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Atreides take 1 Bene Gesserit token"));
    }

    [Test]
    public void RemoveLeaderFromGame_Hawat_MohiamEntersAndGrantsABeneGesseritToken()
    {
        var game = TestGame.New();
        TestGame.AdvanceToRound(game, 2);

        game.Execute(new RemoveLeaderFromGame(LeaderId.ThufirHawat));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Leaders[LeaderId.GaiusHelenMohiam].Status, Is.EqualTo(LeaderStatus.InReserve));
            Assert.That(game.State.Notices.Select(n => n.Text), Has.Some.Contains("Bene Gesserit token"));
        }
    }

    [Test]
    public void PlayRageOvercameShaddam_FirstPlay_ShaddamEntersAndASecondPlayIsRejected()
    {
        var game = TestGame.InActionResolution();

        game.Execute(new PlayRageOvercameShaddam());

        Assert.That(game.State.Leaders[LeaderId.ShaddamIV].Status, Is.EqualTo(LeaderStatus.InReserve));
        Assert.Throws<CommandRejectedException>(() => game.Execute(new PlayRageOvercameShaddam()));
    }

    [Test]
    public void HawatSpecial_MentatResult_DrawsHarkonnenCardsSoTheNextDeckIsCorrino()
    {
        var game = TestGame.New(DiceMode.Physical);
        TestGame.AdvanceToRound(game, 2);
        game.Execute(new ConfirmRoundStart());
        game.Execute(new ConfirmVehicles());

        game.Execute(new EnterHarkonnenDie(DieFace.Mentat));
        Assert.That(game.State.Dice.Pending!.SpecialLeader, Is.EqualTo(LeaderId.ThufirHawat));
        game.Execute(new CompleteHarkonnenTurn());

        Assert.That(game.State.NextDeck, Is.EqualTo(PlanningDeck.Corrino));
    }
    [Test]
    public void ChooseDeployLeader_RabbanInReserve_OnlyRabbanCanBeDeployed()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.Deployment));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(LeaderRules.DeployChoices(TestGame.Content, game.State), Is.EqualTo(new[] { LeaderId.BeastRabban }));
            Assert.Throws<CommandRejectedException>(() => game.Execute(new ChooseDeployLeader(LeaderId.BaronHarkonnen)));
        }
    }

    [Test]
    public void ChooseDeployLeader_SecondDeployment_PlayerChoosesTheNamedLeader()
    {
        var game = InSecondDeployment();
        Assert.That(LeaderRules.DeployChoices(TestGame.Content, game.State),
            Is.EquivalentTo(new[] { LeaderId.BaronHarkonnen, LeaderId.CaptainAramsham }));

        game.Execute(new ChooseDeployLeader(LeaderId.CaptainAramsham));
        Assert.That(game.State.Dice.Pending!.DeployLeader, Is.EqualTo(LeaderId.CaptainAramsham));
        game.Execute(new CompleteHarkonnenTurn());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Leaders[LeaderId.CaptainAramsham].Status, Is.EqualTo(LeaderStatus.OnBoard));
            Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(LeaderStatus.InReserve));
        }
    }

    [Test]
    public void ChooseDeployLeader_NoDeploymentOrLeaderOnTheBoard_Rejected()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        Assert.Throws<CommandRejectedException>(() => game.Execute(new ChooseDeployLeader(LeaderId.BaronHarkonnen)));

        game = InSecondDeployment();
        Assert.Throws<CommandRejectedException>(() => game.Execute(new ChooseDeployLeader(LeaderId.BeastRabban)));
    }

    [Test]
    public void Turn_DeployLeaderChosen_NamesTheChosenLeaderAndTheAlternatives()
    {
        var game = InSecondDeployment();
        var builder = new GuidanceBuilder(TestGame.Content);
        game.Execute(new ChooseDeployLeader(LeaderId.CaptainAramsham));

        var guidance = builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Headline, Does.Contain("Captain Aramsham"));
            Assert.That(guidance.Notes, Has.Some.Contains("Baron Harkonnen could be deployed instead"));
        }
    }

    [Test]
    public void Turn_FirstDeployment_ExplainsWhyRabbanComesFirst()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new EnterHarkonnenDie(DieFace.Deployment));

        var guidance = new GuidanceBuilder(TestGame.Content).Turn(game.State);

        Assert.That(guidance.Notes, Has.Some.Contains("deployed before any other Named Leader"));
    }

    [Test]
    public void PlaceLeaderOnBoard_LeaderInReserve_PlacedOnceAndNoLongerDeployable()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new PlaceLeaderOnBoard(LeaderId.BaronHarkonnen));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(game.State.Leaders[LeaderId.BaronHarkonnen].Status, Is.EqualTo(LeaderStatus.OnBoard));
            Assert.That(LeaderRules.DeployCandidates(TestGame.Content, game.State), Does.Not.Contain(LeaderId.BaronHarkonnen));
            Assert.Throws<CommandRejectedException>(() => game.Execute(new PlaceLeaderOnBoard(LeaderId.BaronHarkonnen)));
            Assert.Throws<CommandRejectedException>(() => game.Execute(new PlaceLeaderOnBoard(LeaderId.ThufirHawat)));
        }
    }

    /// <summary>Rabban was deployed with Aramsham's special, so the second Deployment leaves Baron or Aramsham.</summary>
    private static Game InSecondDeployment()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new EnterHarkonnenDie(DieFace.Deployment));
        game.Execute(new CompleteHarkonnenTurn());
        game.Execute(new EnterHarkonnenDie(DieFace.Deployment));
        return game;
    }
}
