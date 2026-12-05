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
        SampleCount = 1200, WanderAmount = 0.06, WanderFrequency = 3, WanderPersistence = 0.7,
        DetailAmount = 0.004, DetailFrequency = 50, DetailPersistence = 0.6,
        WarpWavelength = 0.08, WarpAmount = 0.035,
        InletsPerLine = 18, InletDepth = 0.12, InletDepthSpread = 0.6, InletWidth = 0.05,
    };

    /// <summary>Rocky coast, version 1: fitted to Brittany (GSHHG).</summary>
    public static readonly FittedSettings RockyCoast = new FittedSettings
    {
        SampleCount = 1000, WanderAmount = 0.04, WanderFrequency = 3, WanderPersistence = 0.65,
        DetailAmount = 0.01, DetailFrequency = 40, DetailPersistence = 0.65,
        WarpWavelength = 0.06, WarpAmount = 0.03,
        InletsPerLine = 8, InletDepth = 0.06, InletDepthSpread = 0.6, InletWidth = 0.15,
    };

    /// <summary>Mountain border, version 2: fitted to the Pyrenees, the Alps and the Andes (WDBII).</summary>
    public static readonly FittedSettings Mountain = new FittedSettings
    {
        SampleCount = 800, WanderAmount = 0.135, WanderFrequency = 2.5, WanderPersistence = 0.58,
        DetailAmount = 0.01, DetailFrequency = 30, DetailPersistence = 0.6,
        RidgeAmount = 0.05, WarpWavelength = 0.1, WarpAmount = 0.055,
    };

    /// <summary>River, version 2: fitted to the lower Mississippi, the Jurua and Purus, and the lower Danube (WDBII).</summary>
    public static readonly FittedSettings River = new FittedSettings
    {
        SampleCount = 600, MeanderSwing = 0.85, MeanderBends = 6,
        WanderAmount = 0.1, WanderFrequency = 2, WanderPersistence = 0.55,
        DetailAmount = 0.002, DetailFrequency = 90, DetailPersistence = 0.5,
    };

    /// <summary>Fragmented political border, version 2: fitted to the Holy Roman Empire in 1783 and today's German states.</summary>
    public static readonly FittedSettings FragmentedPolitical = new FittedSettings
    {
        SampleCount = 800, WanderAmount = 0.17, WanderFrequency = 3, WanderPersistence = 0.62,
        DetailAmount = 0.018, DetailFrequency = 25, DetailPersistence = 0.6,
        SalientCount = 4.5, SalientHeight = 0.035, WarpWavelength = 0.1, WarpAmount = 0.06,
    };

    /// <summary>The fitted styles, made once, for StyleRegistry.</summary>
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
