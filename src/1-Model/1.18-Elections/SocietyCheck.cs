// SocietyCheck.cs
//
// WHAT: why a society cannot be simulated yet, in words for the user, or an
// empty list when it can.
//
// WHY SUCH LIMITS: the simulation goes through every kind of person at every
// cycle. 20,000 kinds and 2,000 cycles already mean waiting; more would freeze
// the results for minutes. Many traits are no problem, though: above 20,000
// kinds, the simulation follows 20,000 rows of people (subset 1.19, FollowedPeople.cs).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Says what is missing or wrong in a society (see the file header).</summary>
public static class SocietyCheck
{
    /// <summary>The most kinds of people counted one by one (all the values of a trait with all those of the others); above it, people are followed.</summary>
    public const int MostKinds = 20_000;

    /// <summary>The most cycles of one simulation.</summary>
    public const int MostCycles = 2_000;

    /// <summary>The most groups the people can be cut into.</summary>
    public const double MostGroups = 1_000_000_000;

    /// <summary>What prevents the simulation.</summary>
    /// <param name="society">The society.</param>
    /// <returns>The problems, the most important first; empty when it can run.</returns>
    public static List<string> Problems(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<string> problems = new List<string>();
        if (society.Parties.Count == 0)
        {
            problems.Add("There is no party to vote for yet: add one in Parties.");
        }

        if (society.Elections.Count == 0)
        {
            problems.Add("There is no election yet: add one in Elections.");
        }

        AddTimeProblems(society, problems);
        AddPeopleProblems(society, problems);
        return problems;
    }

    /// <summary>How many cycles go from the start to the end.</summary>
    /// <param name="society">The society.</param>
    /// <returns>The number, 0 when the years are wrong.</returns>
    public static int Cycles(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        double cycles = Math.Floor(((society.End - society.Start) / society.CycleYears) + 0.000001);  // 0.000001: 1 / 0.1 must give 10, not 9
        return cycles > 0 && cycles < int.MaxValue ? (int)cycles : 0;
    }

    /// <summary>How many kinds of people there are: each value of each trait with those of the others.</summary>
    /// <param name="society">The society.</param>
    /// <returns>The number; traits without a value do not count.</returns>
    public static double Kinds(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        double kinds = 1;
        foreach (Trait trait in society.Traits)
        {
            kinds *= Math.Max(1, trait.Values.Count);
        }

        return kinds;
    }

    // The people at the end of a growing country; infinity when no number can hold them.
    private static double MostPeopleReached(Society society)
    {
        double people = society.People;
        SettingsInTime settings = new SettingsInTime(society);
        for (int cycle = 0; cycle < Math.Min(Cycles(society), MostCycles); cycle++)
        {
            double growth = settings.NumberAt(SettingKeys.Growth, society.Start + ((cycle + 1) * society.CycleYears));
            people *= 1 + (Math.Max(0, growth) / 100 * Math.Max(0, society.CycleYears));
        }

        return people;
    }

    private static void AddTimeProblems(Society society, List<string> problems)
    {
        if (society.CycleYears <= 0)
        {
            problems.Add("A cycle must last longer than 0 years.");
        }
        else if (society.End <= society.Start)
        {
            problems.Add("The last year must come after the first one.");
        }
        else if (Cycles(society) > MostCycles)
        {
            problems.Add("That is more than " + MostCycles + " cycles: make each cycle longer, or the history shorter.");
        }
    }

    private static void AddPeopleProblems(Society society, List<string> problems)
    {
        if (society.GroupSize <= 0 || society.People < society.GroupSize)
        {
            problems.Add("There must be at least one group of people: make the groups smaller, or the country larger.");
        }
        else if (society.People / society.GroupSize > MostGroups)
        {
            problems.Add("There are too many groups: make each group larger.");
        }
        else if (MostPeopleReached(society) / society.GroupSize > MostGroups)
        {
            problems.Add("With this growth, there would be far too many people before the last year: lower the growth, or make the history shorter.");
        }

        if (new List<Trait>(society.Traits).FindAll(trait => trait.Change == TraitChange.Ages).Count > 1)
        {
            problems.Add("Only one trait can be an age: change the others in People.");
        }
    }
}
