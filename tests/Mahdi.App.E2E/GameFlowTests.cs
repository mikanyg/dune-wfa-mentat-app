using System.Text.RegularExpressions;

namespace Mahdi.App.E2E;

public sealed partial class GameFlowTests(string device) : DeviceTest(device)
{
    [Test]
    public async Task GamePage_FullRoundWithTheAppRollingTheDice_ReachesRoundTwo()
    {
        await StartGameAsync(seed: 11);
        await SnapshotAsync("01-setup");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("RoundStart");
        await Expect(ById("target-card")).ToBeVisibleAsync();
        await SnapshotAsync("02-round-start");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("VehiclePlacement");
        await Expect(ById("vehicle-guidance")).ToContainTextAsync("3 Harvesters, 1 Carryall and 2 Ornithopters");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("ActionResolution");
        await SnapshotAsync("03-war-table");

        for (var turn = 1; turn <= 8; turn++)
        {
            await Tap("roll-die");
            await Expect(ById("result-card")).ToBeVisibleAsync();
            await Expect(ById("turn-guidance")).Not.ToBeEmptyAsync();
            if (turn == 1)
            {
                await SnapshotAsync("04-result");
            }

            // The main action stays reachable without scrolling, also on the phone.
            await Expect(ById("complete-turn")).ToBeInViewportAsync();

            await Tap("complete-turn");
        }

        // FAQ: the phase ends as soon as the Harkonnens spend their last die.
        await ExpectPhaseAsync("DesertHazards");
        await Expect(ById("notice").First).ToContainTextAsync("Action Resolution is over");

        await Tap("confirm-phase");
        await ExpectPhaseAsync("SpiceHarvesting");
        for (var i = 0; i < 3; i++)
        {
            await Tap("deep-plus");
        }

        await Expect(ById("spice-total")).ToContainTextAsync("6 spice");
        await SnapshotAsync("05-spice");
        await Expect(ById("harvest-spice")).ToBeInViewportAsync();
        await Tap("harvest-spice");
        await ExpectPhaseAsync("EndOfRound");
        await Expect(ById("spice-summary")).ToHaveTextAsync("Spice: all markers kept");
        await Expect(ById("important-step")).ToContainTextAsync("from 0 to 1");

        await Tap("confirm-phase");
        await ExpectPhaseAsync("RoundStart");
        await Expect(ById("supremacy")).ToHaveAttributeAsync("data-value", "1");
        await Expect(ById("round")).ToHaveTextAsync("Round 2");

        // Supremacy step 1 brings Thufir Hawat into play.
        await Expect(ById("leader-ThufirHawat")).ToHaveCountAsync(1);
        await Expect(Page.GetByText("Thufir Hawat enters play")).ToBeVisibleAsync();
    }

    [Test]
    public async Task FacePicker_ResultWithThreeSpentDice_GreyedOut()
    {
        await StartGameAsync(seed: 12, physicalDice: true);
        await AdvanceToActionsAsync();
        await Expect(ById("face-picker")).ToBeVisibleAsync();

        for (var i = 0; i < 3; i++)
        {
            await Tap("face-Strategy");
            await Expect(ById("result-face")).ToHaveTextAsync("Strategy");
            await Tap("complete-turn");
        }

        await Expect(ById("face-Strategy")).ToBeDisabledAsync();
        await Expect(ById("face-Strategy")).ToContainTextAsync("roll again");
        await Expect(ById("face-Mentat")).ToBeEnabledAsync();
        await SnapshotAsync("physical-blocked");
    }

    [Test]
    public async Task ResultCard_NamedLeaderSpecialToggledOff_FallsBackToTheRegularAction()
    {
        await StartGameAsync(seed: 13, physicalDice: true);
        await AdvanceToActionsAsync();

        await Tap("face-House");
        await Expect(ById("result-title")).ToHaveTextAsync("House: Baron Harkonnen");
        await Expect(ById("turn-guidance")).ToContainTextAsync("Replace 3 Regular Units");
        // Solo House Action applies both effects (rulebook p. 40): the Baron also places the Vehicles.
        await Expect(ById("turn-guidance")).ToContainTextAsync("1 Harvester and 1 Ornithopter");

        await Tap("special-toggle");
        await Expect(ById("turn-guidance")).ToContainTextAsync("Replace 2 Regular Units");
        await Tap("complete-turn");

        // The special was not used, so the Baron's card is still ready for the next House result.
        await Tap("face-House");
        await Expect(ById("result-title")).ToHaveTextAsync("House: Baron Harkonnen");
    }

