namespace Mahdi.App.E2E;

/// <summary>My collection: what the player owns, and what a new game offers because of it.</summary>
public sealed class CollectionTests(string device) : DeviceTest(device)
{
    private Task ExpectCheckedAsync(string testId, bool value) =>
        Expect(ById(testId)).ToHaveAttributeAsync("aria-checked", value ? "true" : "false");

    [Test]
    public async Task Collection_ChoicesMade_AreRememberedAcrossVisits()
    {
        await OpenAsync("");
        await Expect(ById("collection-link")).ToHaveTextAsync("My collection");
        await Tap("collection-link");
        await ExpectCheckedAsync("edition-base", true);
        await Expect(ById("collection-done")).ToBeInViewportAsync();

        await Tap("edition-exclusive");
        await Tap("module-Smugglers");
        await Tap("module-SpacingGuild");
        await ExpectCheckedAsync("module-SpacingGuild", true);
        await Expect(ById("module-SpacingGuild")).ToContainTextAsync("Not compatible with Mahdi Solo");
        await SnapshotAsync("collection");

        await ReloadAsync();
        await ExpectCheckedAsync("edition-exclusive", true);
        await ExpectCheckedAsync("module-Smugglers", true);
        await ExpectCheckedAsync("module-DesertWar", false);
        await Tap("collection-done");
        await Expect(ById("collection-link")).ToHaveTextAsync("My collection: Exclusive Edition + 2");
        await SnapshotAsync("home-collection");
    }

    [Test]
    public async Task NewGame_CollectionChanged_OffersWhatThePlayerOwns()
    {
        await OpenAsync("new");
        await Expect(ById("change-collection")).ToHaveTextAsync("Set up my collection");
        await Expect(ById("module-Smugglers")).ToHaveCountAsync(0);

        await Tap("change-collection");
        await Tap("edition-exclusive");
        await Tap("module-Smugglers");
        await Tap("module-DesertWar");
        await Tap("module-EcologicalTestingStations");
        await Tap("collection-done");

        // Offered, but not selectable until the app knows the rules.
        await Expect(ById("start-game")).ToBeInViewportAsync();
        foreach (var module in new[] { "Smugglers", "PossibleFutures" })
        {
            await Expect(ById($"module-{module}")).ToContainTextAsync("Coming soon");
            await Expect(ById($"module-{module}")).ToBeDisabledAsync();
        }

        foreach (var module in new[] { "EcologicalTestingStations", "OldManOfTheDesert" })
        {
            await Expect(ById($"module-{module}")).ToContainTextAsync("Works with Mahdi Solo");
            await Expect(ById($"module-{module}")).ToBeEnabledAsync();
        }

        await Expect(ById("module-DesertWar")).ToHaveCountAsync(0);
        await Expect(ById("not-compatible")).ToContainTextAsync("Leave Desert War in the box");
        if (!IsPhone)
        {
            await Expect(ById("not-compatible")).ToBeInViewportAsync();
        }

        await SnapshotAsync("new-game-modules");

        // Sold: the base game keeps the extras, and drops the Exclusive Edition's modules.
        await Tap("change-collection");
        await Tap("edition-base");
        await Tap("module-DesertWar");
        await Tap("collection-done");
        await Expect(ById("module-Smugglers")).ToHaveCountAsync(1);
        await Expect(ById("module-PossibleFutures")).ToHaveCountAsync(0);
        await Expect(ById("not-compatible")).ToHaveCountAsync(0);

        await Tap("start-game");
        await ExpectPhaseAsync("Setup");
    }

    [Test]
    public async Task Collection_NothingChanged_DoneCountsAsTheBaseGame()
    {
        await OpenAsync("collection?newGame=true");
        await Tap("collection-done");

        await Expect(ById("change-collection")).ToHaveTextAsync("Change my collection");
        await Expect(ById("module-picker").GetByRole(Microsoft.Playwright.AriaRole.Checkbox)).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Collection_StorageBlocked_WarnsThatItIsNotSaved()
    {
        await OpenAsync("collection");
        await BlockStorageAsync(true);
        await Tap("module-Smugglers");
        await Expect(ById("collection-warning")).ToContainTextAsync("Your collection is not being saved");

        await BlockStorageAsync(false);
        await Tap("module-DesertWar");
        await Expect(ById("collection-warning")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task HomePage_UnreadableCollection_IsIgnoredAndLogged()
    {
        await OpenAsync("");
        await Page.EvaluateAsync("() => localStorage.setItem(\"mahdi.collection.v1\", \"{ not json\")");

        await Page.RunAndWaitForConsoleMessageAsync(
            () => ReloadAsync(),
            new() { Predicate = m => m.Text.Contains("Ignored the saved collection", StringComparison.Ordinal) });

        await Expect(ById("collection-link")).ToHaveTextAsync("My collection");
    }
}
