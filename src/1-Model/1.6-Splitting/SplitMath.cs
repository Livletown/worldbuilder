// SplitMath.cs
//
// WHAT: the two pieces of maths the splitter needs beyond + - * / and the
// square root: e to the power x (Exp), and a random number with a bell
// curve (Gauss).
//
// WHY NOT Math.Exp: rule 7 of CLAUDE.md asks for plain arithmetic, so the
// same settings give the same split on Windows and macOS. Math.Exp may
// differ in its last digit between computers (it comes from the operating
// system's maths library); + - * / and Math.Sqrt never do (IEEE 754 fixes
// their result exactly). Sine and cosine are in PlainMath (subset 1.2).

using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Plain-arithmetic exponential and bell-curve random numbers (see the file header).</summary>
public static class SplitMath
{
    /// <summary>e to the power x, accurate to about 1e-13 (relative).</summary>
    /// <param name="x">Any number; it is limited to -60 to 60 (e^60 is about 1e26, far more than the splitter uses).</param>
    /// <returns>A positive number. Example: Exp(0) is 1, Exp(1) is 2.718281828...</returns>
    public static double Exp(double x)
    {
        x = PlainMath.Clamp(x, -60, 60);

        // Halve x until it is small, because the series below is accurate
        // only near 0. Then e^x = (e^(x / 2^k))^(2^k): square k times.
        int halvings = 0;
        while (x > 0.25 || x < -0.25)
        {
            x /= 2;
            halvings++;
        }

        // Taylor series: 1 + x + x^2/2! + x^3/3! + ... (14 terms is plenty for |x| <= 0.25).
        double term = 1;
        double sum = 1;
        for (int n = 1; n <= 14; n++)
        {
            term = term * x / n;
            sum += term;
        }

        for (int k = 0; k < halvings; k++)
        {
            sum *= sum;
        }

        return sum;
    }

    /// <summary>
    /// A random number with (nearly) a bell-curve spread: average 0,
    /// standard deviation 1, never beyond -6 and 6.
    /// </summary>
    /// <param name="random">The random numbers to use.</param>
    /// <returns>Example: -0.31...</returns>
    public static double Gauss(SeededRandom random)
    {
        // The sum of 12 uniform numbers from 0 to 1, minus 6, has average 0
        // and standard deviation 1, and its spread is very close to a bell
        // curve (Irwin-Hall distribution; central limit theorem). It needs
        // no logarithm or cosine, so it stays plain arithmetic.
        double sum = 0;
        for (int i = 0; i < 12; i++)
        {
            sum += random.NextDouble();
        }

        return sum - 6;
    }
}
