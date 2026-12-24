using Microsoft.Playwright;

namespace Mahdi.App.E2E;

/// <summary>The Ecological Testing Station cards: chosen for a new game, then drawn (app-driven) or explained (player-driven).</summary>
public sealed class StationCardFlowTests(string device) : DeviceTest(device)
{
    private const string Module = "module-EcologicalTestingStations";

    private async Task StartWithStationCardsAsync(bool physicalDice = false)
    {
        await OpenAsync("collection");
        await Tap(Module);
        await OpenAsync("new?seed=41");
        await Expect(ById(Module)).ToHaveAttributeAsync("aria-checked", "false");
        await Tap(Module);
        await Expect(ById(Module)).ToHaveAttributeAsync("aria-checked", "true");
        if (physicalDice)
        {
            await Tap("mode-physical");
        }

        await Tap("start-game");
        await ExpectPhaseAsync("Setup");
    }

    private async Task OpenStationAsync()
    {
        await Tap("open-events");
        await Tap("ev-station");
        await Expect(ById("station-panel")).ToBeVisibleAsync();
    }

    [Test]
    public async Task StationPanel_AppDriven_FlipsTheDrawnCardAndListsItAfterwards()
    {
        await StartWithStationCardsAsync();
        await Expect(ById("setup-guidance")).ToContainTextAsync("the app draws them for you");
        await AdvanceToActionsAsync();

        await OpenStationAsync();
        await Expect(ById("station-draw")).ToContainTextAsync("6 cards left");
        await Expect(ById("station-drawn")).ToHaveCountAsync(0);
        await SnapshotAsync("station-choice");

        await Tap("station-draw");
        var card = await ById("station-card").GetAttributeAsync("data-card");
        await ExpectFacedownAtTheStartAsync();
        await Expect(ById("station-done")).ToBeVisibleAsync(); // hidden until the card has turned over
        await Expect(ById("station-done")).ToBeInViewportAsync();
        await Expect(ById("station-used")).ToHaveCountAsync(0);
        await SnapshotAsync("station-card");
        await Tap("station-done");
        await Expect(ById("event-sheet")).ToHaveCountAsync(0);

        await ReloadAsync();
        await OpenStationAsync();
        await Expect(ById("station-draw")).ToContainTextAsync("5 cards left");
        await Expect(ById("station-drawn")).ToHaveAttributeAsync("data-count", "1");
        await Expect(ById("station-card")).ToBeHiddenAsync();
        await ById($"drawn-{card}").Locator("summary").ClickAsync();
        await Expect(ById("station-card")).ToBeVisibleAsync();
        await SnapshotAsync("station-drawn");
    }

    /// <summary>Rewinds the flip to its start, where the card must not be given away, and lets it play again.</summary>
    private async Task ExpectFacedownAtTheStartAsync()
    {
        await Page.EvaluateAsync("() => document.getAnimations().forEach(a => { a.pause(); a.currentTime = 0; })");
        await Expect(ById("station-front")).ToBeHiddenAsync();
        await Expect(ById("station-done")).ToBeHiddenAsync();
        await Page.EvaluateAsync("() => document.getAnimations().forEach(a => a.play())");
    }

    [Test]
    public async Task StationPanel_RevealTheToken_DrawsNoCard()
    {
        await StartWithStationCardsAsync();
        await AdvanceToActionsAsync();

        await OpenStationAsync();
        await Tap("station-reveal");
        await Expect(ById("station-revealed")).ToContainTextAsync("advance the Prescience marker");
        await Tap("station-done");

        await OpenStationAsync();
        await Expect(ById("station-draw")).ToContainTextAsync("6 cards left");
    }

    [Test]
    public async Task StationPanel_AllCardsDrawnWithReducedMotion_LeavesOnlyTheToken()
    {
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await StartWithStationCardsAsync();
        await AdvanceToActionsAsync();

        for (var i = 0; i < 6; i++)
        {
            await OpenStationAsync();
            await Tap("station-draw");
            await Tap("station-done");
        }

        await OpenStationAsync();
        await Expect(ById("station-draw")).ToBeDisabledAsync();
        await Expect(ById("station-drawn")).ToHaveAttributeAsync("data-count", "6");
        await Expect(ById("station-reveal")).ToBeEnabledAsync();
    }

    [Test]
    public async Task StationPanel_PlayerDriven_ShowsHelpForOneCardAtATime()
    {
        await StartWithStationCardsAsync(physicalDice: true);
        await Expect(ById("setup-guidance")).ToContainTextAsync("Shuffle the 6 Ecological Testing Station cards");
        await AdvanceToActionsAsync();

        await OpenStationAsync();
        await Expect(ById("station-draw")).ToHaveCountAsync(0);
        await Expect(ById("station-help-sandworm-nest")).ToBeHiddenAsync();

        await Tap("station-help-toggle");
        await Expect(ById("station-card")).ToHaveCountAsync(0);
        await Tap("station-help-harkonnen-ambush");
        await Expect(ById("station-card")).ToContainTextAsync("Roll 3 Combat dice");
        await Tap("station-help-sandworm-nest");
        await Expect(ById("station-card")).ToHaveCountAsync(1);
        await Expect(ById("station-card")).ToContainTextAsync("Place 1 Sandworm");
        await SnapshotAsync("station-help");
    }

    [Test]
    public async Task EventSheet_GameWithoutStationCards_HasNoStationTile()
    {
        await StartGameAsync(seed: 41);
        await Expect(ById("setup-guidance")).Not.ToContainTextAsync("Ecological Testing Station cards");
        await AdvanceToActionsAsync();

        await Tap("open-events");
        await Expect(ById("ev-reveal")).ToBeVisibleAsync();
        await Expect(ById("ev-station")).ToHaveCountAsync(0);
    }
}
