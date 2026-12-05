// Program.cs
//
// WHAT: the entry point of the style-fitting tool (step 6b, part B):
//   fit <style> [evaluations]   fits one style's settings to its real borders
//                               and prints them, ready to paste into
//                               src/1-Model/1.2-TerrainStyles/FittedStyles.cs;
//   compare <style>             prints real, version 1 and fitted moments;
//   gallery <output.html>       draws the gallery of fitted borders for Alban;
//   bends <style>               counts how many pieces (GuideFrame.Bends) the
//                               real windows' guides of 12, 4 and 1 pieces get.
//
// WHY A TOOL AND NOT A TEST: a fit takes minutes; tests must stay fast. The
// tool is built by CI (so it keeps compiling) but only run by hand.

using System;
using System.Collections.Generic;
using System.IO;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Tools.StyleFitting;

/// <summary>The tool's entry point (see the file header).</summary>
public static class Program
{
    /// <summary>Runs one command.</summary>
    /// <param name="args">The command and its arguments.</param>
    /// <returns>0 when it worked.</returns>
    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: fit <style> [evaluations] | compare <style> | gallery <output.html>");
            return 1;
        }

        Dictionary<string, List<RealWindow>> data = RealWindows.Read(DataPath());
        if (args[0] == "gallery")
        {
            File.WriteAllText(args[1], GalleryPage.Build(data));
            Console.WriteLine("Gallery written to " + args[1]);
            return 0;
        }

        FitPlan plan = FitPlans.All[args[1]];
        if (args[0] == "bends")
        {
            PrintBends(data[plan.Name], plan.Start.SampleCount);
            return 0;
        }

        MomentFit fit = new MomentFit(data[plan.Name], 2);
        if (args[0] == "fit")
        {
            int evaluations = args.Length > 2 ? int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 150;
            // Warm start: from the settings now in FittedStyles.cs when the
            // style has them (a refit), else from the plan's first guesses.
            FittedSettings start = FittedStyles.SettingsOf(plan.Name) ?? plan.Start;
            if (start.CoarseAmount <= 0)
            {
                start = start with { CoarseAmount = 0.3, CoarseInletGain = start.InletDepth > 0 ? 0.2 : 0 };
            }

            FittedSettings best = Fitter.Fit(plan with { Start = start }, fit, evaluations);
            Console.WriteLine(Fitter.AsCode(best));
            Report(plan, fit, best);
            return 0;
        }

        Report(plan, fit, FittedStyles.SettingsOf(plan.Name) ?? plan.Start);
        return 0;
    }

    /// <summary>Finds real-borders.json, from the repository root.</summary>
    /// <returns>Its full path.</returns>
    public static string DataPath()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder != null && !File.Exists(Path.Combine(folder, "FantasyMap.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        if (folder == null)
        {
            throw new InvalidOperationException("Run the tool from inside the repository.");
        }

        return Path.Combine(folder, "tests", "Model.Tests", "TerrainStyleTests", "References", "real-borders.json");
    }

    // For each coarseness, how many windows' guides get each count of bends.
    private static void PrintBends(List<RealWindow> windows, int sampleCount)
    {
        foreach (int pieces in MomentFit.GuidePieces)
        {
            SortedDictionary<int, int> counts = new SortedDictionary<int, int>();
            foreach (RealWindow window in windows)
            {
                int bends = new GuideFrame(MomentFit.CoarserGuide(window.Guide, pieces), sampleCount).Bends;
                counts[bends] = counts.GetValueOrDefault(bends) + 1;
            }

            Console.Write(pieces + " pieces:");
            foreach (KeyValuePair<int, int> entry in counts)
            {
                Console.Write($" {entry.Key} bends x{entry.Value}");
            }

            Console.WriteLine();
        }
    }

    private static void Report(FitPlan plan, MomentFit fit, FittedSettings settings)
    {
        TerrainStyle? old = StyleRegistry.Find(plan.Name, 1);
        double[] oldMoments = old != null && plan.Version > 1 ? fit.Simulate(old) : new double[MomentFit.MomentCount];
        double[] fitted = fit.Simulate(new FittedStyle(plan.Name, plan.Version, plan.DisplayName, settings));
        Console.WriteLine($"{"moment (guide pieces)",-24}{"real",10}{"spread",10}{"version 1",12}{"fitted",10}");
        for (int k = 0; k < MomentFit.MomentCount; k++)
        {
            Console.WriteLine($"{MomentFit.NameOf(k),-24}{fit.Targets[k],10:0.000}{fit.Spreads[k],10:0.000}{oldMoments[k],12:0.000}{fitted[k],10:0.000}");
        }

        Console.WriteLine($"distance: version 1 {(old != null && plan.Version > 1 ? fit.Distance(oldMoments) : double.NaN):0.00}, fitted {fit.Distance(fitted):0.00}");
    }
}
