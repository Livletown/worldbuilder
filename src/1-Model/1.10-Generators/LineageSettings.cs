// LineageSettings.cs
//
// WHAT: the numbers that shape a family made by the lineage generator
// (spec 5.2): how many generations, how many children per couple, how long
// people live, at what age they marry, and the shares (in %) of people who
// marry, of children who die young, of children born out of wedlock and of
// adopted children.
//
// THREE NUMBERS ADDED TO THE SPEC'S LIST (inferred, so that elves and
// humans both look right): the fewest and the most years between two
// children, and the mother's age at her last child. Without them a human woman of 70, or an
// elf of 30, could have children.
//
// "DIES YOUNG" means dying before the youngest marriage age (inferred), so
// it follows the people: a human child dies before 16, an elf child
// before 100.
//
// A settings object is never changed: "with" makes a changed copy, and
// Checked() returns a copy whose numbers make sense (minimum below maximum,
// shares from 0 to 100 %), so the generator never has to guess.

using System;

namespace Worldbuilder.Model.Generators;

/// <summary>
/// The numbers of the lineage generator (see the file header).
/// Example: <c>LineageSettings.Medieval with { Generations = 6 }</c>.
/// </summary>
public sealed record LineageSettings
{
    /// <summary>The most generations the generator makes (more would make tens of thousands of people).</summary>
    public const int MostGenerations = 20;

    /// <summary>The settings used before the user picks any: humans in the Middle Ages (inferred numbers).</summary>
    public static LineageSettings Medieval { get; } = new LineageSettings();

    /// <summary>Long-lived people with few children (inferred numbers), offered as a second preset.</summary>
    public static LineageSettings Elves { get; } = new LineageSettings
    {
        Generations = 3,
        ChildrenMin = 1,
        ChildrenMax = 3,
        LifespanMin = 400,
        LifespanMax = 700,
        MarriageAgeMin = 100,
        MarriageAgeMax = 250,
        MarryPercent = 60,
        ChildDeathPercent = 5,
        OutOfWedlockPercent = 2,
        AdoptionPercent = 2,
        YearsBetweenChildrenMin = 10,
        YearsBetweenChildrenMax = 60,
        LastChildAge = 500,
    };

    /// <summary>
    /// People of today in a rich country (inferred numbers): long lives, late
    /// marriages, few children, almost no child deaths. "Out of wedlock" stays
    /// far below today's real share of births outside marriage (above 40 % in
    /// the European Union, Eurostat), because here it means that the other
    /// parent is unknown.
    /// </summary>
    public static LineageSettings Modern { get; } = new LineageSettings
    {
        Generations = 4,
        ChildrenMin = 1,
        ChildrenMax = 3,
        LifespanMin = 60,
        LifespanMax = 95,
        MarriageAgeMin = 22,
        MarriageAgeMax = 38,
        MarryPercent = 70,
        ChildDeathPercent = 1,
        OutOfWedlockPercent = 10,
        AdoptionPercent = 2,
        YearsBetweenChildrenMin = 2,
        YearsBetweenChildrenMax = 5,
        LastChildAge = 42,
    };

    /// <summary>How many generations of descendants (1 = the couple's children and their spouses).</summary>
    public int Generations { get; init; } = 4;

    /// <summary>The fewest children a couple has (fewer when the mother is too old or a parent dies).</summary>
    public int ChildrenMin { get; init; } = 1;

    /// <summary>The most children a couple has.</summary>
    public int ChildrenMax { get; init; } = 5;

    /// <summary>The shortest life, in years, of a person who does not die young.</summary>
    public int LifespanMin { get; init; } = 40;

    /// <summary>The longest life, in years.</summary>
    public int LifespanMax { get; init; } = 75;

    /// <summary>The youngest marriage age, in years (also the end of childhood).</summary>
    public int MarriageAgeMin { get; init; } = 16;

    /// <summary>The oldest first-marriage age, in years.</summary>
    public int MarriageAgeMax { get; init; } = 30;

    /// <summary>How many of the grown-up children marry, in % (0 to 100).</summary>
    public int MarryPercent { get; init; } = 80;

    /// <summary>How many children die young (before the youngest marriage age), in %.</summary>
    public int ChildDeathPercent { get; init; } = 25;

    /// <summary>How many children are born out of wedlock, in % (the other parent is not made).</summary>
    public int OutOfWedlockPercent { get; init; } = 5;

    /// <summary>How many children are adopted, in % (the couple are their adoptive parents).</summary>
    public int AdoptionPercent { get; init; } = 3;

    /// <summary>The fewest years between two children of a couple (also between the wedding and the first child).</summary>
    public int YearsBetweenChildrenMin { get; init; } = 1;

    /// <summary>The most years between two children.</summary>
    public int YearsBetweenChildrenMax { get; init; } = 3;

    /// <summary>The oldest age at which a mother has a child, in years.</summary>
    public int LastChildAge { get; init; } = 45;

    /// <summary>
    /// A copy whose numbers make sense: every number at least 0 (lifespan at
    /// least 1, generations from 1 to 20), every share from 0 to 100, every
    /// maximum at least its minimum, the last child's age at least the
    /// youngest marriage age.
    /// </summary>
    /// <returns>The checked copy. Example: children 4 to 2 becomes 4 to 4.</returns>
    public LineageSettings Checked()
    {
        int lifeMin = Math.Max(1, LifespanMin);
        int marriageMin = Math.Max(0, MarriageAgeMin);
        int childrenMin = Math.Max(0, ChildrenMin);
        int gapMin = Math.Max(0, YearsBetweenChildrenMin);
        return this with
        {
            Generations = Math.Clamp(Generations, 1, MostGenerations),
            ChildrenMin = childrenMin,
            ChildrenMax = Math.Max(childrenMin, ChildrenMax),
            LifespanMin = lifeMin,
            LifespanMax = Math.Max(lifeMin, LifespanMax),
            MarriageAgeMin = marriageMin,
            MarriageAgeMax = Math.Max(marriageMin, MarriageAgeMax),
            MarryPercent = Math.Clamp(MarryPercent, 0, 100),
            ChildDeathPercent = Math.Clamp(ChildDeathPercent, 0, 100),
            OutOfWedlockPercent = Math.Clamp(OutOfWedlockPercent, 0, 100),
            AdoptionPercent = Math.Clamp(AdoptionPercent, 0, 100),
            YearsBetweenChildrenMin = gapMin,
            YearsBetweenChildrenMax = Math.Max(gapMin, YearsBetweenChildrenMax),
            LastChildAge = Math.Max(marriageMin, LastChildAge),
        };
    }
}
