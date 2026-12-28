// AmericanStates.cs
//
// WHAT: the two models of the United States, with all their states: in 1852, when
// enslaved people had no voice, and today. See HistoricalModel.cs.
//
// WHY EACH STATE BY NAME: a president is won state by state, so three or four large
// regions would not show it. The numbers are the electors of the elections of 1852
// and 2024; the people of a state are counted from them (two electors stand for its
// senators, the others follow its people). The likings are rough estimates.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models of the United States (see the file header).</summary>
internal static class AmericanStates
{
    private const int Senators = 2;

    private static readonly (string Name, int Electors)[] In1852 =
    {
        ("Alabama", 9), ("Arkansas", 4), ("California", 4), ("Connecticut", 6), ("Delaware", 3), ("Florida", 3), ("Georgia", 10), ("Illinois", 11), ("Indiana", 13), ("Iowa", 4), ("Kentucky", 12),
        ("Louisiana", 6), ("Maine", 8), ("Maryland", 8), ("Massachusetts", 13), ("Michigan", 6), ("Mississippi", 7), ("Missouri", 9), ("New Hampshire", 5), ("New Jersey", 7), ("New York", 35),
        ("North Carolina", 10), ("Ohio", 23), ("Pennsylvania", 27), ("Rhode Island", 4), ("South Carolina", 8), ("Tennessee", 12), ("Texas", 4), ("Vermont", 5), ("Virginia", 15), ("Wisconsin", 5),
    };

    private static readonly (string Name, int Electors)[] In2024 =
    {
        ("Alabama", 9), ("Alaska", 3), ("Arizona", 11), ("Arkansas", 6), ("California", 54), ("Colorado", 10), ("Connecticut", 7), ("Delaware", 3), ("Florida", 30), ("Georgia", 16), ("Hawaii", 4), ("Idaho", 4), ("Illinois", 19),
        ("Indiana", 11), ("Iowa", 6), ("Kansas", 6), ("Kentucky", 8), ("Louisiana", 8), ("Maine", 4), ("Maryland", 10), ("Massachusetts", 11), ("Michigan", 15), ("Minnesota", 10), ("Mississippi", 6), ("Missouri", 10),
        ("Montana", 4), ("Nebraska", 5), ("Nevada", 6), ("New Hampshire", 4), ("New Jersey", 14), ("New Mexico", 5), ("New York", 28), ("North Carolina", 16), ("North Dakota", 3), ("Ohio", 17), ("Oklahoma", 7), ("Oregon", 8),
        ("Pennsylvania", 19), ("Rhode Island", 4), ("South Carolina", 9), ("South Dakota", 3), ("Tennessee", 11), ("Texas", 40), ("Utah", 6), ("Vermont", 3), ("Virginia", 13), ("Washington", 12), ("West Virginia", 4), ("Wisconsin", 10), ("Wyoming", 3),
    };

    private static readonly string[] Democratic = { "California", "Colorado", "Connecticut", "Delaware", "Hawaii", "Illinois", "Maine", "Maryland", "Massachusetts", "New Jersey", "New Mexico", "New York", "Oregon", "Rhode Island", "Vermont", "Virginia", "Washington" };

    private static readonly string[] Republican =
    {
        "Alabama", "Alaska", "Arkansas", "Florida", "Idaho", "Indiana", "Iowa", "Kansas", "Kentucky", "Louisiana", "Mississippi", "Missouri", "Montana", "Nebraska", "North Dakota", "Ohio", "Oklahoma", "South Carolina", "South Dakota", "Tennessee",
        "Texas", "Utah", "West Virginia", "Wyoming",
    };

