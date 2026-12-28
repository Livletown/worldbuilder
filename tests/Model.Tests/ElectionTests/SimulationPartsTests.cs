// SimulationPartsTests.cs
//
// WHAT: checks the parts of the simulation one by one: the draws, the people who
// change and age, the sharing of seats, the second round, the government.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of the parts of the simulation (see the file header).</summary>
public sealed class SimulationPartsTests
{
    /// <summary>The hand-written functions agree with .NET's to at least 12 digits.</summary>
    [Theory]
    [InlineData(-20.5)]
    [InlineData(-0.3)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(13.7)]
    public void Exponentials_and_logarithms_are_right(double x)
    {
        Assert.Equal(1, PlainNumbers.Exp(x) / Math.Exp(x), 12);
        Assert.Equal(x, PlainNumbers.Log(PlainNumbers.Exp(x)), 11);
    }

    /// <summary>
    /// "How many out of n" has the average n*p and the spread sqrt(n*p*(1-p)) of the
    /// binomial law, for each of the three ways it is drawn.
    /// </summary>
    [Theory]
    [InlineData(10, 0.3)]
    [InlineData(1000, 0.004)]
    [InlineData(1000, 0.996)]
    [InlineData(100000, 0.2)]
    public void Draws_of_a_number_out_of_many_follow_the_binomial_law(long n, double chance)
    {
        Luck luck = Luck.For(5, "test");
        const int Draws = 20000;
        double sum = 0;
        double squares = 0;
        for (int i = 0; i < Draws; i++)
        {
            long drawn = luck.Of(n, chance);
            Assert.InRange(drawn, 0, n);
            sum += drawn;
            squares += (double)drawn * drawn;
        }

        double average = sum / Draws;
        double spread = Math.Sqrt((squares / Draws) - (average * average));
        double expectedSpread = Math.Sqrt(n * chance * (1 - chance));
        Assert.InRange(average, (n * chance) - (0.04 * expectedSpread), (n * chance) + (0.04 * expectedSpread));
        Assert.InRange(spread / expectedSpread, 0.96, 1.04);
    }

    /// <summary>Nobody is lost or added when a number is shared.</summary>
    [Fact]
    public void Shares_add_up()
    {
        Luck luck = Luck.For(5, "share");
        long[] shares = new long[4];
        for (long n = 0; n < 2000; n += 7)
        {
            luck.Share(n, new[] { 0.2, 0, 3, 1e-9 }, shares);
            Assert.Equal(n, shares.Sum());
            Assert.Equal(0, shares[1]);
        }

        luck.Share(50, new double[4], shares);
        Assert.Equal(0, shares.Sum());
    }

    /// <summary>The example printed in most books: 100, 80, 30 and 20 thousand votes for 8 seats.</summary>
    [Fact]
    public void Seats_are_shared_as_in_the_books()
    {
        double[] votes = { 100_000, 80_000, 30_000, 20_000 };
        Assert.Equal(new[] { 4, 3, 1, 0 }, SeatShares.ForParties(votes, 8));
        Assert.Equal(new[] { 3, 3, 1, 1 }, SeatShares.ForRegions(votes, 8));
        Assert.Equal(new[] { 0, 0 }, SeatShares.ForParties(new double[2], 8));
    }

    /// <summary>A society of 100,000 groups with one trait of two values.</summary>
    private static Society TwoFaiths(TraitChange change, double pull = 0)
    {
        Trait faith = new Trait("tr-f", "Faith")
        {
            Values = new[] { new TraitValue("a", "Old") { Years = 10 }, new TraitValue("b", "New") { Years = 40 } }, Change = change, Pull = pull,
            Starts = NumberTable.Empty.With("|a", 80).With("|b", 20), Moves = NumberTable.Empty.With("|a|b", 10).With("|b|a", 5),
        };
        return new Society("sy-1", "Test") { People = 100_000, GroupSize = 1, Traits = new[] { faith } };
    }

    /// <summary>One cycle of the matrix: 80,000 lose a tenth, 20,000 lose a twentieth.</summary>
    [Fact]
    public void People_change_by_the_chances_of_the_matrix()
    {
        Society society = TwoFaiths(TraitChange.ByChance);
        Population people = Population.AtStart(society);
        Assert.Equal(new long[] { 80_000, 20_000 }, people.Groups);
        PeopleMoves.Pass(society, people, Luck.For(1, "x"));
        Assert.Equal(100_000, people.Total);
        Assert.InRange(people.Groups[0], 72_600, 73_400);  // 80,000 - 8,000 + 1,000, give or take 4 spreads of 95
    }

    /// <summary>With the crowd, the common value attracts more: 5 % x 2 x 0.8, and the rare one less: 10 % x 2 x 0.2.</summary>
    [Fact]
    public void People_follow_the_crowd()
    {
        Society society = TwoFaiths(TraitChange.ByChance, pull: 100);
        Population people = Population.AtStart(society);
        PeopleMoves.Pass(society, people, Luck.For(1, "x"));
        Assert.InRange(people.Groups[0], 78_000, 78_800);  // 80,000 - 3,200 + 1,600
    }

    /// <summary>In one year a tenth of an age of 10 years moves on, a fortieth of the last one dies, and children replace them.</summary>
    [Fact]
    public void People_grow_older_and_children_replace_the_dead()
    {
        Society society = TwoFaiths(TraitChange.Ages);
        Population people = Population.AtStart(society);
        PeopleAges.Pass(society, people, Luck.For(1, "x"));
        Assert.Equal(100_000, people.Total);
        Assert.InRange(people.Groups[1], 27_100, 27_900);  // 20,000 + 8,000 - 500
    }

    /// <summary>The population follows the growth asked for, up or down, with ages or without.</summary>
    [Theory]
    [InlineData(TraitChange.Ages, 2.0)]
    [InlineData(TraitChange.Ages, -6.0)]
    [InlineData(TraitChange.Never, 2.0)]
    [InlineData(TraitChange.Never, -2.0)]
    public void The_population_grows_as_asked(TraitChange change, double growth)
    {
        Society society = TwoFaiths(change) with { Growth = growth };
        Population people = Population.AtStart(society);
        for (int year = 0; year < 10; year++)
        {
            PeopleAges.Pass(society, people, Luck.For(1, "x", year));
        }

        Assert.Equal(Math.Pow(1 + (growth / 100), 10), people.Total / 100_000.0, 0.01);
    }

    /// <summary>Half of the seats is not a majority; the closest party is asked first.</summary>
    [Fact]
    public void A_government_takes_in_the_closest_party()
    {
        Party[] parties = { new Party("l", "Left"), new Party("c", "Centre"), new Party("r", "Right") };
        NumberTable likes = NumberTable.Empty.With("l|a", 2).With("c|a", 1).With("r|a", -2);
        Society society = TwoFaiths(TraitChange.Never) with { Parties = parties, Leanings = likes };
        Assert.Equal(new[] { 0, 1 }, Coalition.Of(society, new[] { 50, 10, 40 }, new long[] { 5, 1, 4 }));
        Assert.Equal(new[] { 0 }, Coalition.Of(society, new[] { 51, 9, 40 }, new long[] { 5, 1, 4 }));
        Assert.Equal(new[] { 2 }, Coalition.Of(society, new[] { 0, 0, 1 }, new long[] { 5, 1, 4 }));
        Assert.Empty(Coalition.Of(society, new int[3], new long[3]));
    }
}
