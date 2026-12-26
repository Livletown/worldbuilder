// FittedSettings.cs
//
// WHAT: the numbers that make one fitted terrain style (step 6b): how much
// sideways wander and fine detail, how rough each finer layer is, ridges,
// pushed lobes, inlets (fjords, rias), river meanders and salients. One
// FittedStyle (FittedStyle.cs) turns them into a line.
//
// WHY: in step 6b the styles are no longer tuned by hand but FITTED to real
// borders: a program (tools/StyleFitting) changes these numbers until
// generated borders have the same statistics as real ones (the "method of
// simulated moments"). For that, every number must be a setting, not a
// constant buried in code. The fitted values are in FittedStyles.cs.
//
// Every length is a part of the guide's length (0.05 = a twentieth), so a
// style looks the same whatever the map's units. Every amount is the value
// at roughness 0.5; roughness 1 doubles it, roughness 0 gives the guide.

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>The settings of a fitted terrain style (see the file header). Zero switches a part off.</summary>
public sealed record FittedSettings
{
    /// <summary>How many equal steps the guide is cut into (finer detail with more).</summary>
    public int SampleCount { get; init; } = 1000;

    /// <summary>Size of the large sideways wander, as a part of the guide length.</summary>
    public double WanderAmount { get; init; }

    /// <summary>Wander bumps per guide length in its first (largest) layer.</summary>
    public double WanderFrequency { get; init; } = 3;

    /// <summary>Strength of each finer wander layer compared with the one before, 0 to 0.95.</summary>
    public double WanderPersistence { get; init; } = 0.6;

    /// <summary>Size of the fine detail, as a part of the guide length.</summary>
    public double DetailAmount { get; init; }

    /// <summary>Detail bumps per guide length in its first layer.</summary>
    public double DetailFrequency { get; init; } = 40;

    /// <summary>Strength of each finer detail layer compared with the one before, 0 to 0.95 (high: jagged).</summary>
    public double DetailPersistence { get; init; } = 0.6;

    /// <summary>Size of the V-shaped crest creases of mountain borders ("ridged" noise).</summary>
    public double RidgeAmount { get; init; }

    /// <summary>Size of the areas pushed sideways and along (lobes, overhangs), as a part of the guide length.</summary>
    public double WarpWavelength { get; init; } = 0.1;

    /// <summary>How far those areas are pushed, as a part of the guide length.</summary>
    public double WarpAmount { get; init; }

    /// <summary>Average number of inlets (fjords, rias, bays) cut into the land side.</summary>
    public double InletsPerLine { get; init; }

    /// <summary>Average inlet depth, as a part of the guide length.</summary>
    public double InletDepth { get; init; }

    /// <summary>0: all inlets equally deep; 1: most shallow and a few very deep.</summary>
    public double InletDepthSpread { get; init; } = 0.5;

    /// <summary>Inlet width at its mouth, as a part of its depth.</summary>
    public double InletWidth { get; init; } = 0.05;

    /// <summary>Largest heading swing of river meanders, in radians (0: no meanders).</summary>
    public double MeanderSwing { get; init; }

    /// <summary>Average number of full meander bends (left and right) per guide length.</summary>
    public double MeanderBends { get; init; } = 6;

    /// <summary>Average number of salients (broad bulges of a political border).</summary>
    public double SalientCount { get; init; }

    /// <summary>Average salient height, as a part of the guide length.</summary>
    public double SalientHeight { get; init; }

    /// <summary>
    /// Size of the big shapes added when the guide is coarser than the real
    /// borders' guides in the fitting (12 pieces), as a part of one guide
    /// piece's length. 0: none. See FittedStyle.CoarseOffset.
    /// </summary>
    public double CoarseAmount { get; init; }

    /// <summary>Waves of the big shapes per guide piece (see CoarseAmount).</summary>
    public double CoarseFrequency { get; init; } = 1.5;

    /// <summary>
    /// How much deeper inlets get on a coarse guide: their depth is
    /// multiplied by 1 + CoarseInletGain * (12 / pieces - 1). 0: the same depth.
    /// </summary>
    public double CoarseInletGain { get; init; }

    /// <summary>
    /// How "square" the big shapes are (the project owner, 5 December 2026: real coasts
    /// have more block-shaped headlands and bays than pointed ones). 0: the
    /// smooth noise as it is (rounded, pointed bumps); more: flatter tops and
    /// steeper sides. See FittedStyle.Squared.
    /// </summary>
    public double Squareness { get; init; }

    /// <summary>
    /// How much the guide's corners are rounded before shaping, as a part of
    /// the length of one guide piece (GuideFrame.Bends): 0 keeps the corners
    /// sharp; 0.5 averages the guide over half a piece. The project owner (5 December
    /// 2026) saw the straight pieces and sharp corners of detailed guides
    /// show through as "triangles". See FittedStyle.RoundedFrame.
    /// </summary>
    public double GuideRounding { get; init; }

    /// <summary>
    /// Straight stretches (the project owner, 5 December 2026: political borders "as if
    /// drawn with a ruler"): the big shapes are simplified with this
    /// tolerance, as a part of the guide length, before the detail is laid
    /// on them, so they become straight runs between sharp corners. 0: off.
    /// </summary>
    public double StraightRuns { get; init; }

    /// <summary>
    /// How much of the small detail is removed on a straight guide (1 piece),
    /// from 0 (none) to 1 (all); less on finer guides, none from 12 pieces.
    /// The project owner found straight-line mountains too full of small zigzags.
    /// </summary>
    public double CoarseDetailCut { get; init; }
}