    [Test]
    public async Task TacticalCardPicker_PlayerDrivenMode_EntersTheCardsThePlayerDraws()
    {
        await OpenAsync("new?seed=40");
        await Expect(ById("mode-physical")).ToContainTextAsync("Player-driven");
        await Tap("mode-physical");
        await Tap("start-game");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("RoundStart");

        // Step 1: the Harvesting Sector card.
        await Expect(ById("card-picker")).ToHaveAttributeAsync("data-mode", "harvest");
        await Expect(ById("confirm-phase")).ToHaveCountAsync(0);
        await SnapshotAsync("picker-harvest");
        await Tap("pick-rock-outcroppings");

        // Step 2: the Target card. A card in the Harvesting Sector is discarded and the player draws again.
        await Expect(ById("card-picker")).ToHaveAttributeAsync("data-mode", "target");
        await Expect(ById("pick-rock-outcroppings")).ToBeDisabledAsync();
        await Expect(ById("pick-bight-of-the-cliff")).ToHaveAttributeAsync("data-state", "same-sector");
        await Tap("pick-bight-of-the-cliff");
        await Expect(ById("picker-warning")).ToContainTextAsync("shows the Harvesting Sector");
        await Expect(ById("pick-bight-of-the-cliff")).ToHaveAttributeAsync("data-state", "discarded");
        await SnapshotAsync("picker-target");
        await Tap("pick-gara-kulon");

        await Expect(ById("card-picker")).ToHaveCountAsync(0);
        await Expect(ById("target-card")).ToContainTextAsync("Gara Kulon");
        await Expect(ById("round-guidance")).ToContainTextAsync("Bight-of-the-Cliff");
        await Expect(ById("round-guidance")).ToContainTextAsync("1 House Atreides and 1 Fremen Ally Planning card into your hand");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("VehiclePlacement");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("ActionResolution");

        // The Target Sietch falls: the player draws the new Target card before the next Harkonnen turn.
        await Tap("open-sietch");
        await Tap("sietch-gara-kulon");
        await Tap("rank-1");
        await Expect(ById("card-picker")).ToHaveAttributeAsync("data-mode", "target");
        await Expect(ById("face-picker")).ToHaveCountAsync(0);
        await Expect(ById("pick-gara-kulon")).ToHaveAttributeAsync("data-state", "discarded");
        await SnapshotAsync("picker-redraw");
        await Tap("pick-tasmin-sink");

        await Expect(ById("card-picker")).ToHaveCountAsync(0);
        await Expect(Page.GetByText("New Target Sietch: Tasmin Sink")).ToBeVisibleAsync();
        await Expect(ById("face-picker")).ToBeVisibleAsync();
        await OpenTargetsAsync();
        await Expect(ById("target-sietch")).ToHaveTextAsync("Tasmin Sink");
    }

    [Test]
    public async Task EventSheet_TargetSietchDestroyed_DrawsANewTarget()
    {
        await StartGameAsync(seed: 14);
        await AdvanceToActionsAsync();
        await OpenTargetsAsync();
        var target = await ById("target-sietch").TextContentAsync();
        await CloseTargetsAsync();

        await Tap("open-sietch");
        await Expect(ById("event-sheet")).ToBeVisibleAsync();
        await Page.Locator(".choice:has(.choice-tag)").ClickAsync();
        await SnapshotAsync("sietch-destroyed");
        await Tap("rank-2");

        await Expect(ById("event-sheet")).ToHaveCountAsync(0);
        await Expect(ById("supremacy")).ToHaveAttributeAsync("data-value", "2");
        await Expect(Page.GetByText("New Target Sietch")).ToBeVisibleAsync();
        await OpenTargetsAsync();
        await Expect(ById("target-sietch")).Not.ToHaveTextAsync(target!);
    }