    /// <summary>The United States in 1852.</summary>
    /// <returns>The model.</returns>
    public static HistoricalModel UnitedStates1852()
    {
        ModelCondition[] whiteMen = { Only(TraitRole.Status, "White"), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("usa-1852", "United States, 1852", HistoricalEra.Nineteenth, HistoricalPlace.Americas, 1852, "around 1850")
        {
            Summary = "White men elected the president state by state. The enslaved, 14 people in 100, had no vote, yet three fifths of them were counted when each state received its electors, which strengthened the South.",
            Simplified = "A few northern states let free Black men vote; here, none. The senators were chosen by the parliament of each state, and so were the electors of South Carolina; here, by the voters. The enslaved are spread over all the states, while they lived in the South.",
            ReadMore = Page("1852_United_States_presidential_election"),
            People = 23_200_000, Turnout = 70, Swings = 2,
            Traits = new[] { States(In1852), Trait(TraitRole.Status, "Status", ("White", 84.3), ("Free Black", 1.9), ("Enslaved", 13.8)), Sexes(), Ages(21, 25, 30, 35, 60) },
            Parties = new[]
            {
                Party("Free Soil", 2, (Everybody, -1.5), ("Massachusetts", 1), ("Vermont", 1), ("Wisconsin", 1), ("South Carolina", -3), ("Georgia", -3), ("Alabama", -3)), Party("Whigs", 3, ("Massachusetts", 0.5), ("Vermont", 0.5), ("Kentucky", 0.5), ("Tennessee", 0.5)),
                Party("Democrats", 0, (Everybody, 0.5), ("Texas", 1), ("South Carolina", 1), ("Alabama", 0.5), ("New Hampshire", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("President", VotingSystem.Electors, 1, 4) { SeatsBy = TraitRole.Region, Electors = 296, ForEach = Senators, VotingAge = 21, SittingAge = 35, Governs = true, Voters = whiteMen, Franchise = Franchise.ByBirth },
                Senate() with { VotingAge = 21, SittingAge = 30, Voters = whiteMen, Franchise = Franchise.ByBirth },
                new ModelOffice("House of Representatives", VotingSystem.DistrictsOneRound, 234, 2) { VotingAge = 21, SittingAge = 25, Voters = whiteMen, Franchise = Franchise.ByBirth },
            },
        };
    }

    /// <summary>The United States today.</summary>
    /// <returns>The model.</returns>
    public static HistoricalModel UnitedStates()
    {
        return new HistoricalModel("usa-today", "United States", HistoricalEra.Today, HistoricalPlace.Americas, 2000, "since 1913")
        {
            Summary = "Whoever comes first in a state takes all its electors, so the president can be elected with fewer votes than the other. In the Senate, elected by the people since 1913, each state has two seats, and a third of them is renewed every two years.",
            Simplified = "Maine and Nebraska share their electors by district, and Washington, D.C. has three: both are left out, so there are 535 electors here instead of 538.",
            ReadMore = Page("United_States_Electoral_College"),
            People = 335_000_000, Turnout = 62, Swings = 1, Institutes = 5,
            Traits = new[]
            {
                States(In2024), Trait(TraitRole.Origin, "Origin", ("White", 59), ("Hispanic", 19), ("Black", 13), ("Asian and others", 9)), AgesToday(18, 25, 30, 35, 65),
            },
            Parties = new[]
            {
                Party("Democrats", 0, Likings(Democratic, ("Black", 1.5), ("Hispanic", 0.5), ("18 to 24", 0.5), ("25 to 29", 0.5), ("30 to 34", 0.5))), Party("Republicans", 1, Likings(Republican, ("White", 0.5), ("65 and over", 0.5))),
            },
            Offices = new[]
            {
                new ModelOffice("President", VotingSystem.Electors, 1, 4) { SeatsBy = TraitRole.Region, Electors = 535, ForEach = Senators, VotingAge = 18, SittingAge = 35, Governs = true },
                Senate() with { VotingAge = 18, SittingAge = 30 },
                new ModelOffice("House of Representatives", VotingSystem.DistrictsOneRound, 435, 2) { VotingAge = 18, SittingAge = 25 },
            },
        };
    }

    private static ModelOffice Senate()
    {
        return new ModelOffice("Senate", VotingSystem.RegionsFirst, 0, 2) { SeatsEach = Senators, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, Parts = 3 };
    }

    private static ModelTrait States((string Name, int Electors)[] states)
    {
        return new ModelTrait(TraitRole.Region, "State", Array.ConvertAll(states, state => new ModelValue(state.Name, state.Electors - Senators)));
    }

    // The likings of a party: half a point in the states it usually wins, and those given.
    private static (string Value, double Points)[] Likings(string[] states, params (string Value, double Points)[] others)
    {
        List<(string Value, double Points)> likings = new List<(string Value, double Points)>(others);
        foreach (string state in states)
        {
            likings.Add((state, 0.5));
        }

        return likings.ToArray();
    }
}
