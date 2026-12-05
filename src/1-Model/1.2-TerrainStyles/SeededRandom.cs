// SeededRandom.cs
//
// WHAT: a random number generator that always gives the same numbers for
// the same seed, on every computer.
//
// WHY: a border's recipe stores a seed (design decision 8b); the same seed
// must rebuild the same line forever. System.Random does not promise that
// its sequence stays the same between .NET versions [established: its
// documentation says the algorithm may change], so the styles use this one.
//
// Algorithm: SplitMix64 (G. Steele, D. Lea, C. Flood, "Fast splittable
// pseudorandom number generators", OOPSLA 2014). Only whole-number
// additions, multiplications and bit shifts, which are exact everywhere.
// The same mixing step also serves as a "hash": it turns any whole number
// into a random-looking one (used by SmoothNoise for its lattice).

using System;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>
/// Repeatable random numbers. Example: <c>new SeededRandom(7, 1).NextDouble()</c>
/// gives the same value on every computer and every run.
/// </summary>
public sealed class SeededRandom
{
    // The "golden ratio" step of SplitMix64: 2^64 / 1.618..., odd.
    private const ulong GoldenStep = 0x9E3779B97F4A7C15UL;

    // Changes with every number drawn.
    private ulong state;

    /// <summary>Creates a generator.</summary>
    /// <param name="seed">The recipe's seed.</param>
    /// <param name="stream">
    /// A number that separates independent uses of the same seed (for
    /// example 1 for the coastline, 2 for its fjords), so adding a new use
    /// later does not change the numbers of the old ones.
    /// </param>
    public SeededRandom(int seed, ulong stream)
    {
        state = Mix(unchecked(((ulong)(uint)seed * GoldenStep) ^ Mix(stream + 1)));
    }

    /// <summary>The next random whole number (64 bits).</summary>
    /// <returns>Any 64-bit value, all equally likely.</returns>
    public ulong NextBits()
    {
        state = unchecked(state + GoldenStep);
        return Mix(state);
    }

    /// <summary>A random number from 0 (included) to 1 (excluded).</summary>
    /// <returns>Example: 0.7302...</returns>
    public double NextDouble()
    {
        // Keep the top 53 bits: exactly the precision of a double.
        return (NextBits() >> 11) * (1.0 / 9007199254740992.0);
    }

    /// <summary>A random number between two values.</summary>
    /// <param name="low">Smallest possible value.</param>
    /// <param name="high">Largest value (excluded).</param>
    /// <returns>Example: NextBetween(2, 4) might give 3.17.</returns>
    public double NextBetween(double low, double high)
    {
        return low + ((high - low) * NextDouble());
    }

    /// <summary>A random whole number from 0 to <paramref name="count"/> - 1.</summary>
    /// <param name="count">How many possible values, at least 1.</param>
    /// <returns>Example: NextInt(3) gives 0, 1 or 2.</returns>
    /// <exception cref="ArgumentException">When count is below 1.</exception>
    public int NextInt(int count)
    {
        if (count < 1)
        {
            throw new ArgumentException("The count must be at least 1.", nameof(count));
        }

        return (int)(NextDouble() * count);
    }

    /// <summary>True or false, each half of the time.</summary>
    /// <returns>A random choice.</returns>
    public bool NextBool()
    {
        return NextDouble() < 0.5;
    }

    /// <summary>
    /// Turns a whole number into a random-looking one (the SplitMix64 final
    /// mixing step). The same input always gives the same output.
    /// </summary>
    /// <param name="value">Any 64-bit value.</param>
    /// <returns>A well-mixed 64-bit value.</returns>
    public static ulong Mix(ulong value)
    {
        unchecked
        {
            ulong z = value;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