    [Test]
    public async Task TacticalCardsSheet_OpenedFromHarkonnenTargets_ShowsBothTacticalCards()
    {
        await StartGameAsync(seed: 11);
        await AdvanceToActionsAsync();
        await OpenTargetsAsync();

        await Expect(ById("tc-harvest")).ToContainTextAsync("Harvesting Sector");
        await Expect(ById("harvest-sector")).ToHaveTextAsync("North-West Sector");
        await Expect(ById("tc-target")).ToContainTextAsync("Target Sietch");
        await Expect(ById("target-sietch")).ToHaveTextAsync("Sihaya Ridge");
        await SnapshotAsync("harkonnen-targets");

        await Tap("tc-close");
        await Expect(ById("tc-sheet")).ToHaveCountAsync(0);
    }

    /// <summary>Opens the Harkonnen Targets sheet from the rail (sliding the rail out on the phone first).</summary>
    private async Task OpenTargetsAsync()
    {
        if (IsPhone && await ById("open-targets").IsHiddenAsync())
        {
            await Tap("rail-toggle");
        }

        await Tap("open-targets");
        await Expect(ById("tc-sheet")).ToBeVisibleAsync();
    }

    /// <summary>Closes the Harkonnen Targets sheet and, on the phone, slides the rail back in.</summary>
    private async Task CloseTargetsAsync()
    {
        await Tap("tc-close");
        if (IsPhone && await ById("open-targets").IsVisibleAsync())
        {
            await Tap("rail-toggle");
        }
    }

    [Test]
    public async Task EventSheet_DrawToReinforcements_ShowsTheDeckOrderAndKeepsTheNextDeck()
    {
        await StartGameAsync(seed: 20);
        await AdvanceToActionsAsync();

        await Tap("open-events");
        await Tap("ev-draw");
        await Expect(ById("draw-2")).ToContainTextAsync("Harkonnen, Corrino");
        await SnapshotAsync("add-reinforcements");
        await Tap("draw-2");

        await Expect(ById("reinforcements")).ToHaveAttributeAsync("data-count", "4");
        await Expect(ById("next-deck")).ToContainTextAsync("Harkonnen");
    }

