using System.Collections.Immutable;

namespace Mahdi.Engine.Modules;

/// <summary>
/// All expansions and optional modules, with their Mahdi Solo support. To support one, add its rules to the engine,
/// add a "supported" <see cref="ModuleStatus"/> that the New game page can select, and store the choice with the game.
/// </summary>
public static class ModuleCatalog
{
    public static ImmutableArray<GameModule> All { get; } =
    [
        new(ModuleId.Smugglers, "Smugglers", ModuleSource.Expansion, ModuleStatus.ComingSoon),
        new(ModuleId.SpacingGuild, "The Spacing Guild", ModuleSource.Expansion, ModuleStatus.NotCompatible),
        new(ModuleId.DesertWar, "Desert War", ModuleSource.Expansion, ModuleStatus.NotCompatible),
        new(ModuleId.EcologicalTestingStations, "Ecological Testing Station cards", ModuleSource.PrintAndPlay, ModuleStatus.ComingSoon),
        new(ModuleId.OldManOfTheDesert, "Old Man of the Desert", ModuleSource.ExclusiveEdition, ModuleStatus.ComingSoon),
        new(ModuleId.PossibleFutures, "Possible Futures", ModuleSource.ExclusiveEdition, ModuleStatus.ComingSoon),
    ];

    public static IEnumerable<GameModule> From(ModuleSource source) => All.Where(m => m.Source == source);

    /// <summary>What a new game shows for this collection: owned, and not ruled out for solo play.</summary>
    public static IEnumerable<GameModule> OfferedTo(GameCollection collection) =>
        All.Where(m => m.Status != ModuleStatus.NotCompatible && collection.Has(m));

    /// <summary>Tells the player which owned expansions cannot be used in solo, or null when there are none.</summary>
    public static string? NotCompatibleNotice(GameCollection collection)
    {
        var names = All.Where(m => m.Status == ModuleStatus.NotCompatible && collection.Has(m)).Select(m => m.Name).ToList();
        return names.Count switch
        {
            0 => null,
            1 => $"Leave {names[0]} in the box: its rulebook says it is not compatible with Mahdi Solo Mode.",
            _ => $"Leave {string.Join(" and ", names)} in the box: their rulebooks say they are not compatible with Mahdi Solo Mode.",
        };
    }
}
