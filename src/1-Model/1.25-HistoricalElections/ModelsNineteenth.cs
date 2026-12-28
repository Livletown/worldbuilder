// ModelsNineteenth.cs
//
// WHAT: the models from 1815 to 1900 (see HistoricalModel.cs). The rules follow the pages
// named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models from 1815 to 1900 (see the file header).</summary>
internal static class ModelsNineteenth
{
    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { JulyMonarchy(), Presidents1848(), Switzerland(), AmericanStates.UnitedStates1852(), Prussia(), GermanEmpire(), Austria(), ThirdRepublic(), Japan(), NewZealand() };
    }

    private static HistoricalModel JulyMonarchy()
    {
        return new HistoricalModel("france-1831", "France, July Monarchy", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1831, "1830 to 1848")
        {
            Summary = "To vote, a man had to be 25 and pay 200 francs of direct taxes: about 167,000 voters among 32 million people. To be elected, he had to be 30 and pay 500 francs. \"Get rich\" was the answer to those who wanted more.",
            Simplified = "The voters are 1 man in 50 here, twice as many as in history, because the simulator counts people in groups.",
            ReadMore = Page("1831_French_legislative_election"),
            People = 32_000_000, Turnout = 75, Swings = 4,
            Traits = new[] { Trait(TraitRole.Wealth, "Wealth", ("Pays 500 francs", 0.7), ("Pays 200 francs", 1.3), ("Pays less", 58), ("Pays nothing", 40)), Trait(TraitRole.Region, "Region", ("Paris", 3), ("North", 45), ("South", 52)), Sexes(), Ages(25, 30, 60) },
            Parties = new[] { Party("Movement", 1, ("Paris", 1)), Party("Resistance", 3, ("Pays 500 francs", 1), ("Pays 200 francs", 1)), Party("Legitimists", 0, ("60 and over", 0.5), ("South", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("Chamber of Deputies", VotingSystem.DistrictsTwoRounds, 459, 5) { VotingAge = 25, SittingAge = 30, Sitters = new[] { Only(TraitRole.Wealth, "Pays 500 francs"), Only(TraitRole.Sex, Men) }, Governs = true, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Wealth, "Pays 500 francs", "Pays 200 francs"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Presidents1848()
    {
        return new HistoricalModel("france-1848", "France, Second Republic", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1848, "1848 to 1851")
        {
            Summary = "All men could vote at once, from 250,000 voters to nearly ten million. For the first president, 74 in 100 chose Louis-Napoléon Bonaparte, whose name every village knew. Three years later he ended the Republic.",
            Simplified = "Without half of the votes, the Assembly would have chosen the president: here, a single round. The Assembly was elected department by department, for three years.",
            ReadMore = Page("1848_French_presidential_election"),
            People = 35_000_000, Turnout = 76, Swings = 6,
            Traits = new[] { Trait(TraitRole.Region, "Place", ("Villages", 75), ("Towns", 25)), Trait(TraitRole.Wealth, "Wealth", ("Owners", 15), ("Small farmers", 50), ("Workers", 35)), Sexes(), Ages(21, 25, 30, 60) },
            Parties = new[]
            {
                Party("Bonapartists", 4, (Everybody, 0.5), ("Villages", 1.5), ("Small farmers", 0.5)), Party("Moderate Republicans", 3, ("Towns", 0.5)),
                Party("Democrats and Socialists", 1, ("Workers", 1), ("Owners", -2), ("Villages", -0.5)), Party("Party of Order", 0, ("Owners", 1.5), ("60 and over", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("President", VotingSystem.OneWinnerOneRound, 1, 4) { VotingAge = 21, SittingAge = 30, Governs = true, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
                new ModelOffice("National Assembly", VotingSystem.DistrictsOneRound, 750, 3) { VotingAge = 21, SittingAge = 25, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Switzerland()
    {
        return new HistoricalModel("switzerland", "Switzerland, 1848", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1848, "1848 to 1919")
        {
            Summary = "After a short civil war, the cantons became one country with two chambers: one that follows the number of people, one where each canton has two seats, however small it is (one for a half-canton).",
            Simplified = "Twelve cantons stand for the twenty-five. Each canton chose its two councillors as it liked, often in its parliament; here, by all men.",
            ReadMore = Page("Council_of_States_(Switzerland)"),
            People = 2_400_000, Turnout = 55, Swings = 2,
            Traits = new[]
            {
                Trait(TraitRole.Region, "Canton", ("Bern", 25), ("Zurich", 14), ("Vaud", 11), ("Aargau", 11), ("St. Gallen", 9), ("Lucerne", 7), ("Ticino", 6), ("Fribourg", 5), ("Valais", 4), ("Geneva", 3), ("Schwyz", 2), ("Uri", 1)),
                Trait(TraitRole.Religion, "Religion", ("Protestants", 59), ("Catholics", 41)),
                Sexes(), Ages(20, 60),
            },
            Parties = new[]
            {
                Party("Radicals", 2, (Everybody, 0.5), ("Protestants", 0.5), ("Bern", 0.5), ("Vaud", 1)), Party("Liberals", 3, ("Protestants", 0.5), ("Geneva", 1)),
                Party("Catholic Conservatives", 0, ("Catholics", 1.5), ("Protestants", -2), ("Uri", 1), ("Schwyz", 1), ("Lucerne", 0.5), ("Valais", 0.5), ("Fribourg", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("National Council", VotingSystem.DistrictsTwoRounds, 111, 3) { VotingAge = 20, Governs = true, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
                new ModelOffice("Council of States", VotingSystem.RegionsFirst, 0, 3) { SeatsEach = 2, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, VotingAge = 20, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Prussia()
    {
        return new HistoricalModel("prussia", "Prussia, three classes", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1898, "1849 to 1918")
        {
            Summary = "All men voted, but not equally. The taxpayers were ranked until each third of the taxes was reached: 3 men in 100 filled the first class, 85 the third, and each class chose as many electors.",
            Simplified = "The Landtag sat three years at first, five from 1888 on. The electors then chose the deputies, by district and in public: here, each class elects a third of the seats itself.",
            ReadMore = Page("Prussian_three-class_franchise"),
            People = 34_000_000, Turnout = 30, Swings = 2,
            Traits = new[] { Trait(TraitRole.Wealth, "Tax class", ("First class", 3.3), ("Second class", 11.4), ("Third class", 85.3)), Trait(TraitRole.Religion, "Religion", ("Protestants", 63), ("Catholics", 37)), Sexes(), Ages(24, 30, 60) },
            Parties = new[]
            {
                Party("Social Democrats", 1, ("Third class", 1), ("First class", -3), ("Second class", -1.5), ("Catholics", -1)), Party("Centre", 5, ("Catholics", 2), ("Protestants", -3)),
                Party("National Liberals", 3, ("First class", 1), ("Second class", 1), ("Catholics", -1)), Party("Conservatives", 0, ("First class", 1), ("Protestants", 0.5), ("Catholics", -1)),
            },
            Offices = new[]
            {
                new ModelOffice("House of Representatives", VotingSystem.Proportional, 433, 5) { SeatsBy = TraitRole.Wealth, Sharing = SeatSharing.Same, VotingAge = 24, SittingAge = 30, Governs = true, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel GermanEmpire()
    {
        return new HistoricalModel("germany-1871", "German Empire", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1893, "1871 to 1918")
        {
            Summary = "All men over 25 voted, in secret, in 397 districts with a second round. The Reichstag voted the laws and the money, but the chancellor answered to the emperor alone.",
            Simplified = "It sat three years until about 1890, five afterwards. The districts were never redrawn, so the growing cities had too few seats: here, all are the same size.",
            ReadMore = Page("Reichstag_(German_Empire)"),
            People = 49_000_000, Turnout = 72, Swings = 3,
            Traits = new[] { Trait(TraitRole.Wealth, "Work", ("Workers", 45), ("Farmers", 35), ("Middle class", 20)), Trait(TraitRole.Religion, "Religion", ("Protestants", 63), ("Catholics", 37)), Sexes(), Ages(25, 60) },
            Parties = new[]
            {
                Party("Social Democrats", 1, ("Workers", 1.5), ("Farmers", -2), ("Catholics", -1)), Party("Centre", 5, ("Catholics", 2), ("Protestants", -3)),
                Party("Left Liberals", 2, ("Middle class", 0.5)), Party("National Liberals", 3, ("Middle class", 1), ("Catholics", -1)), Party("Conservatives", 0, ("Farmers", 1), ("Catholics", -1.5)),
            },
            Offices = new[] { new ModelOffice("Reichstag", VotingSystem.DistrictsTwoRounds, 397, 5) { VotingAge = 25, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } } },
        };
    }

    private static HistoricalModel Austria()
    {
        return new HistoricalModel("austria", "Austria, curiae", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1873, "1873 to 1896")
        {
            Summary = "Voters were sorted into four curiae: great landowners, chambers of commerce, towns, country. A few thousand landowners had 85 of the 353 seats, and the villages, with most of the people, 129.",
            Simplified = "A fifth curia, for all men over 24, was added in 1896. In the first curia, some women with land could vote; here, men only. The country voted in two stages.",
            ReadMore = Page("Imperial_Council_(Austria)"),
            People = 20_000_000, Turnout = 55, Swings = 3,
            Traits = new[] { Trait(TraitRole.Estate, "Curia", ("Great landowners", 1), ("Chambers of commerce", 1), ("Towns", 7), ("Country", 30), ("No curia", 61)), Sexes(), Ages(24, 30, 60) },
            Parties = new[]
            {
                Party("German Liberals", 3, ("Towns", 1), ("Chambers of commerce", 1.5)), Party("Conservatives", 0, ("Country", 1), ("Great landowners", 1)), Party("Slavic parties", 5, ("Country", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("House of Deputies", VotingSystem.Proportional, 353, 6)
                {
                    SeatsBy = TraitRole.Estate, Sharing = SeatSharing.Chosen, SeatsOf = new[] { ("Great landowners", 85), ("Chambers of commerce", 21), ("Towns", 118), ("Country", 129) },
                    VotingAge = 24, SittingAge = 30, Governs = true, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Estate, "Great landowners", "Chambers of commerce", "Towns", "Country"), Only(TraitRole.Sex, Men) },
                },
            },
        };
    }

    private static HistoricalModel ThirdRepublic()
    {
        return new HistoricalModel("france-1884", "France, Third Republic", HistoricalEra.Nineteenth, HistoricalPlace.Europe, 1889, "1875 to 1940")
        {
            Summary = "The deputies were elected by all men for four years. The 300 senators sat nine years, a third of them renewed every three, and were chosen by elected councillors, most of them from villages.",
            Simplified = "In 1885, and from 1919 to 1927, the deputies were elected by lists. At first, 75 senators sat for life. The councillors who chose the Senate stand here for 1 man in 50. Governments fell about once a year without a new election, which the simulator does not show.",
            ReadMore = Page("Senate_(French_Third_Republic)"),
            People = 38_000_000, Turnout = 75, Swings = 3,
            Traits = new[] { Trait(TraitRole.Status, "Function", ("Councillors", 2), ("Others", 98)), Trait(TraitRole.Religion, "Religion", ("Goes to church", 50), ("Seldom goes", 50)), Trait(TraitRole.Region, "Place", ("Villages", 65), ("Towns", 35)), Sexes(), Ages(21, 25, 40, 60) },
            Parties = new[]
            {
                Party("Radicals", 1, ("Seldom goes", 1), ("Goes to church", -1), ("Towns", 0.5)), Party("Moderate Republicans", 3, (Everybody, 0.5), ("Councillors", 1)),
                Party("Monarchists", 0, ("Goes to church", 1.5), ("Seldom goes", -2), ("Villages", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Chamber of Deputies", VotingSystem.DistrictsTwoRounds, 576, 4) { VotingAge = 21, SittingAge = 25, Governs = true, Franchise = Franchise.AllMen, Voters = new[] { Only(TraitRole.Sex, Men) } },
                new ModelOffice("Senate", VotingSystem.DistrictsTwoRounds, 300, 3) { Parts = 3, VotingAge = 21, SittingAge = 40, Sitters = new[] { Only(TraitRole.Sex, Men) }, Franchise = Franchise.AFewElectors, Voters = new[] { Only(TraitRole.Status, "Councillors"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Japan()
    {
        return new HistoricalModel("japan", "Empire of Japan", HistoricalEra.Nineteenth, HistoricalPlace.Asia, 1890, "1890 to 1900")
        {
            Summary = "The first parliament of Asia that its voters elected directly. Men over 25 who paid 15 yen of taxes chose 300 members: 1 person in 100 could vote, most of them landowners.",
            Simplified = "43 districts had two seats; here, all have one. The House of Peers was not elected by the people and is left out.",
            ReadMore = Page("1890_Japanese_general_election"),
            People = 40_000_000, Turnout = 90, Swings = 4,
            Traits = new[] { Trait(TraitRole.Wealth, "Tax", ("Pays 15 yen", 5), ("Pays less", 95)), Trait(TraitRole.Region, "Region", ("East", 40), ("West", 45), ("Kyushu", 15)), Sexes(), Ages(25, 30, 60) },
            Parties = new[] { Party("Liberal Party", 1, (Everybody, 0.5), ("East", 0.5)), Party("Progressive Party", 2, ("East", 0.5), ("Kyushu", -0.5)), Party("Friends of the government", 0, ("Pays 15 yen", 0.5), ("Kyushu", 1)) },
            Offices = new[]
            {
                new ModelOffice("House of Representatives", VotingSystem.DistrictsOneRound, 300, 4) { VotingAge = 25, SittingAge = 30, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Wealth, "Pays 15 yen"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel NewZealand()
    {
        return new HistoricalModel("new-zealand", "New Zealand, women's vote", HistoricalEra.Nineteenth, HistoricalPlace.Oceania, 1893, "1893 to 1902")
        {
            Summary = "In 1893, the first self-governing country where all women could vote for parliament. 70 seats for the general districts, and 4 for the Māori, who had voted apart since 1867. Women could vote but not be elected, until 1919.",
            Simplified = "The four Māori seats were four districts; here, they are shared in proportion, as the seventy others.",
            ReadMore = Page("1893_New_Zealand_general_election"),
            People = 670_000, Turnout = 75, Swings = 3,
            Traits = new[] { Trait(TraitRole.Origin, "Roll", ("General roll", 94), ("Māori roll", 6)), Trait(TraitRole.Region, "Island", ("North Island", 43), ("South Island", 57)), Sexes(), Ages(21, 60) },
            Parties = new[] { Party("Liberals", 2, (Everybody, 1), ("South Island", 0.5)), Party("Conservatives", 0, ("60 and over", 0.5)), Party("Independents", 7, ("Māori roll", 1)) },
            Offices = new[]
            {
                new ModelOffice("House of Representatives", VotingSystem.Proportional, 74, 3) { SeatsBy = TraitRole.Origin, Sharing = SeatSharing.Chosen, SeatsOf = new[] { ("General roll", 70), ("Māori roll", 4) }, VotingAge = 21, SittingAge = 21, Sitters = new[] { Only(TraitRole.Sex, Men) }, Governs = true },
            },
        };
    }
}
