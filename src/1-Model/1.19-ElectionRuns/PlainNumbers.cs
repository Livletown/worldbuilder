// PlainNumbers.cs
//
// WHAT: the exponential and the natural logarithm in plain arithmetic.
//
// WHY: repository rule 7. Math.Exp and Math.Log may differ in their last digit
// between Windows and macOS (documented by .NET as platform-dependent); one
// digit could make one group vote otherwise, and a whole history differ. The
// four operations and Math.Sqrt are exact everywhere (IEEE 754).
//
// HOW: both use the powers of 2, which a computer multiplies exactly.
//   exp(x) = 2^k * exp(r), with r between -0.35 and 0.35: Taylor series.
//   log(x) = k * log(2) + log(m), with m near 1: log(m) = 2 * atanh((m-1)/(m+1)).

using System;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Exponential and logarithm, the same on every computer (see the file header).</summary>
internal static class PlainNumbers
{
    private const double LogOfTwo = 0.6931471805599453;

    /// <summary>e to the power x.</summary>
    /// <param name="x">Any number; below -700 gives 0, above 700 is counted as 700.</param>
    /// <returns>The exponential.</returns>
    public static double Exp(double x)
    {
        if (x < -700)
        {
            return 0;
        }

        x = Math.Min(x, 700);
        double k = Math.Round(x / LogOfTwo);
        double r = x - (k * LogOfTwo);
        double term = 1;
        double sum = 1;
        for (int n = 1; n <= 14; n++)
        {
            term = term * r / n;
            sum += term;
        }

        return Math.ScaleB(sum, (int)k);  // times 2 to the power k, exactly
    }

    /// <summary>The natural logarithm.</summary>
    /// <param name="x">A number above 0.</param>
    /// <returns>The logarithm.</returns>
    public static double Log(double x)
    {
        int k = Math.ILogB(x);
        double m = Math.ScaleB(x, -k);  // from 1 to 2
        if (m > 1.4)
        {
            m /= 2;
            k++;
        }

        double t = (m - 1) / (m + 1);
        double square = t * t;
        double power = t;
        double sum = 0;
        for (int n = 1; n <= 25; n += 2)
        {
            sum += power / n;
            power *= square;
        }

        return (2 * sum) + (k * LogOfTwo);
    }
}
