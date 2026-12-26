// FittedStyles.cs
//
// WHAT: the terrain styles fitted to real borders in step 6b, with their
// settings: fjord coast 2, rocky coast 1 (new), mountain border 2,
// fragmented political border 2, river 2. The smooth coast keeps version 1
// (the project owner, 5 December 2026: "more noise in all styles except Smooth").
//
// WHY: the numbers were not chosen by hand. The tool in tools/StyleFitting
// changed each style's free settings until the averages of eleven shape
// statistics of its borders (detail at six zoom scales, turning angles,
// distance from the guide) matched those of real borders drawn from the
// same guides (method of simulated moments). Real data and its licences:
// tools/StyleFitting/README.md. The fit report of each style is in
// docs/steps/step-06b.md.
//
// A released style never changes: to refit, add a new version and keep this one.

using System.Collections.Generic;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>The fitted styles and their settings (see the file header).</summary>
public static class FittedStyles
{
    /// <summary>Fjord coast, version 2: fitted to western Norway, Baffin Island and Vancouver Island (GSHHG).</summary>
    public static readonly FittedSettings FjordCoast = new FittedSettings
    {
        // The line
        SampleCount = 1200,

        // Wander: slow sideways drift
        WanderAmount = 0.03214,
        WanderFrequency = 3,
        WanderPersistence = 0.7624,

        // Detail: small wiggles, laid along the big shapes
        DetailAmount = 0.006688,
        DetailFrequency = 65.68,
        DetailPersistence = 0.6096,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.08,
        WarpAmount = 0.035,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 19.17,
        InletDepth = 0.04447,
        InletDepthSpread = 0.6101,
        InletWidth = 0.1267,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides, and their squareness
        CoarseAmount = 0.5327,
        CoarseFrequency = 1.438,
        CoarseInletGain = 0.4627,
        Squareness = 1.219,

        // Rounding of the guide corners
        GuideRounding = 0.4066,
    };

    /// <summary>Rocky coast, version 1: fitted to Brittany (GSHHG).</summary>
    public static readonly FittedSettings RockyCoast = new FittedSettings
    {
        // The line
        SampleCount = 1000,

        // Wander: slow sideways drift
        WanderAmount = 0.01619,
        WanderFrequency = 3,
        WanderPersistence = 0.8032,

        // Detail: small wiggles, laid along the big shapes
        DetailAmount = 0.02249,
        DetailFrequency = 40,
        DetailPersistence = 0.791,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.06,
        WarpAmount = 0.02236,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 11.89,
        InletDepth = 0.04484,
        InletDepthSpread = 0.6,
        InletWidth = 0.15,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides, and their squareness
        CoarseAmount = 0.2818,
        CoarseFrequency = 1.584,
        CoarseInletGain = 0.25,
        Squareness = 5.285,  // chosen by the project owner from the gallery (the "squarer" variant), not fitted

        // Rounding of the guide corners
        GuideRounding = 0.5511,
    };

    /// <summary>Mountain border, version 2: fitted to the Pyrenees, the Alps and the Andes (WDBII).</summary>
    public static readonly FittedSettings Mountain = new FittedSettings
    {
        // The line
        SampleCount = 800,

        // Wander: slow sideways drift
        WanderAmount = 0.0111,
        WanderFrequency = 2.5,
        WanderPersistence = 0.8862,

        // Detail: small wiggles, laid along the big shapes
        DetailAmount = 0.02027,
        DetailFrequency = 30,
        DetailPersistence = 0.8021,

        // Ridges, warp and salients
        RidgeAmount = 0.0282,
        WarpWavelength = 0.1,
        WarpAmount = 0.01226,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 0,
        InletDepth = 0,
        InletDepthSpread = 0.5,
        InletWidth = 0.05,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides, and their squareness
        CoarseAmount = 0.3417,
        CoarseFrequency = 2.054,
        CoarseInletGain = 0,
        Squareness = 4.23,  // the project owner's choice from the gallery, not fitted
        CoarseDetailCut = 0.6,
    };

    /// <summary>River, version 2: fitted to the lower Mississippi, the Jurua and Purus, and the lower Danube (WDBII).</summary>
    public static readonly FittedSettings River = new FittedSettings
    {
        // The line
        SampleCount = 600,

        // Wander: slow sideways drift
        WanderAmount = 0.01655,
        WanderFrequency = 2,
        WanderPersistence = 0.55,

        // Detail: small wiggles, laid along the big shapes
        DetailAmount = 0.004159,
        DetailFrequency = 90,
        DetailPersistence = 0.5,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.1,
        WarpAmount = 0,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 0,
        InletDepth = 0,
        InletDepthSpread = 0.5,
        InletWidth = 0.05,

        // Meanders (rivers)
        MeanderSwing = 0.7011,
        MeanderBends = 16.24,

        // Big shapes added to coarse guides, and their squareness
        CoarseAmount = 0.4246,
        CoarseFrequency = 1.642,
        CoarseInletGain = 0,
        Squareness = 0,
    };

    /// <summary>Fragmented political border, version 2: fitted to the Holy Roman Empire in 1783 and today's German states.</summary>
    public static readonly FittedSettings FragmentedPolitical = new FittedSettings
    {
        // The line
        SampleCount = 800,

        // Wander: slow sideways drift
        WanderAmount = 0.011,  // the project owner's choice from the gallery, not fitted
        WanderFrequency = 3,
        WanderPersistence = 0.8475,

        // Detail: small wiggles, laid along the big shapes
        DetailAmount = 0.006,  // the project owner's choice from the gallery, not fitted
        DetailFrequency = 25,
        DetailPersistence = 0.8747,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.1,
        WarpAmount = 0.01114,
        SalientCount = 4.5,
        SalientHeight = 0.03,  // the project owner's choice from the gallery, not fitted

        // Inlets (fjords, coves)
        InletsPerLine = 0,
        InletDepth = 0,
        InletDepthSpread = 0.5,
        InletWidth = 0.05,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides, and their squareness
        CoarseAmount = 0.45,  // the project owner's choice from the gallery, not fitted
        CoarseFrequency = 1.837,
        CoarseInletGain = 0,
        Squareness = 3,  // the project owner's choice from the gallery, not fitted

        // Chosen by the project owner's eye (gallery, 5 December 2026), not fitted
        StraightRuns = 0.008,
        CoarseDetailCut = 0.5,
    };

    /// <summary>Makes the fitted styles (new objects at each call; StyleRegistry keeps one set).</summary>
    /// <returns>A new list.</returns>
    public static List<TerrainStyle> All()
    {
        return new List<TerrainStyle>
        {
            new FittedStyle("fjord-coast", 2, "Fjord coast", FjordCoast),
            new FittedStyle("rocky-coast", 1, "Rocky coast", RockyCoast),
            new FittedStyle("mountain", 2, "Mountain border", Mountain),
            new FittedStyle("fragmented-political", 2, "Fragmented political border", FragmentedPolitical),
            new FittedStyle("river", 2, "River", River),
        };
    }

    /// <summary>The settings of a fitted style by name, or null when it has none.</summary>
    /// <param name="name">The style name, for example "river".</param>
    /// <returns>The settings, or null.</returns>
    public static FittedSettings? SettingsOf(string name)
    {
        foreach (TerrainStyle style in All())
        {
            if (style.Name == name && style is FittedStyle fitted)
            {
                return fitted.Settings;
            }
        }

        return null;
    }
}
