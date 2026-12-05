// WalkStyles.cs
//
// WHAT: the six built-in walk styles of step 6c and their settings:
// smooth, rule, river (version 3), rough steps, clean steps, fjords.
// These replace the older styles in the style list; the older styles stay
// in StyleRegistry so old maps keep their recipes.
//
// NAMES: "Rough steps" and "Clean steps" were shown as "Noisy fractured"
// and "Smooth fractured" until step 10b. The project owner chose the plain
// names so the list can be understood without knowing how the lines are
// made. The names stored in files, "noisy-fractured" and
// "smooth-fractured", never change.
//
// WHY THESE NUMBERS: the project owner set every number with the sliders of
// the gallery (visuals/border-styles-redesign.html in the project files,
// 5 December 2026) and approved them ("the default is perfect for
// everything"; fjords after two more rounds). Sizes are in km (map units).
//
// A released style never changes: to change a number, add a new version
// (same name, Version + 1) and keep this one.

using System.Collections.Generic;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>The built-in walk styles (see the file header).</summary>
public static class WalkStyles
{
    /// <summary>Smooth: smooth big layer, smooth small layer, only wide angles.</summary>
    public static readonly WalkSettings Smooth = new WalkSettings
    {
        Big = new LayerSettings { Shape = LayerShape.Smooth, PieceLength = 30, MaxDistance = 39, CornerVariety = 0, WidestTurn = 45 },
        Small = new LayerSettings { Shape = LayerShape.Smooth, PieceLength = 34, MaxDistance = 10, CornerVariety = 15, WidestTurn = 40 },
    };

    /// <summary>Rule: a few straight pieces, one turn every 580 km; no small layer.</summary>
    public static readonly WalkSettings Rule = new WalkSettings
    {
        Big = new LayerSettings { Shape = LayerShape.FewTurns, PieceLength = 580, MaxDistance = 47 },
        Small = new LayerSettings { Shape = LayerShape.None },
    };

    /// <summary>River: square big layer with a twist that varies, rounded into curves; smooth small layer.</summary>
    public static readonly WalkSettings River = new WalkSettings
    {
        Big = new LayerSettings { Shape = LayerShape.Square, PieceLength = 31, MaxDistance = 60, CornerVariety = 20 },
        Small = new LayerSettings { Shape = LayerShape.Smooth, PieceLength = 10, MaxDistance = 2, CornerVariety = 15, WidestTurn = 40 },
        RoundCorners = true,
        Twist = new TwistSettings { Twist = 0.3, ChangeAlongRiver = 1, ChangeBetweenRivers = 0.3 },
    };

    /// <summary>Rough steps (file name "noisy-fractured"; mountains, rough borders): square big layer, square small layer.</summary>
    public static readonly WalkSettings NoisyFractured = new WalkSettings
    {
        Big = new LayerSettings { Shape = LayerShape.Square, PieceLength = 56, MaxDistance = 20, CornerVariety = 11, AcuteShare = 0.18 },
        Small = new LayerSettings { Shape = LayerShape.Square, PieceLength = 14, MaxDistance = 5.5, CornerVariety = 45, AcuteShare = 0 },
    };

    /// <summary>Clean steps (file name "smooth-fractured"; fragmented political borders): square big layer, straight small pieces.</summary>
    public static readonly WalkSettings SmoothFractured = new WalkSettings
    {
        Big = new LayerSettings { Shape = LayerShape.Square, PieceLength = 61, MaxDistance = 27, CornerVariety = 13, AcuteShare = 0.17 },
        Small = new LayerSettings { Shape = LayerShape.Square, PieceLength = 14, MaxDistance = 0, CornerVariety = 6, AcuteShare = 0 },
    };

    /// <summary>Fjords: rough steps plus bent fjords cutting into the land (on the right of the line as drawn).</summary>
    public static readonly WalkSettings Fjords = new WalkSettings
    {
        Big = NoisyFractured.Big,
        Small = NoisyFractured.Small,
        Fjords = new FjordSettings { Chance = 0.6, StartsFrom = 0.4, Length = 3, MouthWidth = 22, Bend = 35 },
    };

    /// <summary>The names of the older styles, which are no longer offered for new lines (kept for old maps).</summary>
    public static readonly IReadOnlyList<string> RetiredNames = new List<string>
    {
        "fjord-coast", "smooth-coast", "mountain", "fragmented-political", "rocky-coast",
    };

    /// <summary>The six built-in walk styles, in the order shown to people.</summary>
    /// <returns>A new list.</returns>
    public static List<TerrainStyle> All()
    {
        return new List<TerrainStyle>
        {
            new WalkStyle("smooth", 1, "Smooth", Smooth),
            new WalkStyle("rule", 1, "Rule (few straight turns)", Rule),
            new WalkStyle("river", 3, "River", River),
            new WalkStyle("noisy-fractured", 1, "Rough steps (mountains, rough borders)", NoisyFractured),
            new WalkStyle("smooth-fractured", 1, "Clean steps (political borders)", SmoothFractured),
            new WalkStyle("fjords", 1, "Fjords", Fjords),
        };
    }
}
