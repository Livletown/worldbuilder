// FitPlans.cs
//
// WHAT: for each fitted style, where the search starts (settings close to
// the hand-tuned version 1) and which settings it may change.
//
// WHY: a search over every setting at once would be slow and could wander
// into settings the data cannot pin down (for example the finest detail of
// a coarse historical border). So each style frees only the settings its
// data can tell something about; the others keep their version 1 values.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>One setting the search may change.</summary>
/// <param name="Name">Its name, for reports.</param>
/// <param name="Get">Reads it from settings.</param>
/// <param name="Set">Gives settings with a new value.</param>
/// <param name="IsFraction">True for a setting between 0 and 0.95 (a persistence); false for any positive number.</param>
public sealed record FreeSetting(string Name, Func<FittedSettings, double> Get, Func<FittedSettings, double, FittedSettings> Set, bool IsFraction);

/// <summary>A style to fit: its name, version, start settings and free settings.</summary>
/// <param name="Name">The style name stored in files.</param>
/// <param name="Version">The version the fitted settings get.</param>
/// <param name="DisplayName">The name shown to people.</param>
/// <param name="Start">Where the search starts.</param>
/// <param name="Free">The settings the search may change.</param>
public sealed record FitPlan(string Name, int Version, string DisplayName, FittedSettings Start, List<FreeSetting> Free)
{
    /// <summary>
    /// When set, only real windows whose source contains this text are used
    /// (for example "Norway": the project owner wants the fjord coast to look like Norway).
    /// </summary>
    public string? SourceFilter { get; init; }

    /// <summary>The real windows this plan is fitted to.</summary>
    /// <param name="all">All windows of the style.</param>
    /// <returns>The windows that pass SourceFilter.</returns>
    public List<RealWindow> WindowsFrom(List<RealWindow> all)
    {
        return SourceFilter == null ? all : all.FindAll(w => w.Source.Contains(SourceFilter, StringComparison.Ordinal));
    }
}

/// <summary>The plans of every fitted style (see the file header).</summary>
public static class FitPlans
{
    private static readonly FreeSetting Wander = new("WanderAmount", s => s.WanderAmount, (s, v) => s with { WanderAmount = v }, false);
    private static readonly FreeSetting WanderRough = new("WanderPersistence", s => s.WanderPersistence, (s, v) => s with { WanderPersistence = v }, true);
    private static readonly FreeSetting Detail = new("DetailAmount", s => s.DetailAmount, (s, v) => s with { DetailAmount = v }, false);
    private static readonly FreeSetting DetailRough = new("DetailPersistence", s => s.DetailPersistence, (s, v) => s with { DetailPersistence = v }, true);
    private static readonly FreeSetting Warp = new("WarpAmount", s => s.WarpAmount, (s, v) => s with { WarpAmount = v }, false);
    private static readonly FreeSetting Inlets = new("InletsPerLine", s => s.InletsPerLine, (s, v) => s with { InletsPerLine = v }, false);
    private static readonly FreeSetting InletDepth = new("InletDepth", s => s.InletDepth, (s, v) => s with { InletDepth = v }, false);
    private static readonly FreeSetting InletWidth = new("InletWidth", s => s.InletWidth, (s, v) => s with { InletWidth = v }, false);
    private static readonly FreeSetting Ridge = new("RidgeAmount", s => s.RidgeAmount, (s, v) => s with { RidgeAmount = v }, false);
    private static readonly FreeSetting Swing = new("MeanderSwing", s => s.MeanderSwing, (s, v) => s with { MeanderSwing = v }, false);
    private static readonly FreeSetting Bends = new("MeanderBends", s => s.MeanderBends, (s, v) => s with { MeanderBends = v }, false);
    private static readonly FreeSetting Coarse = new("CoarseAmount", s => s.CoarseAmount, (s, v) => s with { CoarseAmount = v }, false);
    private static readonly FreeSetting CoarseWaves = new("CoarseFrequency", s => s.CoarseFrequency, (s, v) => s with { CoarseFrequency = v }, false);
    private static readonly FreeSetting CoarseInlets = new("CoarseInletGain", s => s.CoarseInletGain, (s, v) => s with { CoarseInletGain = v }, false);
    private static readonly FreeSetting InletSpread = new("InletDepthSpread", s => s.InletDepthSpread, (s, v) => s with { InletDepthSpread = v }, true);
    private static readonly FreeSetting DetailWaves = new("DetailFrequency", s => s.DetailFrequency, (s, v) => s with { DetailFrequency = v }, false);
    private static readonly FreeSetting Rounding = new("GuideRounding", s => s.GuideRounding, (s, v) => s with { GuideRounding = v }, true);
    private static readonly FreeSetting Square = new("Squareness", s => s.Squareness, (s, v) => s with { Squareness = v }, false);
    private static readonly FreeSetting Salient = new("SalientHeight", s => s.SalientHeight, (s, v) => s with { SalientHeight = v }, false);