    [Test]
    public async Task WarTable_AppRollsTheDie_FliesInFromTheWindowEdgeAndLandsOnTheResult()
    {
        await StartGameAsync(seed: 28);
        await AdvanceToActionsAsync();

        await Tap("roll-die");
        var style = await ById("die-roll").GetAttributeAsync("style") ?? "";
        var distance = int.Parse(style.Split("--die-throw: ")[1].Split("px")[0]);

        // The die is gone once it has landed, and the plain result has taken its place.
        await Expect(ById("die-roll")).ToHaveCountAsync(0);
        await Expect(ById("complete-turn")).ToBeInViewportAsync();
        var landed = await Page.Locator(".result-die").BoundingBoxAsync();
        Assert.That(distance, Is.GreaterThan(landed!.X + landed.Width), "the throw starts outside the window");

        // A reload shows the result at once, without rolling again.
        await ReloadAsync();
        await Expect(ById("complete-turn")).ToBeVisibleAsync();
        await Expect(ById("die-roll")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Undo_AfterARoll_RevertsTheLastStep()
    {
        await StartGameAsync(seed: 16);
        await AdvanceToActionsAsync();

        await Tap("roll-die");
        await Expect(ById("result-card")).ToBeVisibleAsync();
        await Tap("undo");

        await Expect(ById("result-card")).ToHaveCountAsync(0);
        await Expect(ById("roll-die")).ToBeVisibleAsync();
        await Expect(ById("dice-unused")).ToHaveAttributeAsync("data-count", "8");
    }

    [Test]
    public async Task GamePage_Reload_ResumesTheSavedGame()
    {
        await StartGameAsync(seed: 17);
        await AdvanceToActionsAsync();
        for (var i = 0; i < 2; i++)
        {
            await Tap("roll-die");
            await Tap("complete-turn");
        }

        await Expect(ById("dice-unused")).ToHaveAttributeAsync("data-count", "6");

        await ReloadAsync();
        await ExpectPhaseAsync("ActionResolution");
        await Expect(ById("dice-unused")).ToHaveAttributeAsync("data-count", "6");

        await OpenAsync("");
        await Expect(ById("continue-game")).ToContainTextAsync("Round 1");
    }

    [Test]
    public async Task SaveWarning_StorageBlocked_ShownUntilDismissedOrSavingWorksAgain()
    {
        await StartGameAsync(seed: 27);
        await Expect(ById("save-warning")).ToHaveCountAsync(0);

        await BlockStorageAsync(true);
        await Tap("confirm-phase");
        await ExpectPhaseAsync("RoundStart");
        await Expect(ById("save-warning")).ToContainTextAsync("Your game is not being saved");
        await SnapshotAsync("save-warning");

        // Dismissed: it stays away while saving keeps failing.
        await Tap("save-warning-close");
        await Expect(ById("save-warning")).ToHaveCountAsync(0);
        await Tap("confirm-phase");
        await ExpectPhaseAsync("VehiclePlacement");
        await Expect(ById("save-warning")).ToHaveCountAsync(0);

        // Saving works again, then fails again: the warning returns, and the next good save clears it.
        await BlockStorageAsync(false);
        await Tap("confirm-phase");
        await ExpectPhaseAsync("ActionResolution");
        await BlockStorageAsync(true);
        await Tap("roll-die");
        await Expect(ById("save-warning")).ToBeVisibleAsync();
        await BlockStorageAsync(false);
        await Tap("complete-turn");
        await Expect(ById("save-warning")).ToHaveCountAsync(0);
    }

    /// <summary>Makes localStorage writes throw, as a full or blocked browser storage does.</summary>
    private async Task BlockStorageAsync(bool blocked)
    {
        await Page.EvaluateAsync(
            """
            blocked => {
                window.realSetItem ??= Storage.prototype.setItem;
                Storage.prototype.setItem = blocked
                    ? () => { throw new DOMException("Blocked by the test", "QuotaExceededError"); }
                    : window.realSetItem;
            }
            """,
            blocked);
    }

    [TestCase("{ not json", "it is corrupt")]
    [TestCase("""{"version":999,"diceMode":"AppRolls","seed":1,"history":[]}""", "its version is 999")]
    public async Task HomePage_UnusableSave_IsIgnoredAndLogged(string save, string reason)
    {
        await OpenAsync("");
        await Page.EvaluateAsync("save => localStorage.setItem(\"mahdi.save.v1\", save)", save);

        await Page.RunAndWaitForConsoleMessageAsync(
            () => ReloadAsync(),
            new() { Predicate = m => m.Text.Contains($"Ignored the saved game: {reason}", StringComparison.Ordinal) });

        await Expect(ById("continue-game")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ThemeToggle_DarkThemeChosen_RememberedAcrossVisits()
    {
        await StartGameAsync(seed: 18);
        await AdvanceToActionsAsync();
        var html = Page.Locator("html");
        await Expect(html).ToHaveAttributeAsync("data-theme", "light");
        await SnapshotAsync("theme-light");

        await Tap("theme-toggle");
        await Expect(html).ToHaveAttributeAsync("data-theme", "dark");
        await SnapshotAsync("theme-dark");

        await ReloadAsync();
        await ExpectPhaseAsync("ActionResolution");
        await Expect(html).ToHaveAttributeAsync("data-theme", "dark");
    }

    [Test]
    public async Task StateRail_OnThePhone_CollapsesToAStrip()
    {
        await StartGameAsync(seed: 19);
        await AdvanceToActionsAsync();

        if (IsPhone)
        {
            await Expect(ById("rail-map")).ToBeHiddenAsync();
            await Tap("rail-toggle");
            await Expect(ById("rail-map")).ToBeVisibleAsync();
            await SnapshotAsync("rail-open");
        }
        else
        {
            await Expect(ById("rail-toggle")).ToBeHiddenAsync();
            await Expect(ById("rail-map")).ToBeVisibleAsync();
        }
    }

    [Test]
    public async Task StateRail_TapBesideTheOpenPanel_OnlyClosesThePanel()
    {
        await StartGameAsync(seed: 19);
        await AdvanceToActionsAsync();
        if (!IsPhone)
        {
            await Expect(ById("rail-backdrop")).ToHaveCountAsync(0);
            return;
        }

        await Tap("rail-toggle");
        await Expect(ById("rail-map")).ToBeVisibleAsync();

        // Tap the part of the roll button that the panel leaves uncovered.
        var roll = (await ById("roll-die").BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(roll.X + roll.Width - 20, roll.Y + (roll.Height / 2));

        await Expect(ById("rail-map")).ToBeHiddenAsync();
        await Expect(ById("rail-toggle")).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(ById("roll-die")).ToBeVisibleAsync(); // the die was not rolled
        await Expect(ById("result-card")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task StateRail_PhoneWithANotch_PanelLeavesTheStripUncovered()
    {
        await StartGameAsync(seed: 19);
        await AdvanceToActionsAsync();
        if (!IsPhone)
        {
            await Expect(ById("rail-toggle")).ToBeHiddenAsync();
            return;
        }

        // The emulated iPhone has no safe area, so set the inset a real one reports in landscape.
        await Page.EvaluateAsync("document.documentElement.style.setProperty('--safe-left', '59px')");
        await Tap("rail-toggle");

        var strip = (await ById("rail-toggle").BoundingBoxAsync())!;
        var panel = (await ById("phase-stepper").BoundingBoxAsync())!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(strip.X, Is.EqualTo(59).Within(1), "the strip moves clear of the notch");
            Assert.That(panel.X, Is.GreaterThanOrEqualTo(strip.X + strip.Width), "the panel starts beside the strip");
        }

        await SnapshotAsync("rail-open-notch");

        await Tap("rail-toggle");
        await Expect(ById("rail-map")).ToBeHiddenAsync();
    }

    [Test]
    public async Task PhaseStepper_VehiclePlacement_FollowsTheRound()
    {
        await StartGameAsync(seed: 11);
        await Tap("confirm-phase");
        await Tap("confirm-phase");
        await ExpectPhaseAsync("VehiclePlacement");
        if (IsPhone)
        {
            await Tap("rail-toggle");
        }

        await Expect(ById("phase-stepper")).ToBeVisibleAsync();
        await Expect(ById("step-VehiclePlacement")).ToHaveAttributeAsync("aria-current", "step");
        await Expect(ById("step-VehiclePlacement")).ToHaveAttributeAsync("data-owner", "Harkonnen");
        await Expect(ById("step-RoundStart")).ToHaveClassAsync(DoneStep());
        await Expect(ById("step-DesertHazards")).ToHaveAttributeAsync("data-owner", "Atreides");
        await Expect(ById("step-DesertHazards")).Not.ToHaveAttributeAsync("aria-current", "step");
        await SnapshotAsync("phase-stepper");
    }

    [GeneratedRegex(@"\bdone\b")]
    private static partial Regex DoneStep();

    [Test]
    public async Task StateRail_ActionResolution_ShowsTheSectionsFromStepperToImperiumInOrder()
    {
        await StartGameAsync(seed: 11);
        await AdvanceToActionsAsync();
        if (IsPhone)
        {
            await Tap("rail-toggle");
        }

        var tops = new List<float>();
        foreach (var id in RailOrder)
        {
            tops.Add((await ById(id).BoundingBoxAsync())!.Y);
        }

        Assert.That(tops, Is.Ordered.Ascending, string.Join(", ", RailOrder));
    }

    private static readonly string[] RailOrder =
        ["phase-stepper", "rail-target", "rail-dice", "rail-reinforcements", "rail-leaders", "rail-imperium"];

    [Test]
    public async Task SectorMap_InTheRail_ShowsTheHarvestingSectorAndTheTargetSietch()
    {
        await StartGameAsync(seed: 11);
        await Expect(ById("rail-map")).ToHaveCountAsync(0); // no Tactical cards drawn yet
        await AdvanceToActionsAsync();

        if (IsPhone)
        {
            // The icon strip shows a small map; tapping the strip opens the full rail.
            await Expect(ById("strip-map")).ToBeVisibleAsync();
            await Tap("rail-toggle");
        }

        var map = ById("rail-map");
        await Expect(map).ToBeVisibleAsync();
        var harvest = await map.GetAttributeAsync("data-harvest");
        var target = await map.GetAttributeAsync("data-target");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(harvest, Is.Not.Null.And.Not.Empty);
            Assert.That(target, Is.Not.Null.And.Not.Empty);
            Assert.That(target, Is.Not.EqualTo(harvest), "the Target card is redrawn when it shows the Harvesting Sector");
            Assert.That(await map.GetAttributeAsync("data-pin"), Does.Match(PinPattern()));
        }

        await SnapshotAsync("rail-map");
    }

    [GeneratedRegex(@"^\d+,\d+$")]
    private static partial Regex PinPattern();

    [Test]
    public async Task CombatPowerSheet_LinkOnTheDeploymentCard_OpensTheHelp()
    {
        await StartGameAsync(seed: 21, physicalDice: true);
        await AdvanceToActionsAsync();
        await Tap("face-Deployment");
        await Expect(ById("result-face")).ToHaveTextAsync("Deployment");
        await SnapshotAsync("deployment-combat-power-link");

        await ById("turn-guidance").GetByTestId("cp-link").First.ClickAsync();

        await Expect(ById("cp-sheet")).ToBeVisibleAsync();
        await Expect(ById("cp-example-total")).ToHaveTextAsync("7");
        await Expect(ById("cp-ties")).ToContainTextAsync("Sardaukar or Fedaykin Unit");
        await SnapshotAsync("combat-power-help");

        await Tap("cp-close");
        await Expect(ById("cp-sheet")).ToHaveCountAsync(0);
        await Expect(ById("result-card")).ToBeVisibleAsync();
    }

    [Test]
    public async Task CombatPowerSheet_QuickActionsAndBattleSheet_OpensFromBoth()
    {
        await StartGameAsync(seed: 22);
        await AdvanceToActionsAsync();

        await Tap("open-combat-power");
        await Expect(ById("cp-sheet")).ToBeVisibleAsync();
        await Tap("cp-close");
        await Expect(ById("cp-sheet")).ToHaveCountAsync(0);

        // A Harkonnen attack's battle notes link to the same help, which opens on top of the battle sheet.
        await Tap("open-battle");
        await Tap("battle-switch-attacker");
        await Tap("battle-target-AtreidesLegion");
        await Tap("battle-begin");
        await ById("battle-sheet").GetByTestId("cp-link").First.ClickAsync();
        await Expect(ById("cp-sheet")).ToBeVisibleAsync();
        await Tap("cp-close");
        await Expect(ById("battle-sheet")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ResultCard_SecondDeployment_LetsThePlayerChooseTheNamedLeader()
    {
        await StartGameAsync(seed: 23, physicalDice: true);
        await AdvanceToActionsAsync();

        // Beast Rabban must be deployed first, so there is nothing to choose.
        await Tap("face-Deployment");
        await Expect(ById("turn-guidance")).ToContainTextAsync("Beast Rabban");
        await Expect(ById("deploy-leader")).ToHaveCountAsync(0);
        await Tap("complete-turn");

        await Tap("face-Deployment");
        await Expect(ById("deploy-leader")).ToBeVisibleAsync();
        await Expect(ById("deploy-leader-BaronHarkonnen")).ToHaveAttributeAsync("aria-pressed", "true");
        await Tap("deploy-leader-CaptainAramsham");
        await Expect(ById("deploy-leader-CaptainAramsham")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(ById("deploy-leader-BaronHarkonnen")).ToHaveAttributeAsync("aria-pressed", "false");
        await Expect(ById("guidance-headline")).ToContainTextAsync("Captain Aramsham");
        await SnapshotAsync("deploy-leader-choice");
        await Tap("complete-turn");

        await OpenRailAsync();
        await Expect(ById("leader-CaptainAramsham")).ToContainTextAsync("on board");
        await Expect(ById("leader-BaronHarkonnen")).ToContainTextAsync("ready");
    }

    [Test]
    public async Task LeaderChip_LeaderInReserve_CanBeMarkedAsOnTheBoard()
    {
        await StartGameAsync(seed: 24, physicalDice: true);
        await AdvanceToActionsAsync();
        await OpenRailAsync();

        await ById("leader-BaronHarkonnen").GetByTestId("leader-chip").ClickAsync();
        await Tap("leader-on-board");
        await Expect(ById("leader-BaronHarkonnen")).ToContainTextAsync("on board");

        // Leaders on the board offer no "Placed on the board" action.
        await ById("leader-BaronHarkonnen").GetByTestId("leader-chip").ClickAsync();
        await Expect(ById("leader-on-board")).ToHaveCountAsync(0);
        await Expect(ById("leader-killed")).ToBeVisibleAsync();
        await SnapshotAsync("leader-on-board");

        await Tap("undo");
        await Expect(ById("leader-BaronHarkonnen")).ToContainTextAsync("ready");
    }

    [Test]
    public async Task EventSheet_FeydRauthaBroughtInByACard_ReplacesRabbanInTheLeaders()
    {
        await StartGameAsync(seed: 25);
        await AdvanceToActionsAsync();

        await Tap("open-events");
        await SnapshotAsync("feyd-rautha-tile");
        await Tap("ev-feyd");

        await Expect(ById("notices")).ToContainTextAsync("Feyd-Rautha enters play");
        await Expect(ById("notices")).ToContainTextAsync("Beast Rabban is removed from the game");
        await OpenRailAsync();
        await Expect(ById("leader-FeydRautha")).ToContainTextAsync("Feyd-Rautha");
        await Expect(ById("leader-BeastRabban")).ToHaveCountAsync(0);

        // Feyd-Rautha is in play now, so the tile is gone.
        if (IsPhone)
        {
            await Tap("rail-toggle");
        }

        await Tap("open-events");
        await Expect(ById("ev-feyd")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ResultCard_MentatResult_ExpandsTheHouseCriteriaInPlace()
    {
        await StartGameAsync(seed: 26, physicalDice: true);
        await AdvanceToActionsAsync();

        await Tap("face-Mentat");
        // Steps: deploy/move/attack, place or replace Units (House criteria), place Vehicles.
        var toggles = ById("turn-guidance").GetByTestId("step-details-toggle");
        await Expect(toggles.Nth(0)).ToHaveTextAsync("Show the criteria");
        await Expect(toggles.Nth(1)).ToHaveTextAsync("Show the House criteria");
        await Expect(toggles.Nth(2)).ToHaveTextAsync("Show the Vehicle Placement rules");

        await toggles.Nth(1).ClickAsync();
        var house = toggles.Nth(1).Locator("xpath=..");
        await Expect(house).ToHaveAttributeAsync("open", "");
        await Expect(house).ToContainTextAsync("The Harkonnen Legion(s) closest to a Sietch.");
        await SnapshotAsync("mentat-house-criteria");
    }

    private async Task OpenRailAsync()
    {
        if (IsPhone)
        {
            await Tap("rail-toggle");
        }
    }

    [Test]
    public async Task DesertHazardsCard_DesertHazardsPhase_ExplainsEachHazardAndLinksToTheHitsHelp()
    {
        await StartGameAsync(seed: 25);
        await AdvanceToActionsAsync();
        for (var turn = 1; turn <= 8; turn++)
        {
            await Tap("roll-die");
            await Tap("complete-turn");
        }

        await ExpectPhaseAsync("DesertHazards");
        await Expect(ById("hazards-section-Wormsigns")).ToContainTextAsync("This round's Harvesters went to the");
        await Expect(ById("hazards-section-Sandworms")).ToContainTextAsync("1 Carryall was placed this round");
        await Expect(ById("hazards-section-CoriolisStorms")).ToContainTextAsync("Roll 2 Combat dice");
        await Expect(ById("confirm-phase")).ToBeInViewportAsync();

        await ById("hazards-details-Wormsigns").Locator("summary").ClickAsync();
        await Expect(ById("hazards-details-Wormsigns")).ToContainTextAsync("Burrowing Sandworm");
        await SnapshotAsync("desert-hazards");

        await Tap("hz-link-Sandworm");
        await Expect(ById("hz-sheet")).ToHaveAttributeAsync("data-focus", "Sandworm");
        await Expect(ById("hz-attack-Sandworm")).ToHaveAttributeAsync("data-count", "4");
        await Expect(ById("hz-attack-Sandworm")).ToHaveClassAsync(FocusClass());
        await Expect(ById("hz-terrain-DeepDesert")).ToContainTextAsync("2");
        await Expect(ById("hz-face-Shield")).ToContainTextAsync("No effect");
        await Expect(ById("hz-example-total")).ToHaveTextAsync("3");
        await SnapshotAsync("desert-hazard-hits");
        await Tap("hz-close");
        await Expect(ById("hz-sheet")).ToHaveCountAsync(0);

        await Tap("hz-link-CoriolisStorm");
        await Expect(ById("hz-sheet")).ToHaveAttributeAsync("data-focus", "CoriolisStorm");
        await Expect(ById("hz-attack-CoriolisStorm")).ToHaveAttributeAsync("data-count", "2");
        await Expect(ById("hz-attack-CoriolisStorm")).ToHaveClassAsync(FocusClass());
        await Tap("hz-close");

        await Tap("confirm-phase");
        await ExpectPhaseAsync("SpiceHarvesting");
    }

    [GeneratedRegex(@"\bfocus\b")]
    private static partial Regex FocusClass();
    [Test]
    public async Task SpicePanel_MarkerCorrected_SpendingFollowsAndEndOfRoundIsItsOwnScreen()
    {
        await StartGameAsync(seed: 26);
        await AdvanceToActionsAsync();
        for (var turn = 1; turn <= 8; turn++)
        {
            await Tap("roll-die");
            await Tap("complete-turn");
        }

        await Tap("confirm-phase");
        await ExpectPhaseAsync("SpiceHarvesting");
        for (var i = 0; i < 5; i++)
        {
            await Tap("desert-plus");
        }

        // 5 spice with every marker on the top step: CHOAM and the Guild are kept, the Landsraad drops.
        await Expect(ById("spice-total")).ToHaveAttributeAsync("data-count", "5");
        await Expect(ById("spend-Landsraad")).ToHaveAttributeAsync("data-change", "Dropped");
        await Expect(ById("spend-reserve")).ToHaveAttributeAsync("data-value", "1");

        // A card lowered the Spacing Guild marker during the round: correct it, and the spending follows.
        // The Landsraad still drops, so nothing is raised and the last spice stays in the Reserve.
        await Tap("marker-SpacingGuild-4");
        await Expect(ById("marker-SpacingGuild")).ToHaveAttributeAsync("data-value", "4");
        await Expect(ById("marker-SpacingGuild-4")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(ById("marker-changed-SpacingGuild")).ToBeVisibleAsync();
        await Expect(ById("spend-SpacingGuild")).ToHaveAttributeAsync("data-change", "Kept");
        await Expect(ById("spend-SpacingGuild")).ToHaveAttributeAsync("data-value", "4");
        await Expect(ById("spend-reserve")).ToHaveAttributeAsync("data-value", "1");

        await ById("spice-rules").Locator("summary").ClickAsync();
        await Expect(ById("spice-rules")).ToContainTextAsync("lowest first");
        await Expect(ById("spice-rules")).Not.ToContainTextAsync("Stockpiling");
        await Expect(ById("harvest-spice")).ToBeInViewportAsync();
        await SnapshotAsync("spice-harvesting");

        await Tap("harvest-spice");
        await ExpectPhaseAsync("EndOfRound");
        await Expect(ById("spice-panel")).ToHaveCountAsync(0);
        await Expect(ById("spice-summary")).ToHaveTextAsync("Spice: Landsraad dropped · Landsraad Ban active · Reserve 1");
        await Expect(ById("important-step")).ToContainTextAsync("Advance the Harkonnen Supremacy marker 1 step on the board: from 0 to 1");
        await Expect(ById("end-guidance")).ToContainTextAsync("Thufir Hawat enters play");
        await Expect(ById("confirm-phase")).ToBeInViewportAsync();
        await SnapshotAsync("end-of-round");

        await Tap("confirm-phase");
        await ExpectPhaseAsync("RoundStart");
        await Expect(ById("supremacy")).ToHaveAttributeAsync("data-value", "1");
    }
}
