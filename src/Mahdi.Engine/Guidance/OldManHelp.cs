using System.Collections.Immutable;
using Mahdi.Engine.Model;
using Mahdi.Engine.Rules;

namespace Mahdi.Engine.Guidance;

/// <summary>The Old Man of the Desert rules (Exclusive Edition rulebook p. 34), paraphrased for the in-app help.</summary>
public static class OldManHelp
{
    public static ImmutableArray<HazardSection> Sections { get; } =
    [
        new(
            "Summon",
            "Summon him",
            [
                "Desert Power Action, with at least 1 Sandworm on the board: remove ALL Sandworms and Wormsign tokens from the board.",
                "Place the Sandworms in front of you, and the Old Man in an Outer Sector of your choice.",
            ],
            []),
        new(
            "Use",
            "Use him",
            [
                "Desert Power Action, and discard 1 Sandworm from those in front of you. Choose one:",
                "Move him to an adjacent Outer Sector.",
                "Or attack an unprotected Harvester in his Sector.",
                $"Or attack a Harkonnen Legion in his Sector with {HazardRules.Dice(HazardAttack.WildMaker)} Combat dice, as the Wild Maker. If a Named Leader is eliminated, tap it in the Leaders panel.",
            ],
            [],
            HazardAttack.WildMaker),
        new(
            "Meanwhile",
            "While he is on the board",
            [
                "No Sandworms or Wormsign tokens can be placed.",
                "For your Sandriding, every Area in his Sector counts as having a Wormsign. The Harkonnens ignore this when they move.",
                "He is in no particular Area, and he stays on the board after attacking.",
                "He leaves at the start of Desert Hazards. You may summon him again from the next round.",
            ],
            []),
    ];

    public const string RuleReference = "Exclusive Edition rulebook p. 34";
}
