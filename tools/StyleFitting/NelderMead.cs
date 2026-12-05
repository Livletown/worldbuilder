// NelderMead.cs
//
// WHAT: finds numbers that make a function small, without needing its
// slope: the Nelder-Mead "simplex" search (J. Nelder and R. Mead, The
// Computer Journal, 1965), with the standard coefficients (reflect 1,
// expand 2, contract 0.5, shrink 0.5).
//
// WHY: the distance between real and generated borders (MomentFit.cs) is
// computed by generating borders; it has no formula for its slope, and is
// slightly bumpy. Nelder-Mead handles such functions well with a few
// hundred evaluations when there are fewer than about ten numbers.

using System;

namespace Worldbuilder.Tools.StyleFitting;

/// <summary>The Nelder-Mead search (see the file header).</summary>
public static class NelderMead
{
    /// <summary>Searches for the smallest value of a function.</summary>
    /// <param name="f">The function.</param>
    /// <param name="start">Where to start.</param>
    /// <param name="step">The size of the first moves, in each direction.</param>
    /// <param name="maxEvaluations">When to stop.</param>
    /// <param name="report">Called after each improvement (evaluation count, best value).</param>
    /// <returns>The best numbers found and their value.</returns>
    public static (double[] Best, double Value) Minimise(Func<double[], double> f, double[] start, double step, int maxEvaluations, Action<int, double> report)
    {
        int n = start.Length;
        double[][] points = new double[n + 1][];
        double[] values = new double[n + 1];
        int evaluations = 0;
        for (int i = 0; i <= n; i++)
        {
            points[i] = (double[])start.Clone();
            if (i > 0)
            {
                points[i][i - 1] += step;
            }

            values[i] = f(points[i]);
            evaluations++;
        }

        double lastBest = double.MaxValue;
        while (evaluations < maxEvaluations)
        {
            Array.Sort(values, points);
            if (values[0] < lastBest)
            {
                lastBest = values[0];
                report(evaluations, lastBest);
            }

            double[] centre = new double[n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    centre[j] += points[i][j] / n;
                }
            }

            double[] reflected = Toward(centre, points[n], -1);
            double rv = f(reflected);
            evaluations++;
            if (rv < values[0])
            {
                double[] expanded = Toward(centre, points[n], -2);
                double ev = f(expanded);
                evaluations++;
                (points[n], values[n]) = ev < rv ? (expanded, ev) : (reflected, rv);
            }
            else if (rv < values[n - 1])
            {
                (points[n], values[n]) = (reflected, rv);
            }
            else
            {
                double[] contracted = Toward(centre, points[n], 0.5);
                double cv = f(contracted);
                evaluations++;
                if (cv < values[n])
                {
                    (points[n], values[n]) = (contracted, cv);
                }
                else
                {
                    for (int i = 1; i <= n; i++)
                    {
                        points[i] = Toward(points[0], points[i], 0.5);
                        values[i] = f(points[i]);
                        evaluations++;
                    }
                }
            }
        }

        Array.Sort(values, points);
        return (points[0], values[0]);
    }

    // centre + factor * (point - centre): -1 reflects, -2 expands, 0.5 contracts.
    private static double[] Toward(double[] centre, double[] point, double factor)
    {
        double[] result = new double[centre.Length];
        for (int j = 0; j < centre.Length; j++)
        {
            result[j] = centre[j] + (factor * (point[j] - centre[j]));
        }

        return result;
    }
}
