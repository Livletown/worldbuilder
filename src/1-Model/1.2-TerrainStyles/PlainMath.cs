// PlainMath.cs
//
// WHAT: the few mathematical functions the terrain styles need (sine,
// cosine, smooth steps), written with + - * / only.
//
// WHY: CLAUDE.md rule 7 and design document section 4: a border generated
// from the same recipe must be identical on Windows and on macOS. Basic
// arithmetic (+ - * /) and the square root are defined exactly by the IEEE 754
// standard, so every computer gives the same bits [established]. The
// library functions Math.Sin and Math.Cos are NOT required to be exact, and
// their last digits can differ between operating systems and processors
// [established: .NET documents them as platform-dependent]. A difference in
// the last digit of one angle could grow into a visibly different fjord, so
// the styles use these hand-written versions instead.
//
// Sine: Taylor series around 0 (any calculus textbook), after bringing the
// angle into [-pi/2, pi/2], where 9 terms are accurate to about 1e-11.

using System;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Sine, cosine and smooth steps in plain arithmetic (see the file header).</summary>
public static class PlainMath
{
    /// <summary>The number pi, written out so no library constant is involved.</summary>
    public const double Pi = 3.141592653589793;

    /// <summary>Sine of an angle in radians, accurate to about 1e-11.</summary>
    /// <param name="angle">Any angle in radians (best between -1000 and 1000).</param>
    /// <returns>A value from -1 to 1. Example: Sine(Pi / 2) is 1.</returns>
    public static double Sine(double angle)
    {
        // Bring the angle into [-pi, pi] by removing whole turns.
        // Math.Round is an exact operation (it only drops digits).
        double turns = Math.Round(angle / (2 * Pi));
        double x = angle - (turns * 2 * Pi);

        // Fold [pi/2, pi] onto [0, pi/2] (and the same below 0):
        // sin(pi - x) = sin(x).
        if (x > Pi / 2)
        {
            x = Pi - x;
        }
        else if (x < -Pi / 2)
        {
            x = -Pi - x;
        }

        // Taylor series: x - x^3/3! + x^5/5! - ... up to x^17/17!.
        double square = x * x;
        double term = x;
        double sum = x;
        for (int n = 1; n <= 8; n++)
        {
            term = -term * square / ((2 * n) * ((2 * n) + 1));
            sum += term;
        }

        return sum;
    }

    /// <summary>Cosine of an angle in radians: cos(a) = sin(a + pi/2).</summary>
    /// <param name="angle">Any angle in radians.</param>
    /// <returns>A value from -1 to 1. Example: Cosine(0) is 1.</returns>
    public static double Cosine(double angle)
    {
        return Sine(angle + (Pi / 2));
    }

    /// <summary>
    /// A smooth "S" from 0 to 1: 0 below <paramref name="from"/>, 1 above
    /// <paramref name="to"/>, and a gentle curve between (3t^2 - 2t^3).
    /// </summary>
    /// <param name="from">Where the curve starts rising.</param>
    /// <param name="to">Where it reaches 1; must differ from <paramref name="from"/>.</param>
    /// <param name="x">The input.</param>
    /// <returns>A value from 0 to 1. Example: SmoothStep(0, 1, 0.5) is 0.5.</returns>
    public static double SmoothStep(double from, double to, double x)
    {
        double t = Clamp((x - from) / (to - from), 0, 1);
        return t * t * (3 - (2 * t));
    }

    /// <summary>Keeps a value inside a range.</summary>
    /// <param name="value">The value.</param>
    /// <param name="low">Smallest allowed value.</param>
    /// <param name="high">Largest allowed value (not below <paramref name="low"/>).</param>
    /// <returns>low if value is below it, high if above, else value.</returns>
    public static double Clamp(double value, double low, double high)
    {
        if (value < low)
        {
            return low;
        }

        if (value > high)
        {
            return high;
        }

        return value;
    }

    /// <summary>
    /// A rounded hill of height 1 at x = 0 that falls to 0 at x = -1 and x = 1:
    /// (1 - x^2)^2. Outside [-1, 1] it is 0.
    /// </summary>
    /// <param name="x">Position relative to the hill's centre, in hill half-widths.</param>
    /// <returns>A value from 0 to 1. Example: Hill(0) is 1, Hill(0.5) is 0.5625.</returns>
    public static double Hill(double x)
    {
        if (x <= -1 || x >= 1)
        {
            return 0;
        }

        double inside = 1 - (x * x);
        return inside * inside;
    }
}
