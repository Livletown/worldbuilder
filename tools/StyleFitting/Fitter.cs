// Fitter.cs
//
// WHAT: runs the search for one style: the free settings are turned into
// plain numbers (logarithm for positive settings, "logit" for settings
// between 0 and 0.95), Nelder-Mead moves them, and the distance between
// real and generated moments (MomentFit.cs) is what it makes small.
//
// A small pull back towards the start ("prior", weight PriorWeight) keeps
// settings the data cannot pin down near their starting values instead of
// letting them drift to extremes that change nothing measurable. The start
// is the settings now in FittedStyles.cs (a refit), or the plan's first
// guesses (FitPlans.cs) for a style that has none yet; see Program.cs.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>Fits one style (see the file header).</summary>
public static class Fitter
{
    /// <summary>Weight of the pull back towards the start settings.</summary>
    public const double PriorWeight = 0.05;

    private const double MaxFraction = 0.95;

    /// <summary>Fits a style's free settings.</summary>
    /// <param name="plan">The style and its free settings.</param>
    /// <param name="fit">The real windows' moments.</param>
    /// <param name="evaluations">How many times the search may generate a full set of borders.</param>
    /// <returns>The best settings found.</returns>
    public static FittedSettings Fit(FitPlan plan, MomentFit fit, int evaluations)
    {
        double[] start = new double[plan.Free.Count];
        for (int i = 0; i < start.Length; i++)
        {
            start[i] = ToSearch(plan.Free[i], plan.Free[i].Get(plan.Start));
        }

        Func<double[], double> distance = x =>
        {
            FittedSettings settings = FromSearch(plan, x);
            double prior = 0;
            for (int i = 0; i < x.Length; i++)
            {
                prior += (x[i] - start[i]) * (x[i] - start[i]);
            }

            return fit.Distance(fit.Simulate(new FittedStyle(plan.Name, plan.Version, plan.DisplayName, settings))) + (PriorWeight * prior);
        };
        (double[] best, double value) = NelderMead.Minimise(distance, start, 0.4, evaluations,
            (count, v) => Console.WriteLine($"  after {count} evaluations: distance {v:0.000}"));
        Console.WriteLine($"best distance {value:0.000}");
        return FromSearch(plan, best);
    }

    /// <summary>The settings as C# code, to paste into FittedStyles.cs.</summary>
    /// <param name="s">The settings.</param>
    /// <returns>The code.</returns>
    public static string AsCode(FittedSettings s)
    {
        StringBuilder code = new StringBuilder("new FittedSettings\n{\n");
        foreach (System.Reflection.PropertyInfo property in typeof(FittedSettings).GetProperties())
        {
            object? value = property.GetValue(s);
            string text = value is double d ? Round(d) : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            code.Append($"    {property.Name} = {text},\n");
        }

        return code.Append('}').ToString();
    }

    private static FittedSettings FromSearch(FitPlan plan, double[] x)
    {
        FittedSettings settings = plan.Start;
        for (int i = 0; i < x.Length; i++)
        {
            settings = plan.Free[i].Set(settings, FromSearch(plan.Free[i], x[i]));
        }

        return settings;
    }

    private static double ToSearch(FreeSetting setting, double value)
    {
        if (setting.IsFraction)
        {
            double p = value / MaxFraction;
            return Math.Log(p / (1 - p));
        }

        if (!(value > 0))
        {
            // The search works on logarithms: a positive setting cannot start at 0.
            throw new ArgumentException("The free setting " + setting.Name + " must start above 0, not " + value + ".");
        }

        return Math.Log(value);
    }

    private static double FromSearch(FreeSetting setting, double x)
    {
        if (setting.IsFraction)
        {
            return MaxFraction / (1 + Math.Exp(-x));
        }

        return Math.Exp(x);
    }

    // Four significant digits: the fit is not more precise than that.
    private static string Round(double value)
    {
        return value.ToString("G4", CultureInfo.InvariantCulture);
    }
}
