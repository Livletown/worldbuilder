// ModelsEarlyModern.cs
//
// WHAT: the models from 1500 to 1815 (see HistoricalModel.cs). The rules follow the pages
// named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models from 1500 to 1815 (see the file header).</summary>
internal static class ModelsEarlyModern
{
    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { Poland(), Sweden(), GreatBritain(), EstatesGeneral(), YearThree() };
    }

    private static HistoricalModel Poland()
    {
        ModelCondition[] nobles = { Only(TraitRole.Estate, "Nobles"), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("poland", "Poland-Lithuania", HistoricalEra.EarlyModern, HistoricalPlace.Europe, 1573, "1573 to 1791")
        {
            Summary = "Every noble could come to a field near Warsaw and vote for the king, grouped by province: tens of thousands did in 1573, by some estimates. The nobles of each province also sent envoys to the Sejm, every two years.",
            Simplified = "A king reigned until his death: here, an election every 17 years, the usual time between two. In the Sejm, one envoy could later stop everything (the liberum veto): the simulator only counts seats. The law of 1791 asked 18 years to vote and 23 to be an envoy; here, 18 for both, because younger envoys were known before.",
            ReadMore = Page("Royal_elections_in_Poland"),
            People = 8_000_000, Turnout = 25, Swings = 5,
            Traits = new[]
            {
                Trait(TraitRole.Estate, "Estate", ("Nobles", 8), ("Clergy", 1), ("Townspeople", 16), ("Peasants", 75)),
                Trait(TraitRole.Region, "Province", ("Lesser Poland", 22), ("Greater Poland", 20), ("Mazovia", 11), ("Royal Prussia", 7), ("Ruthenia", 15), ("Lithuania", 25)),
                Sexes(), Ages(18, 50),
            },
            Parties = new[]
            {
                Party("Friends of France", 0, ("Greater Poland", 0.5)), Party("Friends of the Habsburgs", 3, ("Lithuania", 0.5), ("Clergy", 1)),
                Party("Party of a Polish king", 1, ("Lesser Poland", 0.5), ("Mazovia", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("King", VotingSystem.OneWinnerOneRound, 1, 17) { VotingAge = 18, Voters = nobles, Franchise = Franchise.ByBirth },
                new ModelOffice("Sejm", VotingSystem.Proportional, 170, 2) { SeatsBy = TraitRole.Region, VotingAge = 18, Voters = nobles, Franchise = Franchise.ByBirth, Governs = true },
            },
        };
    }

    private static HistoricalModel Sweden()
    {
        return new HistoricalModel("sweden", "Sweden, Age of Liberty", HistoricalEra.EarlyModern, HistoricalPlace.Europe, 1740, "1719 to 1772")
        {
            Summary = "Four estates sat apart: nobles, priests, burghers and peasants. Three of them had to agree for a law to pass. Two parties, the Hats and the Caps, fought over war and money.",
            Simplified = "Each estate had one voice, whatever its size: here, a hundred seats each. The heads of noble families sat by right, which the simulator turns into an election. The law of 1723 asks 24 years of the nobles; no age was found for the other estates, so 24 is used for all.",
            ReadMore = Page("Age_of_Liberty"),
            People = 1_800_000, Turnout = 60, Swings = 3,
            Traits = new[] { Trait(TraitRole.Estate, "Estate", ("Nobles", 1), ("Priests", 1), ("Burghers", 4), ("Peasants with land", 40), ("Without land", 54)), Sexes(), Ages(24, 60) },
            Parties = new[] { Party("Hats", 0, ("Nobles", 1), ("Burghers", 1), ("Peasants with land", -0.5)), Party("Caps", 2, ("Priests", 0.5), ("Peasants with land", 1)) },
            Offices = new[]
            {
                new ModelOffice("Riksdag", VotingSystem.Proportional, 400, 3)
                {
                    SeatsBy = TraitRole.Estate, Sharing = SeatSharing.Same, VotingAge = 24, Governs = true, Franchise = Franchise.ByBirth,
                    Voters = new[] { Only(TraitRole.Estate, "Nobles", "Priests", "Burghers", "Peasants with land"), Only(TraitRole.Sex, Men) },
                },
            },
        };
    }

    private static HistoricalModel GreatBritain()
    {
        return new HistoricalModel("britain-18", "Great Britain, 18th century", HistoricalEra.EarlyModern, HistoricalPlace.Europe, 1761, "1716 to 1801")
        {
            Summary = "558 members, an election every seven years at most, and only men with property voted. Each town had its own rules: some with a handful of voters chose as many members as a large city.",
            Simplified = "Districts of the same size are used here, so the \"rotten boroughs\" are missing: the great landowners weigh less than they did.",
            ReadMore = Page("1761_British_general_election"),
            People = 8_000_000, Turnout = 60, Swings = 2,
            Traits = new[]
            {
                Trait(TraitRole.Wealth, "Wealth", ("Landowners", 3), ("Freeholders and merchants", 17), ("Labourers", 80)),
                Trait(TraitRole.Region, "Region", ("South of England", 38), ("Midlands", 20), ("North of England", 20), ("Wales", 6), ("Scotland", 16)),
                Sexes(), Ages(21, 50),
            },
            Parties = new[] { Party("Whigs", 2, (Everybody, 0.5), ("Freeholders and merchants", 0.5)), Party("Tories", 0, ("Landowners", 1), ("Wales", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("House of Commons", VotingSystem.DistrictsOneRound, 558, 7) { VotingAge = 21, Sitters = new[] { Only(TraitRole.Wealth, "Landowners"), Only(TraitRole.Sex, Men) }, Governs = true, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Wealth, "Landowners", "Freeholders and merchants"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel EstatesGeneral()
    {
        return new HistoricalModel("france-1789", "France, Estates General", HistoricalEra.EarlyModern, HistoricalPlace.Europe, 1789, "1789")
        {
            Summary = "The king called the three orders, for the first time since 1614. The clergy and the nobles chose about 300 deputies each, and the Third Estate, 97 people in 100, about 600. The quarrel over voting by order or by head began the Revolution.",
            Simplified = "They were called once: here, every 5 years. The numbers are those of the opening, in May: others came later. The Third Estate voted in two to four stages; here, in one. Some women of the Church and widows with land could be represented.",
            ReadMore = Page("Estates_General_of_1789"),
            People = 28_000_000, Turnout = 40, Swings = 6,
            Traits = new[]
            {
                Trait(TraitRole.Estate, "Estate", ("Clergy", 1), ("Nobles", 2), ("Third Estate", 97)),
                Trait(TraitRole.Wealth, "Tax", ("Pays taxes", 65), ("Pays nothing", 35)),
                Sexes(), Ages(25, 60),
            },
            Parties = new[]
            {
                Party("Friends of reform", 1, ("Third Estate", 1), ("Clergy", 0.5), ("Nobles", -1)), Party("Friends of the English model", 3, ("Nobles", 0.5)),
                Party("Friends of the old order", 0, ("Nobles", 1.5), ("Clergy", 1), ("Third Estate", -1)),
            },
            Offices = new[]
            {
                new ModelOffice("Estates General", VotingSystem.Proportional, 1139, 5)
                {
                    SeatsBy = TraitRole.Estate, Sharing = SeatSharing.Chosen, SeatsOf = new[] { ("Clergy", 291), ("Nobles", 270), ("Third Estate", 578) },
                    VotingAge = 25, Governs = true, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Wealth, "Pays taxes"), Only(TraitRole.Sex, Men) },
                },
            },
        };
    }

    private static HistoricalModel YearThree()
    {
        ModelCondition[] voters = { Only(TraitRole.Wealth, "Electors"), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("france-year-3", "France, Directory", HistoricalEra.EarlyModern, HistoricalPlace.Europe, 1796, "1795 to 1799")
        {
            Summary = "After the Terror, two councils so that none is too strong: the Five Hundred propose the laws, the 250 Ancients accept them or not. About 30,000 rich electors chose them, and a third was renewed each year.",
            Simplified = "The taxpayers chose the electors, who chose the councils: here, the electors only, as 1 man in 50. The Five Hundred were to be 30 years old or more, but only from 1799 on: here, 25. They voted by department, not in proportion.",
            ReadMore = Page("Constitution_of_the_Year_III"),
            People = 28_000_000, Turnout = 60, Swings = 7,
            Traits = new[] { Trait(TraitRole.Wealth, "Wealth", ("Electors", 2), ("Taxpayers", 58), ("Others", 40)), Sexes(), Ages(25, 40, 60) },
            Parties = new[] { Party("Jacobins", 1, ("25 to 39", 0.5), ("40 to 59", 0.5)), Party("Friends of the Directory", 3, ("Electors", 0.5)), Party("Royalists", 0, ("Electors", 0.5), ("60 and over", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("Council of Five Hundred", VotingSystem.Proportional, 500, 1) { Parts = 3, VotingAge = 25, SittingAge = 25, Sitters = new[] { Only(TraitRole.Sex, Men), Only(TraitRole.Wealth, "Electors", "Taxpayers") }, Voters = voters, Franchise = Franchise.ByWealth, Governs = true },
                new ModelOffice("Council of Ancients", VotingSystem.Proportional, 250, 1) { Parts = 3, VotingAge = 25, SittingAge = 40, Sitters = new[] { Only(TraitRole.Sex, Men), Only(TraitRole.Wealth, "Electors", "Taxpayers") }, Voters = voters, Franchise = Franchise.ByWealth },
            },
        };
    }
}
