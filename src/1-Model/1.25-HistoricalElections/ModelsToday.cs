// ModelsToday.cs
//
// WHAT: the models in use today (see HistoricalModel.cs). The rules follow the pages
// named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models in use today (see the file header).</summary>
internal static class ModelsToday
{
    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { AmericanStates.UnitedStates(), UnitedKingdom(), FifthRepublic(), Germany(), Australia(), India(), Israel(), Brazil(), SouthAfrica(), EuropeanParliament() };
    }

    private static HistoricalModel UnitedKingdom()
    {
        return new HistoricalModel("united-kingdom", "United Kingdom", HistoricalEra.Today, HistoricalPlace.Europe, 2000, "since 1969")
        {
            Summary = "Everybody votes from the age of 18 since 1969. 650 districts, one round, the first one wins: often a clear majority of the seats with much less than half of the votes. Parties strong in one region gain, those spread everywhere lose.",
            Simplified = "The House of Lords and the king are not elected. One had to be 21 to be elected until 2006, as here; since then, 18.",
            ReadMore = Page("House_of_Commons_of_the_United_Kingdom"),
            People = 68_000_000, Turnout = 65, Swings = 3, Institutes = 4,
            Traits = new[] { Trait(TraitRole.Region, "Region", ("South of England", 47), ("Midlands", 16), ("North of England", 21), ("Scotland", 8), ("Wales", 5), ("Northern Ireland", 3)), Trait(TraitRole.Wealth, "Work", ("Workers", 45), ("Middle class", 55)), AgesToday(18, 21, 35, 65) },
            Parties = new[]
            {
                Party("Labour", 1, (Everybody, 0.5), ("North of England", 0.5), ("Workers", 0.5), ("Northern Ireland", -3)), Party("Liberal Democrats", 3, (Everybody, -0.5), ("South of England", 0.5), ("Northern Ireland", -3)),
                Party("Scottish National Party", 4, (Everybody, -3), ("Scotland", 3)), Party("Northern Irish parties", 5, (Everybody, -3), ("Northern Ireland", 3)), Party("Conservatives", 0, (Everybody, 0.5), ("65 and over", 1), ("South of England", 0.5), ("Northern Ireland", -3)),
            },
            Offices = new[] { new ModelOffice("House of Commons", VotingSystem.DistrictsOneRound, 650, 5) { SeatsBy = TraitRole.Region, VotingAge = 18, SittingAge = 21, Governs = true } },
        };
    }

    private static HistoricalModel FifthRepublic()
    {
        return new HistoricalModel("france-today", "France, Fifth Republic", HistoricalEra.Today, HistoricalPlace.Europe, 2002, "since 1962")
        {
            Summary = "A president elected by all, in two rounds, then the deputies, in two rounds too: \"in the first you choose, in the second you eliminate\". The Senate, half of it renewed every three years, is chosen by local councillors.",
            Simplified = "The councillors who choose the Senate stand here for 1 person in 50. More than two candidates can reach the second round for a deputy: here, two. The ages are those since 2011: before, one had to be 23 to be president or deputy, and older to be senator. One voted at 21 until 1974.",
            ReadMore = Page("Elections_in_France"),
            People = 68_000_000, Turnout = 70, Swings = 5, Institutes = 4,
            Traits = new[] { Trait(TraitRole.Status, "Function", ("Local councillors", 2), ("Others", 98)), Trait(TraitRole.Region, "Place", ("Large cities", 45), ("Towns", 30), ("Villages", 25)), Trait(TraitRole.Wealth, "Work", ("Workers and employees", 50), ("Middle class", 35), ("Managers", 15)), AgesToday(18, 24, 35, 65) },
            Parties = new[]
            {
                Party("Left", 1, ("Large cities", 0.5), ("18 to 23", 0.5), ("24 to 34", 0.5), ("65 and over", -0.5)), Party("Greens", 2, (Everybody, -0.5), ("18 to 23", 0.5), ("24 to 34", 0.5), ("Large cities", 0.5)), Party("Centre", 3, ("Managers", 1), ("65 and over", 0.5)),
                Party("Right", 0, ("65 and over", 1), ("Local councillors", 1)), Party("National right", 11, ("Workers and employees", 0.5), ("Villages", 0.5), ("Large cities", -0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("President", VotingSystem.OneWinnerTwoRounds, 1, 5) { VotingAge = 18, Governs = true },
                new ModelOffice("National Assembly", VotingSystem.DistrictsTwoRounds, 577, 5) { VotingAge = 18 },
                new ModelOffice("Senate", VotingSystem.Proportional, 348, 3) { Parts = 2, VotingAge = 18, SittingAge = 24, Sitters = Array.Empty<ModelCondition>(), Franchise = Franchise.AFewElectors, Voters = new[] { Only(TraitRole.Status, "Local councillors") } },
            },
        };
    }

    private static HistoricalModel Germany()
    {
        return new HistoricalModel("germany-today", "Germany", HistoricalEra.Today, HistoricalPlace.Europe, 2025, "since 1949")
        {
            Summary = "After the fall of Weimar, a threshold: no seat under 5 votes in 100. The seats follow the votes for the others, so parties must govern together.",
            Simplified = "Each voter also has a vote for a member of the district; only the vote for a party counts here. A party that wins three districts can enter under the threshold. The ages are those since 1975: until 1970, one voted at 21 and could be elected at 25.",
            ReadMore = Page("Bundestag"),
            People = 84_000_000, Turnout = 80, Swings = 4, Institutes = 6,
            Traits = new[] { Trait(TraitRole.Region, "Region", ("West", 65), ("Bavaria", 16), ("East", 19)), Trait(TraitRole.Wealth, "Work", ("Workers", 40), ("Middle class", 60)), AgesToday(18, 35, 60) },
            Parties = new[]
            {
                Party("The Left", 6, (Everybody, -0.5), ("East", 0.5), ("18 to 34", 1)), Party("Social Democrats", 1, ("60 and over", 0.5), ("Bavaria", -0.5)), Party("Greens", 2, ("18 to 34", 0.5), ("East", -0.5)), Party("Free Democrats", 3, (Everybody, -0.5), ("Middle class", 0.5)),
                Party("Christian Democrats", 0, (Everybody, 0.5), ("60 and over", 0.5), ("Bavaria", 0.5)), Party("National right", 11, ("East", 1), ("Workers", 0.5)),
            },
            Offices = new[] { new ModelOffice("Bundestag", VotingSystem.Proportional, 630, 4) { Threshold = 5, VotingAge = 18, Governs = true } },
        };
    }

    private static HistoricalModel Australia()
    {
        return new HistoricalModel("australia", "Australia", HistoricalEra.Today, HistoricalPlace.Oceania, 2000, "since 1984")
        {
            Summary = "Voting is a duty, with a small fine for those who stay at home. Voters rank the candidates, so a vote for a small party is not lost. In the Senate, each state has twelve seats, and half of them are renewed every three years.",
            Simplified = "Two rounds stand for the ranking. The two territories, with two senators each, are left out.",
            ReadMore = Page("Australian_Senate"),
            People = 26_000_000, Turnout = 92, Swings = 3, Institutes = 3,
            Traits = new[]
            {
                Trait(TraitRole.Region, "State", ("New South Wales", 32), ("Victoria", 26), ("Queensland", 21), ("Western Australia", 11), ("South Australia", 7), ("Tasmania", 3)), Trait(TraitRole.Wealth, "Work", ("Workers", 45), ("Middle class", 55)), AgesToday(18, 35, 65),
            },
            Parties = new[] { Party("Greens", 2, (Everybody, -0.5), ("18 to 34", 1), ("65 and over", -1)), Party("Labor", 1, (Everybody, 0.5), ("Workers", 0.5), ("Victoria", 0.5)), Party("Coalition", 0, (Everybody, 0.5), ("65 and over", 0.5), ("Queensland", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("House of Representatives", VotingSystem.DistrictsTwoRounds, 150, 3) { VotingAge = 18, Governs = true, Compulsory = true },
                new ModelOffice("Senate", VotingSystem.Proportional, 0, 3) { SeatsEach = 12, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, Parts = 2, VotingAge = 18, Compulsory = true },
            },
        };
    }

    private static HistoricalModel India()
    {
        return new HistoricalModel("india", "India", HistoricalEra.Today, HistoricalPlace.Asia, 2000, "since 1989")
        {
            Summary = "The largest elections in the world: 543 districts, one round, weeks of voting. Regional parties are strong. A third of the upper house, the Rajya Sabha, is renewed every two years by the parliaments of the states.",
            Simplified = "Since 1989 people vote from 18 on, before from 21. Six regions stand for the states and territories, and all adults elect the Rajya Sabha here, in proportion in each region.",
            ReadMore = Page("Lok_Sabha"),
            People = 1_400_000_000, Turnout = 66, Swings = 4, Institutes = 2,
            Traits = new[]
            {
                Trait(TraitRole.Region, "Region", ("North", 31), ("Centre", 8), ("East", 22), ("West", 14), ("South", 21), ("North-east", 4)), Trait(TraitRole.Religion, "Religion", ("Hindus", 80), ("Muslims", 14), ("Others", 6)), Ages(18, 25, 30, 60),
            },
            Parties = new[]
            {
                Party("Congress", 3, (Everybody, 0.5), ("Muslims", 1), ("South", 0.5)), Party("Regional parties", 5, (Everybody, 0.5), ("South", 1), ("East", 1)), Party("Communists", 1, (Everybody, -1.5), ("South", 0.5), ("East", 0.5)), Party("Hindu nationalists", 0, (Everybody, 0.5), ("Hindus", 0.5), ("Muslims", -3), ("South", -1), ("West", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Lok Sabha", VotingSystem.DistrictsOneRound, 543, 5) { SeatsBy = TraitRole.Region, VotingAge = 18, SittingAge = 25, Governs = true },
                new ModelOffice("Rajya Sabha", VotingSystem.Proportional, 233, 2) { SeatsBy = TraitRole.Region, Parts = 3, VotingAge = 18, SittingAge = 30 },
            },
        };
    }

    private static HistoricalModel Israel()
    {
        return new HistoricalModel("israel", "Israel", HistoricalEra.Today, HistoricalPlace.Asia, 2015, "since 1949")
        {
            Summary = "The whole country is one district of 120 seats, and a party needs only 3.25 votes in 100. About ten parties sit in the Knesset, and one party alone has never had a majority.",
            Simplified = "Parties often join for one election and part again: use Replace in the window Parties for it.",
            ReadMore = Page("Knesset"),
            People = 9_500_000, Turnout = 70, Swings = 4, Institutes = 4,
            Traits = new[] { Trait(TraitRole.Religion, "Community", ("Secular Jews", 37), ("Traditional Jews", 24), ("Religious Jews", 8), ("Ultra-Orthodox Jews", 10), ("Arabs", 21)), Ages(18, 21, 60) },
            Parties = new[]
            {
                Party("Arab lists", 2, (Everybody, -3), ("Arabs", 3)), Party("Left", 1, (Everybody, -0.5), ("Secular Jews", 0.5), ("Ultra-Orthodox Jews", -3)), Party("Centre", 3, ("Secular Jews", 1), ("Ultra-Orthodox Jews", -3), ("Arabs", -1)),
                Party("Right", 0, (Everybody, 0.5), ("Traditional Jews", 1), ("Arabs", -2.5)), Party("Religious Zionists", 5, (Everybody, -1), ("Religious Jews", 2), ("Arabs", -3), ("Secular Jews", -1)), Party("Ultra-Orthodox lists", 11, (Everybody, -2.5), ("Ultra-Orthodox Jews", 3)),
            },
            Offices = new[] { new ModelOffice("Knesset", VotingSystem.Proportional, 120, 4) { Threshold = 3.25, VotingAge = 18, SittingAge = 21, Governs = true } },
        };
    }

    private static HistoricalModel Brazil()
    {
        return new HistoricalModel("brazil", "Brazil", HistoricalEra.Today, HistoricalPlace.Americas, 2000, "since 1988")
        {
            Summary = "A president in two rounds, 513 deputies in proportion, three senators for each state, and a vote that is a duty. Many parties: a president never has a majority of their own.",
            Simplified = "Nine states stand for the 26 and the federal district. The senators sit eight years, one third then two thirds renewed: here, half every four years. From 16 to 17 and over 70, voting is free: here, one votes from 18.",
            ReadMore = Page("National_Congress_of_Brazil"),
            People = 203_000_000, Turnout = 79, Swings = 5, Institutes = 3,
            Traits = new[]
            {
                Trait(TraitRole.Region, "State", ("São Paulo", 30), ("Minas Gerais", 14), ("Rio de Janeiro", 11), ("Bahia", 10), ("Paraná", 8), ("Rio Grande do Sul", 7), ("Pernambuco", 6), ("Ceará", 6), ("Amazonas and the North", 8)),
                Trait(TraitRole.Religion, "Religion", ("Catholics", 57), ("Evangelicals", 27), ("Others", 16)), Trait(TraitRole.Wealth, "Wealth", ("Poor", 55), ("Middle class", 40), ("Rich", 5)), Ages(18, 21, 35, 60),
            },
            Parties = new[]
            {
                Party("Workers' Party", 1, (Everybody, 0.5), ("Poor", 0.5), ("Bahia", 1), ("Pernambuco", 1), ("Ceará", 1), ("Evangelicals", -0.5)), Party("Social Democrats", 3, ("Middle class", 0.5), ("São Paulo", 0.5)), Party("Centre parties", 4, (Everybody, 0.5)),
                Party("Right", 0, ("Evangelicals", 1), ("Rich", 0.5), ("Paraná", 0.5), ("Rio Grande do Sul", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("President", VotingSystem.OneWinnerTwoRounds, 1, 4) { VotingAge = 18, SittingAge = 35, Governs = true, Compulsory = true },
                new ModelOffice("Chamber of Deputies", VotingSystem.Proportional, 513, 4) { SeatsBy = TraitRole.Region, ForEach = 8, VotingAge = 18, SittingAge = 21, Compulsory = true },
                new ModelOffice("Senate", VotingSystem.RegionsFirst, 0, 4) { SeatsEach = 3, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, Parts = 2, VotingAge = 18, SittingAge = 35, Compulsory = true },
            },
        };
    }

    private static HistoricalModel SouthAfrica()
    {
        return new HistoricalModel("south-africa-today", "South Africa", HistoricalEra.Today, HistoricalPlace.Africa, 1994, "since 1994")
        {
            Summary = "The end of apartheid: one person, one vote. 400 seats, in proportion, without any threshold, so that nobody is left out. The parliament then elects the president.",
            Simplified = "Half of the seats come from lists for each province, with the same result in proportion.",
            ReadMore = Page("National_Assembly_of_South_Africa"),
            People = 41_000_000, Turnout = 77, Swings = 2, Institutes = 1,
            Traits = new[]
            {
                Trait(TraitRole.Origin, "Origin", ("Black", 77), ("White", 11), ("Coloured", 9), ("Indian", 3)), Trait(TraitRole.Region, "Province", ("Gauteng", 18), ("KwaZulu-Natal", 21), ("Eastern Cape", 15), ("Western Cape", 10), ("Limpopo", 12), ("Other provinces", 24)), Ages(18, 60),
            },
            Parties = new[]
            {
                Party("African National Congress", 2, (Everybody, 1), ("Black", 2), ("White", -2.5)), Party("Inkatha", 4, (Everybody, -2), ("KwaZulu-Natal", 3), ("White", -1)), Party("Democratic Party", 3, (Everybody, -1), ("White", 1), ("Black", -1)), Party("National Party", 0, ("White", 2), ("Coloured", 1.5), ("Black", -2)),
            },
            Offices = new[] { new ModelOffice("National Assembly", VotingSystem.Proportional, 400, 5) { VotingAge = 18, Governs = true } },
        };
    }

    private static HistoricalModel EuropeanParliament()
    {
        return new HistoricalModel("european-parliament", "European Parliament", HistoricalEra.Today, HistoricalPlace.Europe, 2024, "since 1979")
        {
            Summary = "720 members for 27 countries, from 6 for the smallest to 96 for the largest: a small country has more seats for each of its people. Each country votes for its own parties, in proportion.",
            Simplified = "Ten countries stand for the 27, each with some seats first and the others by its people. The groups of the Parliament stand for the national parties. Each country sets its ages: here, 18 for all. One votes from 16 in Germany and Malta, and can be elected from 21 in some countries, 23 in Romania and 25 in Italy.",
            ReadMore = Page("European_Parliament"),
            People = 450_000_000, Turnout = 51, Swings = 3, Institutes = 2,
            Traits = new[]
            {
                Trait(TraitRole.Region, "Country", ("Germany", 84), ("France", 68), ("Italy", 59), ("Spain", 48), ("Poland", 37), ("Romania", 19), ("Netherlands", 18), ("Sweden", 10.5), ("Ireland", 5), ("Malta", 0.6)), AgesToday(18, 35, 65),
            },
            Parties = new[]
            {
                Party("The Left", 6, (Everybody, -0.5), ("France", 0.5)), Party("Greens", 2, (Everybody, -0.5), ("Germany", 0.5), ("18 to 34", 0.5)), Party("Socialists", 1, (Everybody, 0.5), ("Spain", 1), ("Malta", 1)), Party("Liberals", 3, ("France", 0.5), ("Netherlands", 0.5)),
                Party("People's Party", 0, (Everybody, 0.5), ("65 and over", 0.5), ("Germany", 0.5)), Party("National right", 11, ("Italy", 0.5), ("France", 0.5), ("Poland", 0.5)),
            },
            Offices = new[] { new ModelOffice("European Parliament", VotingSystem.Proportional, 720, 5) { SeatsBy = TraitRole.Region, ForEach = 12, VotingAge = 18 } },
        };
    }
}
