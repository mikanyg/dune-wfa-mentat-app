using Mahdi.Engine.Model;
using Mahdi.Engine.Modules;

namespace Mahdi.Engine.Rules;

/// <summary>
/// The Old Man of the Desert (optional module, Exclusive Edition). He is an Atreides piece on the board, so the app
/// does not track him: the module only changes reminders and adds help.
/// </summary>
public static class OldManRules
{
    public static bool InPlay(GameState state) => state.Modules.Contains(ModuleId.OldManOfTheDesert);

    /// <summary>What to add to a station card in a game with both modules: no Sandworm can be placed while he is on the board.</summary>
    public static string? StationCardNote(GameState state, StationCard card) => card.PlacesSandworm && InPlay(state)
        ? "If the Old Man of the Desert is on the board, this card has no effect."
        : null;
}