    /// <summary>All plans, by style name.</summary>
    public static readonly Dictionary<string, FitPlan> All = new Dictionary<string, FitPlan>
    {
        ["fjord-coast"] = new FitPlan("fjord-coast", 2, "Fjord coast", new FittedSettings
        {
            SampleCount = 1200, WanderAmount = 0.06, WanderFrequency = 3, WanderPersistence = 0.7,
            DetailAmount = 0.004, DetailFrequency = 50, DetailPersistence = 0.6,
            WarpWavelength = 0.08, WarpAmount = 0.035,
            InletsPerLine = 18, InletDepth = 0.12, InletDepthSpread = 0.6, InletWidth = 0.05,
        }, new List<FreeSetting> { Wander, WanderRough, Detail, DetailRough, Inlets, InletDepth, InletWidth, Coarse, CoarseWaves, CoarseInlets, Square, InletSpread, DetailWaves, Rounding }) { SourceFilter = "Norway" },
        ["rocky-coast"] = new FitPlan("rocky-coast", 1, "Rocky coast", new FittedSettings
        {
            SampleCount = 1000, WanderAmount = 0.04, WanderFrequency = 3, WanderPersistence = 0.65,
            DetailAmount = 0.01, DetailFrequency = 40, DetailPersistence = 0.65,
            WarpWavelength = 0.06, WarpAmount = 0.03,
            InletsPerLine = 8, InletDepth = 0.06, InletDepthSpread = 0.6, InletWidth = 0.15,
        }, new List<FreeSetting> { Wander, WanderRough, Detail, DetailRough, Inlets, InletDepth, Warp, Coarse, CoarseWaves, CoarseInlets, Rounding }),
        ["mountain"] = new FitPlan("mountain", 2, "Mountain border", new FittedSettings
        {
            SampleCount = 800, WanderAmount = 0.135, WanderFrequency = 2.5, WanderPersistence = 0.58,
            DetailAmount = 0.01, DetailFrequency = 30, DetailPersistence = 0.6,
            RidgeAmount = 0.05, WarpWavelength = 0.1, WarpAmount = 0.055,
        }, new List<FreeSetting> { Wander, WanderRough, Detail, DetailRough, Ridge, Warp, Coarse, CoarseWaves, Square }),
        ["river"] = new FitPlan("river", 2, "River", new FittedSettings
        {
            SampleCount = 600, MeanderSwing = 0.85, MeanderBends = 6,
            WanderAmount = 0.1, WanderFrequency = 2, WanderPersistence = 0.55,
            DetailAmount = 0.002, DetailFrequency = 90, DetailPersistence = 0.5,
        }, new List<FreeSetting> { Swing, Bends, Wander, Detail, Coarse, CoarseWaves }),
        ["fragmented-political"] = new FitPlan("fragmented-political", 2, "Fragmented political border", new FittedSettings
        {
            SampleCount = 800, WanderAmount = 0.17, WanderFrequency = 3, WanderPersistence = 0.62,
            DetailAmount = 0.018, DetailFrequency = 25, DetailPersistence = 0.6,
            SalientCount = 4.5, SalientHeight = 0.035, WarpWavelength = 0.1, WarpAmount = 0.06,
        }, new List<FreeSetting> { Wander, WanderRough, Detail, DetailRough, Salient, Warp, Coarse, CoarseWaves, Square, Rounding }),
    };
}
