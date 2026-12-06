// LabelMath.cs
//
// WHAT: two small pieces of arithmetic used to place names:
//   - LongDirection: the main axis of a cloud of points, from its spread
//     (the "covariance": how much x varies, y varies, and both together);
//   - FitPolynomial: the straight line or parabola closest to some points
//     (weighted least squares).
//
// WHY APART: both are textbook formulas, easier to check (and to test) on
// their own than in the middle of LabelPlacer.
//
// Sources: the eigenvector of a 2-by-2 symmetric matrix (any linear algebra
// book, for example Strang, "Introduction to Linear Algebra", chapter 6);
// least squares by the "normal equations", solved by Gaussian elimination
// (Strang, chapters 2 and 4). Square roots only, no angles (rule 7 of CLAUDE.md).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Labels;

/// <summary>The arithmetic behind label placement (see the file header).</summary>
public static class LabelMath
{
    /// <summary>
    /// The direction in which a cloud of points is longest.
    /// Example: points spread along a diagonal give about (0.71, 0.71).
    /// </summary>
    /// <param name="sxx">Sum of (x - mean x) squared, each point weighted.</param>
    /// <param name="sxy">Sum of (x - mean x) times (y - mean y).</param>
    /// <param name="syy">Sum of (y - mean y) squared.</param>
    /// <returns>
    /// The direction as a unit vector (x is never below 0, so it points right
    /// or straight up), and how much longer than wide the cloud is (the
    /// square root of the ratio of the two spreads; 1 for a round cloud).
    /// </returns>
    public static (double X, double Y, double Ratio) LongDirection(double sxx, double sxy, double syy)
    {
        // The two "eigenvalues": the spread along the longest and the shortest direction.
        double half = (sxx - syy) / 2;
        double root = Math.Sqrt((half * half) + (sxy * sxy));
        double largest = ((sxx + syy) / 2) + root;
        double smallest = ((sxx + syy) / 2) - root;

        // Its "eigenvector": two formulas give it; the longer one is the more precise.
        double ax = sxy;
        double ay = largest - sxx;
        double bx = largest - syy;
        double by = sxy;
        double x = ax;
        double y = ay;
        if ((bx * bx) + (by * by) > (ax * ax) + (ay * ay))
        {
            x = bx;
            y = by;
        }

        double length = Math.Sqrt((x * x) + (y * y));
        if (length <= 0)
        {
            return (1, 0, 1);
        }

        x /= length;
        y /= length;

        // Read from left to right; straight up/down reads upwards (y grows downwards on the map).
        if (x < 0 || (x == 0 && y > 0))
        {
            x = -x;
            y = -y;
        }

        double ratio = smallest > 0 ? Math.Sqrt(largest / smallest) : double.PositiveInfinity;
        return (x, y, ratio);
    }

    /// <summary>
    /// The polynomial closest to some points (weighted least squares).
    /// Example: points on v = 2 + u squared, degree 2, give { 2, 0, 1 }.
    /// </summary>
    /// <param name="us">The points' first coordinates.</param>
    /// <param name="vs">The points' second coordinates (same count).</param>
    /// <param name="weights">How much each point counts (above 0).</param>
    /// <param name="degree">0 (a level line), 1 (a straight line) or 2 (a parabola).</param>
    /// <returns>Always three numbers c0, c1, c2 (v = c0 + c1 u + c2 u squared); unused ones are 0. With too few points, a lower degree is used.</returns>
    public static double[] FitPolynomial(IReadOnlyList<double> us, IReadOnlyList<double> vs, IReadOnlyList<double> weights, int degree)
    {
        ArgumentNullException.ThrowIfNull(us);
        ArgumentNullException.ThrowIfNull(vs);
        ArgumentNullException.ThrowIfNull(weights);
        int size = Math.Clamp(degree, 0, 2) + 1;
        while (size > 1 && us.Count < size + 1)
        {
            size--;
        }

        for (; size >= 1; size--)
        {
            double[]? solved = TrySolve(us, vs, weights, size);
            if (solved != null)
            {
                return solved;
            }
        }

        return new double[3];
    }

    // The normal equations (A^T W A) c = A^T W v for 'size' unknowns, solved
    // by Gaussian elimination with the largest pivot. Null when they have no
    // single answer (for example every point at the same u).
    private static double[]? TrySolve(IReadOnlyList<double> us, IReadOnlyList<double> vs, IReadOnlyList<double> weights, int size)
    {
        double[,] matrix = new double[size, size + 1];
        for (int i = 0; i < us.Count; i++)
        {
            double[] powers = { 1, us[i], us[i] * us[i] };
            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    matrix[row, column] += weights[i] * powers[row] * powers[column];
                }

                matrix[row, size] += weights[i] * powers[row] * vs[i];
            }
        }

        // Each unknown's own scale (its diagonal before elimination), to tell
        // "nearly zero" apart for u and u squared, whose sizes differ a lot.
        double[] scale = new double[size];
        for (int i = 0; i < size; i++)
        {
            scale[i] = Math.Abs(matrix[i, i]);
        }

        for (int pivot = 0; pivot < size; pivot++)
        {
            int best = pivot;
            for (int row = pivot + 1; row < size; row++)
            {
                if (Math.Abs(matrix[row, pivot]) > Math.Abs(matrix[best, pivot]))
                {
                    best = row;
                }
            }

            if (!(Math.Abs(matrix[best, pivot]) > 1e-9 * scale[pivot]))
            {
                return null;
            }

            for (int column = 0; column <= size; column++)
            {
                (matrix[pivot, column], matrix[best, column]) = (matrix[best, column], matrix[pivot, column]);
            }

            for (int row = 0; row < size; row++)
            {
                if (row == pivot)
                {
                    continue;
                }

                double factor = matrix[row, pivot] / matrix[pivot, pivot];
                for (int column = pivot; column <= size; column++)
                {
                    matrix[row, column] -= factor * matrix[pivot, column];
                }
            }
        }

        double[] result = new double[3];
        for (int i = 0; i < size; i++)
        {
            result[i] = matrix[i, size] / matrix[i, i];
        }

        return result;
    }
}
