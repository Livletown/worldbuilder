// SeededRandomTests.cs
//
// WHAT: the repeatable random numbers (subset 1.10): the first numbers of
// seed 0 are those of the SplitMix64 reference version (so the algorithm
// is the published one, and stays the same in every future version), the
// same seed gives the same numbers, and the helpers stay in their ranges.

using System.Collections.Generic;
using Worldbuilder.Model.Generators;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class SeededRandomTests
{
    [Fact]
    public void Seed_zero_gives_the_reference_numbers_of_SplitMix64()
    {
        // Outputs of Vigna's splitmix64.c started with x = 0.
        SeededRandom random = new SeededRandom(0);
        Assert.Equal(0xE220A8397B1DCDAFUL, random.NextBits());
        Assert.Equal(0x6E789E6AA1B965F4UL, random.NextBits());
        Assert.Equal(0x06C45D188009454FUL, random.NextBits());
    }

    [Fact]
    public void The_same_seed_gives_the_same_numbers_and_another_seed_others()
    {
        List<int> first = Draw(new SeededRandom(1234), 50);
        Assert.Equal(first, Draw(new SeededRandom(1234), 50));
        Assert.NotEqual(first, Draw(new SeededRandom(1235), 50));

        // A negative seed is a seed like any other.
        Assert.Equal(Draw(new SeededRandom(-7), 10), Draw(new SeededRandom(-7), 10));
        Assert.Equal(-7, new SeededRandom(-7).Seed);
    }

    [Fact]
    public void Numbers_stay_in_their_ranges_and_every_value_comes_up()
    {
        SeededRandom random = new SeededRandom(99);
        HashSet<int> seen = new HashSet<int>();
        for (int i = 0; i < 1000; i++)
        {
            int die = random.NextBelow(6);
            Assert.InRange(die, 0, 5);
            seen.Add(die);
            Assert.InRange(random.Between(2, 4), 2, 4);
        }

        Assert.Equal(6, seen.Count);
        Assert.Equal(5, random.Between(5, 5));
        Assert.Equal(5, random.Between(5, 1));  // a wrong range gives its minimum
        Assert.Equal(0, random.NextBelow(1));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => random.NextBelow(0));
    }

    [Fact]
    public void A_chance_of_0_never_happens_and_of_100_always()
    {
        SeededRandom random = new SeededRandom(5);
        int hits = 0;
        for (int i = 0; i < 1000; i++)
        {
            Assert.False(random.Chance(0));
            Assert.True(random.Chance(100));
            hits += random.Chance(30) ? 1 : 0;
        }

        Assert.InRange(hits, 230, 370);  // about 300 of 1,000
    }

    private static List<int> Draw(SeededRandom random, int count)
    {
        List<int> numbers = new List<int>();
        for (int i = 0; i < count; i++)
        {
            numbers.Add(random.NextBelow(1000));
        }

        return numbers;
    }
}
