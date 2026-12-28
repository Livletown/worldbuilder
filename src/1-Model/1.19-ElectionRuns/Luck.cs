// Luck.cs
//
// WHAT: the draws the simulation needs, made from the repeatable random
// numbers of 1.10: a fraction, a number of the bell curve, "how many out of n",
// and "share n between several".
//
// WHY "HOW MANY OUT OF N" INSTEAD OF N DRAWS: if each of 40,000 groups has a
// chance of 3 % to change religion, drawing 40,000 times gives a number near
// 1,200. The binomial law gives that number in one draw, with the same
// chances. This is what lets millions of people be simulated at once.
//
// HOW (Of): few groups: they are really drawn one by one. Few successes
// expected: the chances of 0, 1, 2... successes are added up until they pass a
// random fraction (inversion; Luc Devroye, "Non-Uniform Random Variate
// Generation", 1986, chapter X). Otherwise the bell curve, rounded, is close
// enough (at least 12 successes and 12 failures expected).

using System;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Repeatable draws for the simulation (see the file header).</summary>
internal sealed class Luck
{
    private readonly SeededRandom random;

    private Luck(long seed)
    {
        random = new SeededRandom(seed);
    }

    /// <summary>
    /// A stream of draws of its own for one purpose, so that one more draw
    /// elsewhere changes nothing here.
    /// Example: <c>Luck.For(society.Seed, "polls", 12)</c> for the polls of cycle 12.
    /// </summary>
    /// <param name="seed">The society's seed.</param>
    /// <param name="purpose">A word.</param>
    /// <param name="numbers">What else tells the stream apart: the cycle, the district...</param>
    /// <returns>The stream.</returns>
    public static Luck For(long seed, string purpose, params int[] numbers)
    {
        return From(SeedFor(seed, purpose), numbers);
    }

    /// <summary>The first half of <see cref="For"/>: worked out once when many streams have the same purpose.</summary>
    /// <param name="seed">The society's seed.</param>
    /// <param name="purpose">A word.</param>
    /// <returns>The number to give to <see cref="From"/>.</returns>
    public static long SeedFor(long seed, string purpose)
    {
        // Each letter is stirred in by the generator itself.
        long mixed = seed;
        foreach (char letter in purpose)
        {
            mixed = unchecked((long)new SeededRandom(mixed ^ letter).NextBits());
        }

        return mixed;
    }

    /// <summary>The second half of <see cref="For"/>.</summary>
    /// <param name="purposeSeed">What <see cref="SeedFor"/> gave.</param>
    /// <param name="numbers">What tells the stream apart.</param>
    /// <returns>The stream.</returns>
    public static Luck From(long purposeSeed, params int[] numbers)
    {
        long mixed = purposeSeed;
        foreach (int number in numbers)
        {
            mixed = unchecked((long)new SeededRandom(mixed ^ number).NextBits());
        }

        return new Luck(mixed);
    }

    /// <summary>A number from 0 (included) to 1 (excluded).</summary>
    /// <returns>The number.</returns>
    public double Fraction()
    {
        return (random.NextBits() >> 11) * (1.0 / 9007199254740992.0);  // 53 random bits, divided by 2 to the power 53
    }

    /// <summary>A whole number from 0 to count - 1.</summary>
    /// <param name="count">1 or more.</param>
    /// <returns>The number.</returns>
    public int Below(int count)
    {
        return random.NextBelow(count);
    }

    /// <summary>A number of the bell curve: 0 on average, two times out of three between -1 and 1.</summary>
    /// <returns>The number (polar method of George Marsaglia, 1964).</returns>
    public double Bell()
    {
        while (true)
        {
            double x = (2 * Fraction()) - 1;
            double y = (2 * Fraction()) - 1;
            double square = (x * x) + (y * y);
            if (square > 0 && square < 1)
            {
                return x * Math.Sqrt(-2 * PlainNumbers.Log(square) / square);
            }
        }
    }

    /// <summary>How many of n succeed when each has the same chance.</summary>
    /// <param name="n">How many try (0 or more).</param>
    /// <param name="chance">From 0 to 1.</param>
    /// <returns>From 0 to n.</returns>
    public long Of(long n, double chance)
    {
        if (n <= 0 || chance <= 0)
        {
            return 0;
        }

        if (chance >= 1)
        {
            return n;
        }

        if (chance > 0.5)
        {
            return n - Of(n, 1 - chance);  // counts the failures: always the smaller number
        }

        if (n <= 20)
        {
            long successes = 0;
            for (long i = 0; i < n; i++)
            {
                successes += Fraction() < chance ? 1 : 0;
            }

            return successes;
        }

        double expected = n * chance;
        return expected < 12 ? FewOf(n, chance) : ManyOf(n, chance, expected);
    }

    /// <summary>Rounds a number up or down by luck, so that it is right on average.</summary>
    /// <param name="number">0 or more, for example 2.3.</param>
    /// <returns>2 seven times out of ten, else 3.</returns>
    public long Round(double number)
    {
        double whole = Math.Floor(number);
        return (long)whole + (Fraction() < number - whole ? 1 : 0);
    }

    /// <summary>Shares n between several, each with its weight.</summary>
    /// <param name="n">How many to share.</param>
    /// <param name="weights">The weights, 0 or more.</param>
    /// <param name="shares">Receives the shares, which add up to n (all 0 when every weight is 0).</param>
    public void Share(long n, ReadOnlySpan<double> weights, Span<long> shares)
    {
        double left = 0;
        int last = -1;  // the last weight above 0 takes what remains, whatever the rounding of the others
        for (int i = 0; i < weights.Length; i++)
        {
            shares[i] = 0;
            left += weights[i];
            last = weights[i] > 0 ? i : last;
        }

        for (int i = 0; i <= last && n > 0; i++)
        {
            shares[i] = i == last ? n : Of(n, weights[i] / left);
            n -= shares[i];
            left -= weights[i];
        }
    }

    private long FewOf(long n, double chance)
    {
        double probability = PlainNumbers.Exp(n * PlainNumbers.Log(1 - chance));  // of no success at all
        double odds = chance / (1 - chance);
        double fraction = Fraction();
        long successes = 0;
        while (fraction >= probability && successes < n)
        {
            fraction -= probability;
            successes++;
            probability *= odds * (n - successes + 1) / successes;
            if (probability < 1e-18)
            {
                break;  // so rare that rounding errors would decide
            }
        }

        return successes;
    }

    private long ManyOf(long n, double chance, double expected)
    {
        double spread = Math.Sqrt(expected * (1 - chance));
        double drawn = Math.Round(expected + (spread * Bell()));
        return (long)Math.Clamp(drawn, 0, n);
    }
}
