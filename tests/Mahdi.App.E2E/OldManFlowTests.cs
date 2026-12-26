namespace Mahdi.App.E2E;

/// <summary>The Old Man of the Desert: chosen for a new game, explained in the events, and removed in Desert Hazards.</summary>
public sealed class OldManFlowTests(string device) : DeviceTest(device)
{
    private const string OldMan = "module-OldManOfTheDesert";

    private async Task StartWithOldManAsync(bool stationCards = false)
    {
        await OpenAsync("collection");
        await Tap("edition-exclusive");
        if (stationCards)
        {
            await Tap("module-EcologicalTestingStations");
        }

        await OpenAsync("new?seed=41");
        await Expect(ById(OldMan)).ToHaveAttributeAsync("aria-checked", "false");
        await Tap(OldMan);
        if (stationCards)
        {
            await Tap("module-EcologicalTestingStations");
            await Tap("mode-physical");
        }

        await Tap("start-game");
        await ExpectPhaseAsync("Setup");
    }

    [Test]
    public async Task OldMan_GameWithHim_ExplainsHimUntilDesertHazards()
    {
        await StartWithOldManAsync();
        await Expect(ById("setup-guidance")).ToContainTextAsync("Do not take your starting Bene Gesserit token");
        await AdvanceToActionsAsync();

        await Tap("open-events");
        await Tap("ev-old-man");
        await Expect(ById("old-man-Summon")).ToContainTextAsync("remove ALL Sandworms");
        await SnapshotAsync("old-man-help");
        await Tap("old-man-hits");
        await Expect(ById("hz-sheet")).ToHaveAttributeAsync("data-focus", "WildMaker");
        await Tap("hz-close");
        await Expect(ById("old-man-panel")).ToBeVisibleAsync();
        await Tap("sheet-close");

        for (var turn = 0; turn < 8; turn++)
        {
            await Tap("roll-die");
            await Tap("complete-turn");
        }

        await ExpectPhaseAsync("DesertHazards");
        await ReloadAsync();
        await Expect(ById("hazards-section-OldMan")).ToContainTextAsync("remove him first");
        await SnapshotAsync("old-man-hazards");
    }

    [Test]
    public async Task StationPanel_OldManInPlay_NotesThatSandwormNestCanHaveNoEffect()
    {
        await StartWithOldManAsync(stationCards: true);
        await AdvanceToActionsAsync();
        await Tap("open-events");
        await Tap("ev-station");
        await Tap("station-help-toggle");

        await Tap("station-help-harkonnen-ambush");
        await Expect(ById("station-old-man")).ToHaveCountAsync(0);
        await Tap("station-help-sandworm-nest");
        await Expect(ById("station-old-man")).ToContainTextAsync("this card has no effect");
        await SnapshotAsync("old-man-sandworm-nest");
    }

    [Test]
    public async Task EventSheet_GameWithoutTheOldMan_HasNoTile()
    {
        await StartGameAsync(seed: 41);
        await AdvanceToActionsAsync();

        await Tap("open-events");
        await Expect(ById("ev-reveal")).ToBeVisibleAsync();
        await Expect(ById("ev-old-man")).ToHaveCountAsync(0);
    }
}
