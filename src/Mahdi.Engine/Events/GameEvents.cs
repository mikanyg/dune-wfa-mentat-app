using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Mahdi.Engine.Model;

namespace Mahdi.Engine.Events;

/// <summary>
/// Facts appended to the game history. Random outcomes are recorded in the events,
/// so replaying the history always rebuilds the same state.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(SetupCompleted), "setupCompleted")]
[JsonDerivedType(typeof(DiceModeChanged), "diceModeChanged")]
[JsonDerivedType(typeof(RoundStarted), "roundStarted")]
[JsonDerivedType(typeof(RoundStartConfirmed), "roundStartConfirmed")]
[JsonDerivedType(typeof(VehiclesPlaced), "vehiclesPlaced")]
[JsonDerivedType(typeof(HarkonnenDieResolved), "dieResolved")]
[JsonDerivedType(typeof(HarkonnenTurnCompleted), "turnCompleted")]
[JsonDerivedType(typeof(TruthtranceChosen), "truthtrance")]
[JsonDerivedType(typeof(DesertHazardsConfirmed), "desertHazardsConfirmed")]
[JsonDerivedType(typeof(SpiceHarvested), "spiceHarvested")]
[JsonDerivedType(typeof(ImperiumMarkerSet), "imperiumMarkerSet")]
[JsonDerivedType(typeof(RoundEnded), "roundEnded")]
[JsonDerivedType(typeof(SietchDestroyed), "sietchDestroyed")]
[JsonDerivedType(typeof(TargetSietchDrawn), "targetDrawn")]
[JsonDerivedType(typeof(HarvestCardEntered), "harvestCardEntered")]
[JsonDerivedType(typeof(TargetCardEntered), "targetCardEntered")]
[JsonDerivedType(typeof(TacticalCardDiscarded), "tacticalCardDiscarded")]
[JsonDerivedType(typeof(TargetSietchDiscarded), "targetSietchDiscarded")]
[JsonDerivedType(typeof(ReinforcementAdded), "reinforcementAdded")]
[JsonDerivedType(typeof(ReinforcementsDrawn), "reinforcementsDrawn")]
[JsonDerivedType(typeof(ReinforcementsDiscarded), "reinforcementsDiscarded")]
[JsonDerivedType(typeof(BeneGesseritGained), "beneGesseritGained")]
[JsonDerivedType(typeof(LeaderKilled), "leaderKilled")]
[JsonDerivedType(typeof(LeaderRemovedFromGame), "leaderRemoved")]
[JsonDerivedType(typeof(DeployLeaderChosen), "deployLeaderChosen")]
[JsonDerivedType(typeof(LeaderPlacedOnBoard), "leaderPlacedOnBoard")]
[JsonDerivedType(typeof(RageOvercameShaddamPlayed), "rageOvercameShaddam")]
[JsonDerivedType(typeof(LeaderEnteredPlay), "leaderEnteredPlay")]
[JsonDerivedType(typeof(NextDeckSet), "nextDeckSet")]
[JsonDerivedType(typeof(HawatsSchemingPlayed), "hawatsScheming")]
[JsonDerivedType(typeof(StationCardDrawn), "stationCardDrawn")]
[JsonDerivedType(typeof(AtreidesVictoryDeclared), "atreidesVictory")]
[JsonDerivedType(typeof(BattleStarted), "battleStarted")]
[JsonDerivedType(typeof(BattleRoundFought), "battleRoundFought")]
[JsonDerivedType(typeof(BattleEnded), "battleEnded")]
public abstract record GameEvent;

public sealed record SetupCompleted : GameEvent;

public sealed record DiceModeChanged(DiceMode Mode) : GameEvent;

/// <param name="HarvestCardId">Null in player-driven mode: the player enters the cards they draw.</param>
/// <param name="Rejected">Cards drawn for the Target Sietch and discarded (same Sector or destroyed Sietch).</param>
public sealed record RoundStarted(int Round, string? HarvestCardId, string? TargetCardId, ImmutableArray<string> Rejected) : GameEvent;

public sealed record RoundStartConfirmed : GameEvent;

public sealed record VehiclesPlaced : GameEvent;

/// <param name="Rerolled">Results rolled first and blocked because 3 spent dice already show them.</param>
/// <param name="SpecialLeader">Named Leader whose special action replaces the regular Action.</param>
/// <param name="DeployLeader">Named Leader to deploy on a Deployment result (null deploys a Bashar).</param>
/// <param name="StartDeck">Deck to draw the first Planning card from on a Mentat result.</param>
public sealed record HarkonnenDieResolved(
    DieFace Face,
    ImmutableArray<DieFace> Rerolled,
    bool Forced,
    LeaderId? SpecialLeader,
    LeaderId? DeployLeader,
    PlanningDeck StartDeck) : GameEvent;

