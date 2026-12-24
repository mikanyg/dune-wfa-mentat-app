using Mahdi.Engine.Commands;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;

namespace Mahdi.Engine.Tests;

public class GuidanceTests
{
    private static readonly string[] HazardSectionKeys = ["Wormsigns", "Sandworms", "CoriolisStorms"];

    private static GuidanceBuilder Builder => new(TestGame.Content);

    [Test]
    public void Turn_StrategyResult_FallbackChainNamesTheTargetSietch()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        var target = TestGame.Content.Card(game.State.Tactical.TargetCardId!).Sietch;

        game.Execute(new EnterHarkonnenDie(DieFace.Strategy));
        var guidance = Builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.StepsLabel, Does.Contain("FIRST"));
            Assert.That(guidance.Steps, Has.Length.EqualTo(3));
            Assert.That(guidance.Steps[2].Text, Does.Contain(target));
        }
    }

    [Test]
    public void Turn_LeadershipResult_RequiresALegionWithALeader()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.Leadership));
        var guidance = Builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Notes, Has.Some.Contains("only Legions containing at least 1 Leader"));
            Assert.That(guidance.Steps[0].Text, Does.Contain("Surprise Attack"));
        }
    }

    [Test]
    public void Turn_FeydRauthaSpecial_IsAPlainMoveAndAttackWithHisLegion()
    {
        var game = TestGame.WithFeydRauthaOnBoard();

        game.Execute(new EnterHarkonnenDie(DieFace.Leadership));
        var guidance = Builder.Turn(game.State);
        var texts = new[] { guidance.Headline }
            .Concat(guidance.Steps.SelectMany(s => s.Details.Prepend(s.Text)))
            .Concat(guidance.Notes)
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Title, Is.EqualTo("Leadership: Feyd-Rautha"));
            Assert.That(guidance.Headline, Is.EqualTo("Move and attack with the Legion containing Feyd-Rautha."));
            Assert.That(texts, Has.None.Contains("Surprise Attack"));
            Assert.That(texts, Has.None.Contains("Move 2 different Legions"));
            Assert.That(guidance.Steps[0].Text, Does.StartWith("Attack a Sietch with Feyd-Rautha's Legion"));
            Assert.That(guidance.Steps[1].Text, Does.StartWith("Attack an Atreides Legion with Feyd-Rautha's Legion"));
            Assert.That(guidance.Notes, Has.Some.Contains("card is spent"));
            Assert.That(guidance.Notes, Has.Some.StartsWith("Combat Power:"));

            // The regular Leadership Action stays available as the fallback, with its Surprise Attack.
            Assert.That(guidance.Alternative!.Steps[0].Text, Does.Contain("Surprise Attack"));
            Assert.That(guidance.Alternative.Steps[2].Text, Does.Contain("Move 2 different Legions"));
        }
    }

    [Test]
    public void Turn_BaronHouseSpecial_CarriesTheRegularActionAsAlternative()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.House));
        var guidance = Builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Title, Does.Contain("Baron Harkonnen"));
            Assert.That(guidance.Headline, Does.Contain("Replace 3 Regular Units"));
            Assert.That(guidance.Alternative, Is.Not.Null);
            Assert.That(guidance.Alternative!.Steps[0].Text, Does.Contain("Replace 2 Regular Units"));
        }
    }

    [Test]
    public void Turn_BaronHouseSpecial_UpgradesTheTopEffectAndStillPlacesVehicles()
    {
        // Rulebook p. 40: the solo House Action applies both effects, top one first.
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.House));
        var guidance = Builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Steps, Has.Length.EqualTo(2));
            Assert.That(guidance.Steps[0].Text, Does.Contain("Replace 3 Regular Units with 3 Elite Units"));
            Assert.That(guidance.Steps[1].Text, Does.Contain("1 Harvester and 1 Ornithopter"));
            Assert.That(guidance.Headline, Does.Not.Contain("No Vehicles"));
            Assert.That(guidance.Alternative!.Steps[0].Text, Does.Contain("Replace 2 Regular Units"));
            Assert.That(guidance.Alternative!.Steps[1].Text, Does.Contain("1 Harvester and 1 Ornithopter"));
        }
    }

    [Test]
    public void Turn_MentatResultWithCorrinoNext_NamesTheDeckOrder()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new SetNextDeck(PlanningDeck.Corrino));

        game.Execute(new EnterHarkonnenDie(DieFace.Mentat));

        Assert.That(Builder.Turn(game.State).Headline, Does.Contain("first from Corrino Ally, the second from House Harkonnen"));
    }

    [Test]
    public void Turn_MentatResult_StepsExpandToTheCriteriaTheyName()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.Mentat));
        var steps = Builder.Turn(game.State).Steps;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(steps[0].DetailsLabel, Is.EqualTo("Show the criteria"));
            Assert.That(steps[0].Details, Has.Some.Contains("Deploy in the Settlement containing the Legion with the highest Combat Power"));
            Assert.That(steps[0].Details, Has.Some.Contains("impassable borders"));
            Assert.That(steps[1].DetailsLabel, Is.EqualTo("Show the House criteria"));
            Assert.That(steps[1].Details, Has.Some.Contains("closest to a Sietch"));
            Assert.That(steps[2].DetailsLabel, Is.EqualTo("Show the Vehicle Placement rules"));
            Assert.That(steps[2].Details, Has.Some.Contains("Harvesters in the"));
            Assert.That(steps[2].Details, Has.Some.Contains("Ornithopters in unoccupied Air Zones"));
        }
    }

    [TestCase(DieFace.Strategy)]
    [TestCase(DieFace.Leadership)]
    public void Turn_MilitaryResult_NotesSayHarkonnensIgnoreImpassableBorders(DieFace face)
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(face));
        var guidance = Builder.Turn(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Notes, Has.Some.Contains("ignore impassable borders"));
            Assert.That(guidance.Steps[2].DetailsLabel, Is.EqualTo("Movement rules and tie-breakers"));
            Assert.That(guidance.Steps[2].Details, Has.Some.Contains("If the pool is empty, reveal 1 black and 1 silver token"));
        }
    }

    [Test]
    public void Turn_HouseResult_NotesSayTokensAreRevealedWhenUnitsAreReplaced()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        game.Execute(new EnterHarkonnenDie(DieFace.House));

        Assert.That(Builder.Turn(game.State).Alternative!.Notes, Has.Some.Contains("Deployment tokens in a Legion must be revealed"));
    }

    [Test]
    public void Combat_HarkonnenBattle_NotesExplainRevealingDeploymentTokens()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);

        Assert.That(GuidanceBuilder.Combat(game.State).Notes, Has.Some.Contains("Reveal the Harkonnen Deployment tokens"));
    }

    [Test]
    public void RoundNotes_FirstRoundOnly_ExplainRevealingDeploymentTokens()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        game.Execute(new StartBattle(Attacker.Atreides, BattleTarget.HarkonnenLegion));
        var first = game.State.Battle!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(BattleGuidance.RoundNotes(first), Has.Some.Contains("Reveal the Harkonnen Deployment tokens"));
            Assert.That(BattleGuidance.RoundNotes(first with { Round = 2 }), Has.None.Contains("Reveal the Harkonnen Deployment tokens"));
        }
    }

    [Test]
    public void RoundStart_FirstRound_AtreidesDrawPlanningCardsBeforePrescienceCards()
    {
        var game = TestGame.New();
        game.Execute(new CompleteSetup());

        var guidance = Builder.RoundStart(game.State);
        var steps = guidance.Steps.Select(s => s.Text).ToList();
        var draw = steps.FindIndex(s => s.Contains("1 House Atreides and 1 Fremen Ally Planning card into your hand"));
        var prescience = steps.FindIndex(s => s.Contains("2 Prescience cards"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(draw, Is.GreaterThanOrEqualTo(0));
            Assert.That(prescience, Is.GreaterThan(draw));
            Assert.That(guidance.RuleReference, Does.Contain("15").And.Contain("37"));
        }
    }

    [Test]
    public void VehiclePlacement_FirstRound_UsesTheActiveRow()
    {
        var game = TestGame.New();
        game.Execute(new CompleteSetup());
        game.Execute(new ConfirmRoundStart());

        var guidance = Builder.VehiclePlacement(game.State);

        Assert.That(guidance.Headline, Does.Contain("3 Harvesters, 1 Carryall and 2 Ornithopters"));
    }

    [Test]
    public void Turn_ChoamBanActive_BanAppearsInTheNotes()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        TestGame.SpendAllDice(game);
        game.Execute(new ConfirmDesertHazards());
        game.Execute(new HarvestSpice(0, 0));
        game.Execute(new EndRound());
        TestGame.EnterCardsIfNeeded(game);
        game.Execute(new ConfirmRoundStart());
        game.Execute(new ConfirmVehicles());

        game.Execute(new EnterHarkonnenDie(DieFace.Strategy));

        Assert.That(Builder.Turn(game.State).Notes, Has.Some.Contains("CHOAM Ban"));
    }

    [Test]
    public void Setup_NewGame_ListsTheLeadersInPlayAtTheStart()
    {
        var guidance = GuidanceBuilder.Setup(TestGame.New().State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Steps.Select(s => s.Text), Has.Some.Contains("Baron Harkonnen, Beast Rabban and Captain Aramsham"));
            Assert.That(guidance.Notes, Has.Some.Contains("If you can, you choose"));
        }
    }

    [Test]
    public void Setup_HarkonnenDeploymentTokens_RevealedInTheSettlementsBeforeTheyArePooled()
    {
        var steps = GuidanceBuilder.Setup(TestGame.New().State).Steps.Select(s => s.Text).ToList();
        var reveal = steps.FindIndex(s => s.Contains("1 black and 1 silver Harkonnen Starting Deployment token in each Settlement"));
        var pool = steps.FindIndex(s => s.Contains("into one pool"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reveal, Is.GreaterThanOrEqualTo(0));
            Assert.That(steps[reveal], Does.Contain("flip them faceup and replace them with the matching figures"));
            Assert.That(pool, Is.GreaterThan(reveal));
            Assert.That(GuidanceBuilder.Setup(TestGame.New().State).RuleReference, Does.Contain("37").And.Contain("42"));
        }
    }

    [Test]
    public void DesertHazards_WithoutGameState_CoverWormsignsSandwormsAndCoriolisStorms()
    {
        var guidance = Builder.DesertHazards(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Sections.Select(s => s.Key), Is.EqualTo(HazardSectionKeys));
            Assert.That(guidance.Sections[0].Details, Has.Some.Contains("Burrowing Sandworm"));
            Assert.That(guidance.Sections[1].Lines, Has.Some.Contains("4 Combat dice"));
            Assert.That(guidance.Sections[1].Help, Is.EqualTo(HazardAttack.Sandworm));
            Assert.That(guidance.Sections[2].Lines, Has.Some.Contains("Roll 2 Combat dice"));
            Assert.That(guidance.Sections[2].Help, Is.EqualTo(HazardAttack.CoriolisStorm));
            Assert.That(guidance.Sections[2].Details, Has.Length.EqualTo(4));
            Assert.That(guidance.Sections[2].Details[0], Does.Contain("Bashar Leaders first"));
            Assert.That(guidance.Sections.SelectMany(s => s.Lines), Has.None.Contains("placed this round"));
        }
    }

    [Test]
    public void DesertHazards_DuringARound_NameTheHarvestingSectorAndCarryalls()
    {
        var game = TestGame.InActionResolution(DiceMode.Physical);
        TestGame.SpendAllDice(game);

        var guidance = Builder.DesertHazards(game.State);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(guidance.Sections[0].Lines[0], Does.Contain($"went to the {Builder.HarvestSectorName(game.State)}"));
            Assert.That(guidance.Sections[1].Lines[0], Does.Contain("1 Carryall was placed this round"));
        }
    }

    [Test]
    public void Combat_ReinforcementsOrLandsraadBan_CountsTheDiceOrReportsTheBan()
    {
        var game = TestGame.InActionResolution();
        Assert.That(GuidanceBuilder.Combat(game.State).Headline, Does.Contain("6 Combat dice (2 available)"));

        var banned = game.State with { ActiveBans = [ImperiumPower.Landsraad] };
        Assert.That(GuidanceBuilder.Combat(banned).Headline, Does.Contain("Landsraad Ban"));
    }
}
