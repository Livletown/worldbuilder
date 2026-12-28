// ModelsAncient.cs
//
// WHAT: the models of the Ancient world (see HistoricalModel.cs). The rules follow
// the pages named in ReadMore; the shares and the likings are rough estimates. The sources of
// the ages are in docs/steps/version-0.102.1.md.

using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using static Worldbuilder.Model.HistoricalElections.ModelParts;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Models of the Ancient world (see the file header).</summary>
internal static class ModelsAncient
{
    private const string Citizens = "Citizens";

    /// <summary>The models, the oldest first.</summary>
    /// <returns>The list.</returns>
    public static List<HistoricalModel> All()
    {
        return new List<HistoricalModel> { Rome(), Athens() };
    }

    private static HistoricalModel Athens()
    {
        ModelCondition[] citizens = { Only(TraitRole.Status, Citizens), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("athens", "Athens", HistoricalEra.Ancient, HistoricalPlace.Europe, -440, "508 to 322 BC")
        {
            Summary = "Ten tribes. Each year, the Council of 500 was drawn by lot, fifty men from each tribe, among the citizens over thirty. War was too serious for luck: the ten generals were elected.",
            Simplified = "The generals were elected by all the citizens together; here, one by each tribe. There were no parties: two currents of opinion stand for them.",
            ReadMore = Page("Boule_(ancient_Greece)"),
            People = 250_000, Turnout = 35, Swings = 5,
            Traits = new[]
            {
                Regions("Tribe", "Erechtheis", "Aegeis", "Pandionis", "Leontis", "Acamantis", "Oeneis", "Cecropis", "Hippothontis", "Aeantis", "Antiochis"),
                Trait(TraitRole.Status, "Status", (Citizens, 48), ("Foreigners", 14), ("Enslaved", 38)),
                Sexes(), Ages(20, 30, 60),
            },
            Parties = new[] { Party("Friends of the people", 1, (Citizens, 0.5), ("20 to 29", 0.5)), Party("Friends of the few", 0, ("60 and over", 0.5)) },
            Offices = new[]
            {
                new ModelOffice("Council of 500", VotingSystem.ByLot, 500, 1) { SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, VotingAge = 30, Voters = citizens, Franchise = Franchise.ByBirth },
                new ModelOffice("Generals", VotingSystem.RegionsFirst, 0, 1) { SeatsEach = 1, SeatsBy = TraitRole.Region, Sharing = SeatSharing.Same, VotingAge = 20, SittingAge = 30, Voters = citizens, Franchise = Franchise.ByBirth, Governs = true },
            },
        };
    }

    private static HistoricalModel Rome()
    {
        ModelCondition[] citizens = { Only(TraitRole.Status, Citizens), Only(TraitRole.Sex, Men) };
        return new HistoricalModel("rome", "Roman Republic", HistoricalEra.Ancient, HistoricalPlace.Europe, -300, "509 to 27 BC")
        {
            Summary = "The people voted by centuries, sorted by wealth. The knights and the first class held 98 of the 193 centuries: when they agreed, the consul was elected before the poor had voted.",
            Simplified = "No law kept the poor from being consul, but ten years in the cavalry did: here, the consul is a knight. Two consuls were elected each year; here, one. The tribunes are elected by the common people together, not by 35 tribes. The centuries are those told by Livy and Dionysius, until about 241 BC: later the first class had ten fewer. The consul is 42 at least, the law since 180 BC: before, no age was written. No age is known for the tribunes.",
            ReadMore = Page("Centuriate_assembly"),
            People = 1_000_000, Turnout = 20, Swings = 4,
            Traits = new[]
            {
                Trait(TraitRole.Wealth, "Class", ("Knights", 1), ("First class", 6), ("Second class", 8), ("Third class", 10), ("Fourth class", 12), ("Fifth class", 23), ("Engineers and musicians", 2), ("Without property", 38)),
                Trait(TraitRole.Estate, "Order", ("Patricians", 3), ("Plebeians", 97)),
                Trait(TraitRole.Status, "Status", (Citizens, 75), ("Not citizens", 25)),
                Sexes(), Ages(17, 42, 46),
            },
            Parties = new[]
            {
                Party("Optimates", 0, ("Knights", 1), ("First class", 1), ("Patricians", 1), ("Without property", -1)),
                Party("Populares", 1, ("Without property", 1), ("Fifth class", 1), ("Fourth class", 0.5), ("First class", -0.5)),
            },
            Offices = new[]
            {
                new ModelOffice("Consul", VotingSystem.Electors, 1, 1)
                {
                    SeatsBy = TraitRole.Wealth, Sharing = SeatSharing.Chosen, VotingAge = 17, Voters = citizens, Sitters = new[] { Only(TraitRole.Wealth, "Knights"), Only(TraitRole.Status, Citizens), Only(TraitRole.Sex, Men) }, Franchise = Franchise.ByBirth, Governs = true, SittingAge = 42, Electors = 193,
                    SeatsOf = new[] { ("Knights", 18), ("First class", 80), ("Second class", 20), ("Third class", 20), ("Fourth class", 20), ("Fifth class", 30), ("Engineers and musicians", 4), ("Without property", 1) },
                },
                new ModelOffice("Tribunes of the plebs", VotingSystem.Proportional, 10, 1)
                {
                    VotingAge = 17, Franchise = Franchise.ByBirth, Voters = new[] { Only(TraitRole.Status, Citizens), Only(TraitRole.Sex, Men), Only(TraitRole.Estate, "Plebeians") },
                },
            },
        };
    }
}
