// SeededRandom.cs
//
// WHAT: a small random number generator that gives the SAME numbers for the
// same starting number (the "seed") on every computer and in every future
// version of the app.
//
// WHY NOT .NET's Random: Microsoft documents that the algorithm behind
// System.Random may change between .NET versions (established), so a seed
// written down today could make a different family tomorrow. The lineage
// generator (spec 5.2) promises "the same seed and settings remake the
// exact same family", so the app keeps its own generator, in plain integer
// arithmetic (repository rule 7: identical results on Windows and macOS).
//
// THE ALGORITHM: SplitMix64, by Guy Steele, Doug Lea and Christine Flood
// ("Fast splittable pseudorandom number generators", OOPSLA 2014); the
// constants are those of Sebastiano Vigna's reference version
// (https://prng.di.unimi.it/splitmix64.c). It adds a fixed odd number to
// a 64-bit counter and scrambles the result with shifts and
// multiplications. It is not meant for secrets (passwords), only for
// games and simulations, which is our case.

namespace Worldbuilder.Model.Generators;

/// <summary>
/// Repeatable random numbers (see the file header).
/// Example: <c>SeededRandom random = new SeededRandom(42); int die = random.NextBelow(6) + 1;</c>.
/// </summary>
public sealed class SeededRandom
{
    // The counter that moves on at every number; it starts at the seed.
    private ulong state;

    /// <summary>Starts the generator at a seed.</summary>
    /// <param name="seed">Any whole number; the same seed always gives the same numbers.</param>
    public SeededRandom(long seed)
    {
        Seed = seed;

        // "unchecked": a negative seed simply becomes a large positive one,
        // with the same 64 bits, instead of being an error.
        state = unchecked((ulong)seed);
    }

    /// <summary>The seed this generator started from.</summary>
    public long Seed { get; }

    /// <summary>The next number, from 0 to 2^64 - 1 (all 64 bits random).</summary>
    /// <returns>The number.</returns>
    public ulong NextBits()
    {
        // "unchecked": these calculations are MEANT to wrap around at 2^64.
        unchecked
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>A whole number from 0 to count - 1, each equally likely.</summary>
    /// <param name="count">How many possible numbers (1 or more).</param>
    /// <returns>The number. Example: NextBelow(6) gives 0 to 5.</returns>
    /// <exception cref="System.ArgumentOutOfRangeException">When count is 0 or less.</exception>
    public int NextBelow(int count)
    {
        System.ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        // Taking "bits % count" alone would favour small numbers slightly,
        // because 2^64 is not a multiple of count. So numbers at the very
        // top (the incomplete last round) are thrown away and drawn again
        // ("rejection sampling"); it happens very rarely.
        ulong range = (ulong)count;
        ulong limit = ulong.MaxValue - (ulong.MaxValue % range);
        ulong bits = NextBits();
        while (bits >= limit)
        {
            bits = NextBits();
        }

        return (int)(bits % range);
    }

    /// <summary>A whole number from min to max, both included.</summary>
    /// <param name="min">The smallest possible number.</param>
    /// <param name="max">The largest possible number (when smaller than min, min is returned).</param>
    /// <returns>The number. Example: Between(2, 4) gives 2, 3 or 4.</returns>
    public int Between(int min, int max)
    {
        if (max <= min)
        {
            return min;
        }

        return min + NextBelow(max - min + 1);
    }

    /// <summary>True with the given chance, in percent.</summary>
    /// <param name="percent">From 0 (never) to 100 (always).</param>
    /// <returns>True in about percent cases out of 100.</returns>
    public bool Chance(int percent)
    {
        return NextBelow(100) < percent;
    }
}
