namespace Mahdi.Engine.Modules;

/// <summary>Saved by name in the player's collection, so do not rename the members.</summary>
public enum GameEdition
{
    Base,
    Exclusive,
}

/// <summary>Everything that can be added to the base game. Saved by name, so do not rename the members.</summary>
public enum ModuleId
{
    Smugglers,
    SpacingGuild,
    DesertWar,
    EcologicalTestingStations,
    OldManOfTheDesert,
    PossibleFutures,
}

/// <summary>How a player gets a module.</summary>
public enum ModuleSource
{
    /// <summary>Bought separately.</summary>
    Expansion,

    /// <summary>A free download to print, for either edition.</summary>
    PrintAndPlay,

    /// <summary>Comes with the Exclusive Edition.</summary>
    ExclusiveEdition,
}

public enum ModuleStatus
{
    /// <summary>The app knows its rules: it can be added to a new game.</summary>
    Supported,

    /// <summary>Shown when starting a new game, but not selectable: the app does not know its rules yet.</summary>
    ComingSoon,

    /// <summary>The module's own rulebook rules out the Mahdi Solo Mode, so it is never offered for a game.</summary>
    NotCompatible,
}

public sealed record GameModule(ModuleId Id, string Name, ModuleSource Source, ModuleStatus Status);
