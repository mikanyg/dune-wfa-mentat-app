using System.Collections.Immutable;
using Mahdi.Engine.Model;
using Mahdi.Engine.Modules;

namespace Mahdi.Engine.Rules;

/// <summary>
/// The Ecological Testing Station cards (optional module). The app only draws them in app-driven mode; in
/// player-driven mode the player draws from the printed deck and the app does not know which cards are gone.
/// </summary>
public static class StationDeck
{
    public static bool InPlay(GameState state) => state.Modules.Contains(ModuleId.EcologicalTestingStations);

    /// <summary>Cards the app has not drawn yet.</summary>
    public static ImmutableArray<StationCard> Remaining(GameContent content, GameState state) =>
        [.. content.StationCards.Where(c => state.StationCards.All(d => d.CardId != c.Id))];

    /// <summary>Part of the game was player-driven, so a card the app draws may already have been used at the table.</summary>
    public static bool MayHaveUsedCards(GameState state) => state.LastPlayerDrivenRound is not null;

    /// <summary>The card whose token waits for the End of the Round, if the app drew it this round.</summary>
    public static StationCard? WaitingCard(GameContent content, GameState state) =>
        content.StationCards.FirstOrDefault(c => c.KeepsToken
            && state.StationCards.Any(d => d.CardId == c.Id && d.Round == state.Round && !d.UsedBefore));

    /// <summary>The player may have drawn the card that leaves its token on the board from the printed deck this round.</summary>
    public static bool PlayerMayHaveWaitingCard(GameContent content, GameState state) =>
        (state.DiceMode == DiceMode.Physical || state.LastPlayerDrivenRound == state.Round)
        && Remaining(content, state).Any(c => c.KeepsToken);
}
