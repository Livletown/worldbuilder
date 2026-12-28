// ModelsMedieval.cs
//
// WHAT: the models from 500 to 1500 (see HistoricalModel.cs). The rules follow the
// pages named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.
//
// WHY THE FEW ELECTORS ARE 1 OR 2 PEOPLE IN 100: the simulator counts people in
// groups. Seven princes among ten million people would be less than one group, and
// nobody would vote. Each model that does so says it in Simplified.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models of the Middle Ages (see the file header).</summary>
internal static class ModelsMedieval
{
    private const string FewWords = "The simulator counts people in groups, so the electors stand here for 1 or 2 people in 100.";

    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { Uttaramerur(), Iceland(), Conclave(), Novgorod(), Venice(), Empire(), Florence(), England(), Haudenosaunee() };
    }

    private static HistoricalModel Uttaramerur()
    {
        return new HistoricalModel("uttaramerur", "Uttaramerur", HistoricalEra.Medieval, HistoricalPlace.Asia, 920, "around 920")
        {
            Summary = "A village of southern India under the Chola kings. The names of the men fit to serve were written on palm leaves, put in a pot, and a boy drew one for each of the thirty wards. They sat for 360 days.",
            Simplified = "To serve, a man also had to know the sacred texts and have clean accounts: only age, land and sex count here. Six wards stand for the thirty, with five seats each.",
            ReadMore = Page("Uttaramerur"),
            People = 6_000, Turnout = 100, Swings = 2,
            Traits = new[]
            {
                Regions("Ward", "First ward", "Second ward", "Third ward", "Fourth ward", "Fifth ward", "Sixth ward"),
                Trait(TraitRole.Wealth, "Land", ("Owns taxed land", 20), ("Owns nothing taxed", 80)),
                Sexes(), Ages(35, 70),
            },
            Parties = new[] { Party("Old families", 0, ("70 and over", 1)), Party("New families", 2) },
            Offices = new[]
            {
                new ModelOffice("Village assembly", VotingSystem.ByLot, 30, 1)
                {
                    SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, Governs = true, Franchise = Franchise.ByWealth,
                    Voters = new[] { Only(TraitRole.Age, "35 to 69"), Only(TraitRole.Wealth, "Owns taxed land"), Only(TraitRole.Sex, Men) },
                },
            },
        };
    }

    private static HistoricalModel Iceland()
    {
        return new HistoricalModel("iceland", "Icelandic Commonwealth", HistoricalEra.Medieval, HistoricalPlace.Europe, 1000, "930 to 1262")
        {
            Summary = "No king: the chieftains of the four quarters met each summer at the Althing. Every three years their Law Council chose the lawspeaker, who recited the laws from memory.",
            Simplified = FewWords + " The factions are invented. The age of 16 is a guess.",
            ReadMore = Page("Lawspeaker"),
            People = 50_000, Turnout = 90, Swings = 3,
            Traits = new[]
            {
                Regions("Quarter", "North Quarter", "East Quarter", "South Quarter", "West Quarter"),
                Trait(TraitRole.Status, "Rank", ("Chieftains", 2), ("Free farmers", 68), ("Servants", 30)),
                Sexes(), Ages(16, 50),
            },
            Parties = new[] { Party("Friends of the old law", 0, ("50 and over", 0.5)), Party("Friends of the bishops", 5), Party("Peacemakers", 2) },
            Offices = new[]
            {
                new ModelOffice("Lawspeaker", VotingSystem.OneWinnerTwoRounds, 1, 3) { VotingAge = 16, Franchise = Franchise.AFewElectors, Voters = new[] { Only(TraitRole.Status, "Chieftains"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Conclave()
    {
        return new HistoricalModel("conclave", "Papal conclave", HistoricalEra.Medieval, HistoricalPlace.Europe, 1300, "since 1059")
        {
            Summary = "The cardinals alone elect the pope, since 1059. Since 1179 he needs two thirds of the votes; since 1274 they are locked in until they agree.",
            Simplified = FewWords + " Two rounds stand for the many ballots, and an election every 8 years for a reign that lasted until death. No age counts here; since 1970, cardinals of 80 and more no longer vote.",
            ReadMore = Page("Papal_conclave"),
            People = 500_000, Turnout = 100, Swings = 5,
            Traits = new[] { Trait(TraitRole.Status, "Rank", ("Cardinals", 2), ("Clergy", 8), ("Faithful", 90)), Trait(TraitRole.Region, "Nation", ("Italians", 60), ("French", 25), ("Others", 15)) },
            Parties = new[]
            {
                Party("Friends of the emperor", 3, ("Others", 1), ("French", -1)), Party("Friends of France", 0, ("French", 2)),
                Party("Zealots for reform", 2), Party("Roman families", 1, ("Italians", 1)),
            },
            Offices = new[] { new ModelOffice("Pope", VotingSystem.OneWinnerTwoRounds, 1, 8) { Governs = true, Franchise = Franchise.AFewElectors, Voters = new[] { Only(TraitRole.Status, "Cardinals") } } },
        };
    }

    private static HistoricalModel Novgorod()
    {
        return new HistoricalModel("novgorod", "Novgorod", HistoricalEra.Medieval, HistoricalPlace.Europe, 1300, "1136 to 1478")
        {
            Summary = "A trading republic. The assembly of the city chose the posadnik, its first magistrate, among the great families of its five quarters, the \"ends\". By 1300 he served one year.",
            Simplified = "Historians do not agree on who could speak in the assembly: here, all free men. The same men often came back, which the simulator leaves to luck. The age of 16 is a guess.",
            ReadMore = Page("Posadnik"),
            People = 60_000, Turnout = 40, Swings = 6,
            Traits = new[]
            {
                Regions("End", "Nerevsky", "Lyudin", "Zagorodsky", "Slavensky", "Plotnitsky"),
                Trait(TraitRole.Status, "Rank", ("Boyars", 3), ("Merchants and craftsmen", 57), ("Bondsmen", 40)),
                Sexes(), Ages(16, 50),
            },
            Parties = new[]
            {
                Party("Boyars of the left bank", 1, ("Nerevsky", 1.5), ("Lyudin", 1), ("Zagorodsky", 1)),
                Party("Boyars of the right bank", 0, ("Slavensky", 1.5), ("Plotnitsky", 1.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Posadnik", VotingSystem.OneWinnerOneRound, 1, 1) { VotingAge = 16, Sitters = new[] { Only(TraitRole.Status, "Boyars"), Only(TraitRole.Sex, Men) }, Governs = true, Franchise = Franchise.ByBirth, Voters = new[] { Only(TraitRole.Status, "Boyars", "Merchants and craftsmen"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Venice()
    {
        ModelCondition[] nobles = { Only(TraitRole.Estate, "Nobles"), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("venice", "Venice", HistoricalEra.Medieval, HistoricalPlace.Europe, 1400, "1297 to 1797")
        {
            Summary = "Only the men of about two hundred noble families, from the age of 25, sat in the Great Council. It elected the Senate each year, and chose the doge after five drawings by lot and as many votes, so that no family could plan the result.",
            Simplified = "The doge ruled until his death: here, an election every 7 years, a usual reign. Two rounds stand for the mixture of votes and luck. A senator had to be 30, as here, then 32 from 1431 and 35 from 1639. Some nobles entered the Great Council at 20, by lot. No age was found for the doge.",
            ReadMore = Page("Doge_of_Venice"),
            People = 150_000, Turnout = 80, Swings = 3,
            Traits = new[]
            {
                Trait(TraitRole.Estate, "Order", ("Nobles", 2), ("Citizens", 6), ("People", 92)),
                Regions("District", "San Marco", "Castello", "Cannaregio", "San Polo", "Santa Croce", "Dorsoduro"),
                Sexes(), Ages(25, 30, 60),
            },
            Parties = new[] { Party("Old houses", 0, ("60 and over", 0.5)), Party("New houses", 2, ("25 to 29", 0.5), ("30 to 59", 0.5)), Party("Poor nobles", 1) },
            Offices = new[]
            {
                new ModelOffice("Doge", VotingSystem.OneWinnerTwoRounds, 1, 7) { VotingAge = 25, Voters = nobles, Franchise = Franchise.ByBirth },
                new ModelOffice("Senate", VotingSystem.Proportional, 60, 1) { VotingAge = 25, SittingAge = 30, Voters = nobles, Franchise = Franchise.ByBirth, Governs = true },
            },
        };
    }

    private static HistoricalModel Empire()
    {
        return new HistoricalModel("empire", "Holy Roman Empire", HistoricalEra.Medieval, HistoricalPlace.Europe, 1400, "1356 to 1806")
        {
            Summary = "The Golden Bull of 1356 names the seven who elect the king: three archbishops and four princes. One vote for each land, and four are enough.",
            Simplified = FewWords + " In each land, the opinion of its court decides its vote. An election every 15 years stands for a reign until death. The law of 1356 let a prince vote from the age of 18; here, the age is left out.",
            ReadMore = Page("Prince-elector"),
            People = 10_000_000, Turnout = 100, Swings = 5,
            Traits = new[]
            {
                Regions("Electorate", "Mainz", "Trier", "Cologne", "Bohemia", "Palatinate", "Saxony", "Brandenburg"),
                Trait(TraitRole.Status, "Rank", ("Princes and their courts", 2), ("Other people", 98)),
            },
            Parties = new[]
            {
                Party("House of Luxembourg", 3, ("Bohemia", 2), ("Brandenburg", 1), ("Trier", 1)), Party("House of Wittelsbach", 2, ("Palatinate", 2), ("Cologne", 0.5)),
                Party("House of Habsburg", 1, ("Mainz", 0.5), ("Saxony", 0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("King of the Romans", VotingSystem.Electors, 1, 15) { SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, Franchise = Franchise.AFewElectors, Governs = true, Voters = new[] { Only(TraitRole.Status, "Princes and their courts") } },
            },
        };
    }

    private static HistoricalModel Florence()
    {
        return new HistoricalModel("florence", "Florence", HistoricalEra.Medieval, HistoricalPlace.Europe, 1400, "1328 to 1434")
        {
            Summary = "Every two months, the nine men of the Signoria were drawn from leather bags that held the names of guild members over thirty. They left their homes and lived in the palace until the next drawing.",
            Simplified = "The simulator counts by years: one drawing a year here instead of six. Relatives of those drawn, debtors and those who had just served were passed over. The head of the Signoria had to be older, 40 or 45 according to the authors: here, all nine are 30 or more.",
            ReadMore = Page("Signoria_of_Florence"),
            People = 60_000, Turnout = 100, Swings = 4,
            Traits = new[]
            {
                Trait(TraitRole.Status, "Guild", ("Greater guilds", 8), ("Lesser guilds", 14), ("No guild", 78)),
                Regions("Quarter", "Santo Spirito", "Santa Croce", "Santa Maria Novella", "San Giovanni"),
                Sexes(), Ages(30, 60),
            },
            Parties = new[] { Party("Albizzi and friends", 0, ("Greater guilds", 1)), Party("Medici and friends", 1, ("Lesser guilds", 1), ("San Giovanni", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("Signoria", VotingSystem.ByLot, 9, 1) { VotingAge = 30, Governs = true, Franchise = Franchise.ByBirth, Voters = new[] { Only(TraitRole.Status, "Greater guilds", "Lesser guilds"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel England()
    {
        return new HistoricalModel("england", "Kingdom of England", HistoricalEra.Medieval, HistoricalPlace.Europe, 1430, "1430 to 1832")
        {
            Summary = "Each county sent two knights to Parliament. From 1430, only those whose land brought in forty shillings a year could choose them, a rule that stayed for four centuries.",
            Simplified = "Eight counties stand for the 37 that sent knights. Parliament met when the king called it: here, every two years. The towns had their own members and their own rules. The age of 21 is the one of the election law of 1695, and younger members were seldom sent away.",
            ReadMore = Page("Forty-shilling_freeholders"),
            People = 2_300_000, Turnout = 40, Swings = 4,
            Traits = new[]
            {
                Regions("County", "Yorkshire", "Norfolk", "Suffolk", "Kent", "Devon", "Lincolnshire", "Essex", "Somerset"),
                Trait(TraitRole.Wealth, "Land", ("Freeholders of 40 shillings", 8), ("Lesser tenants", 42), ("Without land", 50)),
                Sexes(), Ages(21, 50),
            },
            Parties = new[] { Party("Friends of Lancaster", 1, ("Yorkshire", 0.5), ("Lincolnshire", 1)), Party("Friends of York", 0, ("Kent", 1), ("Essex", 0.5)), Party("Country gentlemen", 5) },
            Offices = new[]
            {
                new ModelOffice("Knights of the shire", VotingSystem.RegionsFirst, 0, 2) { SeatsEach = 2, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, VotingAge = 21, Franchise = Franchise.ByWealth, Voters = new[] { Only(TraitRole.Wealth, "Freeholders of 40 shillings"), Only(TraitRole.Sex, Men) } },
            },
        };
    }

    private static HistoricalModel Haudenosaunee()
    {
        return new HistoricalModel("haudenosaunee", "Haudenosaunee Confederacy", HistoricalEra.Medieval, HistoricalPlace.Americas, 1450, "before 1600 to today")
        {
            Summary = "Five nations, later six, under the Great Law of Peace. The mothers of the clans choose the fifty chiefs of the Grand Council among the men, and can take the title back from one who serves badly.",
            Simplified = "A chief is named for life and the council decides by agreement: here, an election every 10 years. All grown women stand for the clan mothers, and the currents of opinion are invented. The date of the foundation is debated. The age of 20 is a guess: no age is known.",
            ReadMore = Page("Iroquois"),
            People = 20_000, Turnout = 90, Swings = 2,
            Traits = new[]
            {
                Trait(TraitRole.Region, "Nation", ("Mohawk", 22), ("Oneida", 14), ("Onondaga", 18), ("Cayuga", 14), ("Seneca", 32)),
                Sexes(), Ages(20, 50),
            },
            Parties = new[] { Party("Keepers of the peace", 2, ("Onondaga", 1)), Party("Friends of the traders", 3, ("Mohawk", 1)), Party("Friends of the warriors", 1, ("Seneca", 1), ("20 to 49", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("Grand Council", VotingSystem.Proportional, 50, 10)
                {
                    SeatsBy = TraitRole.Region, Sharing = SeatSharing.Chosen, VotingAge = 20, Governs = true, Franchise = Franchise.AFewElectors, Voters = new[] { Only(TraitRole.Sex, Women) },
                    Sitters = new[] { Only(TraitRole.Sex, Men) }, SittingAge = 20,
                    SeatsOf = new[] { ("Mohawk", 9), ("Oneida", 9), ("Onondaga", 14), ("Cayuga", 10), ("Seneca", 8) },
                },
            },
        };
    }
}
