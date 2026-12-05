// WalkSettings.cs
//
// WHAT: every setting of a "walk" terrain style (step 6c): the look of the
// big layer and of the small layer, and the optional river twist and fjords.
// The six built-in styles (WalkStyles.cs) and every custom style a user
// makes are just different values of these settings.
//
// WHY: The project owner's redesign of 5 December 2026 (docs/steps/step-06c.md). A
// border has two layers: the BIG layer follows the user's rough line, the
// SMALL layer follows the big layer. Each layer is smooth (only wide
// turns), square (straight pieces with corners near 90 degrees, "like a
// randomised square wave") or absent. All sizes are in map units, which the
// app treats as kilometres, so a big province gets more big bends than a
// small one instead of being a scaled copy of it.
//
// LayerSettings, TwistSettings and FjordSettings are records: they never
// change, and "settings with { PieceLength = 40 }" makes a changed copy
// (the custom style window uses this).
//
// Every setting was chosen by the project owner in the gallery
// (visuals/border-styles-redesign.html in the project files).

using System;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>How one layer of a border is shaped.</summary>
public enum LayerShape
{
    /// <summary>The layer adds nothing (the line stays as it is).</summary>
    None,

    /// <summary>Only wide turns: never an acute angle.</summary>
    Smooth,

    /// <summary>Straight pieces joined by corners near 90 degrees ("randomised square wave").</summary>
    Square,

    /// <summary>Like Smooth, but with few turns, a fixed distance apart (the "rule" style; big layer only).</summary>
    FewTurns,
}

/// <summary>
/// The settings of one layer. Example: big layer of "noisy fractured":
/// pieces of 56 km, at most 20 km from the line, corners 90 ± 11 degrees, 18 % acute.
/// </summary>
public sealed record LayerSettings
{
    /// <summary>Square, Smooth, FewTurns or None.</summary>
    public LayerShape Shape { get; init; } = LayerShape.None;

    /// <summary>Typical length of one straight piece, in km (for FewTurns: the distance between turns).</summary>
    public double PieceLength { get; init; } = 30;

    /// <summary>How far the layer may stray from the line it follows, in km.</summary>
    public double MaxDistance { get; init; } = 10;

    /// <summary>Square: how far corners may differ from 90 degrees. Smooth: how much each piece may turn.</summary>
    public double CornerVariety { get; init; } = 10;

    /// <summary>Square only: the share of corners that are acute (sharp, below 90 degrees), 0 to 1.</summary>
    public double AcuteShare { get; init; }

    /// <summary>Smooth only: the largest turn from one piece to the next, in degrees.</summary>
    public double WidestTurn { get; init; } = 45;

    /// <summary>Checks that the numbers make sense.</summary>
    /// <param name="layerName">"big" or "small", for the message.</param>
    /// <exception cref="ArgumentException">When a number is out of range.</exception>
    public void Check(string layerName)
    {
        if (!(PieceLength >= 0.5 && PieceLength <= 5000))
        {
            throw new ArgumentException("The " + layerName + " piece length must be from 0.5 to 5000 km.");
        }

        if (!(MaxDistance >= 0 && MaxDistance <= 5000))
        {
            throw new ArgumentException("The " + layerName + " distance must be from 0 to 5000 km.");
        }

        if (!(CornerVariety >= 0 && CornerVariety <= 80) || !(WidestTurn >= 0 && WidestTurn <= 80))
        {
            throw new ArgumentException("The " + layerName + " angles must be from 0 to 80 degrees.");
        }

        if (!(AcuteShare >= 0 && AcuteShare <= 1))
        {
            throw new ArgumentException("The " + layerName + " share of acute corners must be from 0 to 1.");
        }
    }
}

/// <summary>River twist (rivers only): how winding the big layer is, and how that varies.</summary>
public sealed record TwistSettings
{
    /// <summary>0 = smooth river, 1 = very twisted (meanders looping back).</summary>
    public double Twist { get; init; } = 0.3;

    /// <summary>How much the twist changes along one river, 0 (never) to 1.</summary>
    public double ChangeAlongRiver { get; init; } = 1;

    /// <summary>How much the twist differs from one river to another, 0 (never) to 1.</summary>
    public double ChangeBetweenRivers { get; init; } = 0.3;
}

/// <summary>Fjords (coasts only). A fjord cuts into the land on the RIGHT of the line as drawn.</summary>
public sealed record FjordSettings
{
    /// <summary>Chance, 0 to 1, that a fjord starts where the coast is far enough out to sea.</summary>
    public double Chance { get; init; } = 0.6;

    /// <summary>How far out to sea the coast must be before a fjord, as a share of the big layer's distance.</summary>
    public double StartsFrom { get; init; } = 0.4;

    /// <summary>How long a fjord is, as a multiple of the big layer's distance.</summary>
    public double Length { get; init; } = 3;

    /// <summary>Width of a fjord's mouth, in km.</summary>
    public double MouthWidth { get; init; } = 22;

    /// <summary>How much a fjord may bend at each of its turns, in degrees.</summary>
    public double Bend { get; init; } = 35;
}

/// <summary>
/// All settings of a walk style (see the file header). Example: the "smooth" style
/// has a Smooth big layer and a Smooth small layer, no twist, no fjords.
/// </summary>
public sealed class WalkSettings
{
    /// <summary>The big layer, which follows the user's line.</summary>
    public LayerSettings Big { get; init; } = new LayerSettings();

    /// <summary>The small layer, which follows the big layer.</summary>
    public LayerSettings Small { get; init; } = new LayerSettings();

    /// <summary>True to round every corner into a curve (rivers).</summary>
    public bool RoundCorners { get; init; }

    /// <summary>River twist, or null for none. Only used with a Square big layer.</summary>
    public TwistSettings? Twist { get; init; }

    /// <summary>Fjords, or null for none. Only used with a Square big layer.</summary>
    public FjordSettings? Fjords { get; init; }

    /// <summary>
    /// True when the line, wherever it crosses itself, takes the shortcut and
    /// drops the loop (rivers, and fjords that meet). Otherwise crossings are
    /// smoothed away (CrossingRepair).
    /// </summary>
    public bool CutLoops
    {
        get { return Twist != null || Fjords != null; }
    }

    /// <summary>Checks every number.</summary>
    /// <exception cref="ArgumentException">When a setting is out of range, with a plain message.</exception>
    public void Check()
    {
        Big.Check("big");
        Small.Check("small");
        if (Small.Shape == LayerShape.FewTurns)
        {
            throw new ArgumentException("Only the big layer can have few turns.");
        }

        if (Twist != null && !(InRange(Twist.Twist) && InRange(Twist.ChangeAlongRiver) && InRange(Twist.ChangeBetweenRivers)))
        {
            throw new ArgumentException("The river twist settings must be from 0 to 1.");
        }

        if (Fjords != null)
        {
            bool ok = InRange(Fjords.Chance) && InRange(Fjords.StartsFrom)
                && Fjords.Length >= 0.1 && Fjords.Length <= 20
                && Fjords.MouthWidth >= 0.5 && Fjords.MouthWidth <= 500
                && Fjords.Bend >= 0 && Fjords.Bend <= 80;
            if (!ok)
            {
                throw new ArgumentException("A fjord setting is out of range.");
            }
        }
    }

    private static bool InRange(double value)
    {
        return value >= 0 && value <= 1;
    }
}