/// <param name="SpecialUsed">The Named Leader special action was taken (its card is spent).</param>
public sealed record HarkonnenTurnCompleted(bool SpecialUsed) : GameEvent;

public sealed record TruthtranceChosen(DieFace Face) : GameEvent;

public sealed record DesertHazardsConfirmed : GameEvent;

public sealed record SpiceHarvested(int DesertHarvesters, int DeepDesertHarvesters, SpiceResult Result) : GameEvent;

/// <summary>The player moved an Imperium marker to match the board. Bans change only when spice is spent.</summary>
public sealed record ImperiumMarkerSet(ImperiumPower Power, int Step) : GameEvent;

public sealed record RoundEnded : GameEvent;

public sealed record SietchDestroyed(string CardId, int Rank) : GameEvent;

/// <summary>A new Target Sietch was drawn mid-round (the previous one was destroyed).</summary>
/// <param name="Reshuffled">No eligible card was left, so the discarded cards were shuffled back first.</param>
public sealed record TargetSietchDrawn(string? TargetCardId, ImmutableArray<string> Rejected, bool Reshuffled) : GameEvent;

/// <summary>Player-driven: the Harvesting Sector card the player drew (any Target and discards are cleared).</summary>
public sealed record HarvestCardEntered(string CardId) : GameEvent;

/// <summary>Player-driven: the player drew an eligible Target Sietch card.</summary>
public sealed record TargetCardEntered(string CardId) : GameEvent;

/// <summary>Player-driven: a card drawn for the Target showed the Harvesting Sector or a destroyed Sietch, so it was discarded.</summary>
public sealed record TacticalCardDiscarded(string CardId) : GameEvent;

/// <summary>Player-driven: the Target Sietch was destroyed; its card is discarded and the player draws a new one.</summary>
public sealed record TargetSietchDiscarded : GameEvent;

/// <summary>
/// Legacy (saves from before deck alternation followed the discard pile): one card added to the
/// Reinforcements deck, flipping the next deck. Kept so old saved games replay unchanged.
/// </summary>
public sealed record ReinforcementAdded(string Reason) : GameEvent;

/// <summary>
/// Planning cards drawn facedown into the Reinforcements deck, alternating decks within the draw and
/// starting from the next deck. Drawing does not change the discard pile, so the next deck stays the same.
/// </summary>
public sealed record ReinforcementsDrawn(int Count, string Reason) : GameEvent;

/// <param name="LastDiscardedFrom">Deck of the last card discarded; it is now on top of the discard pile.</param>
public sealed record ReinforcementsDiscarded(int Count, PlanningDeck? LastDiscardedFrom = null) : GameEvent;

public sealed record BeneGesseritGained : GameEvent;

public sealed record LeaderKilled(LeaderId Leader) : GameEvent;

public sealed record LeaderRemovedFromGame(LeaderId Leader) : GameEvent;

/// <summary>The player picked the Named Leader to deploy for the Deployment being resolved.</summary>
public sealed record DeployLeaderChosen(LeaderId Leader) : GameEvent;

public sealed record LeaderPlacedOnBoard(LeaderId Leader) : GameEvent;

public sealed record RageOvercameShaddamPlayed : GameEvent;

/// <summary>A Leader entered play outside its usual trigger (a Planning card); a Leader it replaces leaves the game.</summary>
public sealed record LeaderEnteredPlay(LeaderId Leader) : GameEvent;

public sealed record NextDeckSet(PlanningDeck Deck) : GameEvent;

public sealed record HawatsSchemingPlayed : GameEvent;

/// <param name="LastWasUsed">It replaces the previous card, which had already been used at the table.</param>
public sealed record StationCardDrawn(string CardId, bool LastWasUsed = false) : GameEvent;

public sealed record AtreidesVictoryDeclared : GameEvent;

public sealed record BattleStarted(
    Attacker Attacker,
    BattleTarget Target,
    string? SietchCardId,
    SettlementKind? Settlement,
    bool SurpriseAttack) : GameEvent;

/// <summary>A Combat round was fought and the battle continues with the next round.</summary>
/// <param name="CardsDiscarded">Reinforcements cards discarded in this round.</param>
public sealed record BattleRoundFought(int CardsDiscarded) : GameEvent;

/// <param name="CardsDiscarded">Reinforcements cards discarded in the final round.</param>
public sealed record BattleEnded(BattleOutcome Outcome, int CardsDiscarded) : GameEvent;
