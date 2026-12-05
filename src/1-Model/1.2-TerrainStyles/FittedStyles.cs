// FittedStyles.cs
//
// WHAT: the terrain styles fitted to real borders in step 6b, with their
// settings: fjord coast 2, rocky coast 1 (new), mountain border 2,
// fragmented political border 2, river 2. The smooth coast keeps version 1
// (Alban, 5 December 2026: "more noise in all styles except Smooth").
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

namespace FantasyMap.Model.TerrainStyles;

/// <summary>The fitted styles and their settings (see the file header).</summary>
public static class FittedStyles
{
    /// <summary>Fjord coast, version 2: fitted to western Norway, Baffin Island and Vancouver Island (GSHHG).</summary>
    public static readonly FittedSettings FjordCoast = new FittedSettings
    {
        // The line
        SampleCount = 1200,

        // Wander: slow sideways drift
        WanderAmount = 0.04256,
        WanderFrequency = 3,
        WanderPersistence = 0.7023,

        // Detail: small wiggles
        DetailAmount = 0.0034,
        DetailFrequency = 50,
        DetailPersistence = 0.5636,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.08,
        WarpAmount = 0.035,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 11.44,
        InletDepth = 0.04974,
        InletDepthSpread = 0.6,
        InletWidth = 0.101,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides
        CoarseAmount = 0.8762,
        CoarseFrequency = 1.199,
        CoarseInletGain = 0.5239,
    };

    /// <summary>Rocky coast, version 1: fitted to Brittany (GSHHG).</summary>
    public static readonly FittedSettings RockyCoast = new FittedSettings
    {
        // The line
        SampleCount = 1000,

        // Wander: slow sideways drift
        WanderAmount = 0.02378,
        WanderFrequency = 3,
        WanderPersistence = 0.6617,

        // Detail: small wiggles
        DetailAmount = 0.01755,
        DetailFrequency = 40,
        DetailPersistence = 0.6375,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.06,
        WarpAmount = 0.01929,
        SalientCount = 0,
        SalientHeight = 0,

        // Inlets (fjords, coves)
        InletsPerLine = 10.77,
        InletDepth = 0.04715,
        InletDepthSpread = 0.6,
        InletWidth = 0.15,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides
        CoarseAmount = 0.6765,
        CoarseFrequency = 2.326,
        CoarseInletGain = 0.289,
    };

    /// <summary>Mountain border, version 2: fitted to the Pyrenees, the Alps and the Andes (WDBII).</summary>
    public static readonly FittedSettings Mountain = new FittedSettings
    {
        // The line
        SampleCount = 800,

        // Wander: slow sideways drift
        WanderAmount = 0.01785,
        WanderFrequency = 2.5,
        WanderPersistence = 0.8523,

        // Detail: small wiggles
        DetailAmount = 0.02249,
        DetailFrequency = 30,
        DetailPersistence = 0.7226,

        // Ridges, warp and salients
        RidgeAmount = 0.02764,
        WarpWavelength = 0.1,
        WarpAmount = 0.01015,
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

        // Big shapes added to coarse guides
        CoarseAmount = 0.4744,
        CoarseFrequency = 2.359,
        CoarseInletGain = 0,
    };

    /// <summary>River, version 2: fitted to the lower Mississippi, the Jurua and Purus, and the lower Danube (WDBII).</summary>
    public static readonly FittedSettings River = new FittedSettings
    {
        // The line
        SampleCount = 600,

        // Wander: slow sideways drift
        WanderAmount = 0.01848,
        WanderFrequency = 2,
        WanderPersistence = 0.55,

        // Detail: small wiggles
        DetailAmount = 0.002986,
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
        MeanderSwing = 0.6835,
        MeanderBends = 16.33,

        // Big shapes added to coarse guides
        CoarseAmount = 0.4298,
        CoarseFrequency = 1.626,
        CoarseInletGain = 0,
    };

    /// <summary>Fragmented political border, version 2: fitted to the Holy Roman Empire in 1783 and today's German states.</summary>
    public static readonly FittedSettings FragmentedPolitical = new FittedSettings
    {
        // The line
        SampleCount = 800,

        // Wander: slow sideways drift
        WanderAmount = 0.01138,
        WanderFrequency = 3,
        WanderPersistence = 0.801,

        // Detail: small wiggles
        DetailAmount = 0.03281,
        DetailFrequency = 25,
        DetailPersistence = 0.8386,

        // Ridges, warp and salients
        RidgeAmount = 0,
        WarpWavelength = 0.1,
        WarpAmount = 0.00957,
        SalientCount = 4.5,
        SalientHeight = 0.01644,

        // Inlets (fjords, coves)
        InletsPerLine = 0,
        InletDepth = 0,
        InletDepthSpread = 0.5,
        InletWidth = 0.05,

        // Meanders (rivers)
        MeanderSwing = 0,
        MeanderBends = 6,

        // Big shapes added to coarse guides
        CoarseAmount = 0.6317,
        CoarseFrequency = 1.802,
        CoarseInletGain = 0,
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
