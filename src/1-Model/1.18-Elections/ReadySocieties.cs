// ReadySocieties.cs
//
// WHAT: ready-made societies to start from: a modern democracy, a century in
// which the vote opens little by little, the estates of an old kingdom, and an
// almost empty one.
//
// WHY: an empty window with forty boxes to fill teaches nothing. A working
// example shows at once what each part does, and is then changed bit by bit.
// All the numbers are invented; they only have to look sensible.
//
// The years are given by the window (often those of the map's dates); the
// reforms are placed at a part of the way between them.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Makes ready-made societies (see the file header).</summary>
public static class ReadySocieties
{
    private const string Everybody = "";

    /// <summary>The names of the ready-made societies, in the order of <see cref="Make"/>.</summary>
    public static readonly IReadOnlyList<string> Names = new List<string>
    {
        "Modern democracy", "A century of reforms", "Estates of a kingdom", "Almost empty",
    };

    /// <summary>Makes one.</summary>
    /// <param name="which">Its place in <see cref="Names"/>.</param>
    /// <param name="name">The name of the country.</param>
    /// <param name="start">The first year.</param>
    /// <param name="end">The last year.</param>
    /// <param name="seed">The number its luck comes from.</param>
    /// <returns>A society that can run at once.</returns>
    public static Society Make(int which, string name, double start, double end, int seed)
    {
        Society blank = new Society(SocietyBook.NewId("sy"), name) { Start = start, End = end, Seed = seed };
        return which switch
        {
            0 => ModernDemocracy(blank),
            1 => CenturyOfReforms(blank),
            2 => EstatesOfAKingdom(blank),
            _ => AlmostEmpty(blank),
        };
    }

    /// <summary>A new trait with two values, for the "add" button.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The trait.</returns>
    public static Trait NewTrait(string name)
    {
        return MakeTrait(name, TraitChange.Never, ("First", 50), ("Second", 50));
    }

    private static Society ModernDemocracy(Society society)
    {
        Trait generation = MakeAges(("Under 18", 21, 18), ("18 to 34", 21, 17), ("35 to 64", 38, 30), ("65 and over", 20, 17));
        Trait work = MakeTrait("Work", TraitChange.ByChance, ("Workers", 45), ("Middle class", 42), ("Owners", 13));
        work = Moving(work, ("Workers", "Middle class", 1), ("Middle class", "Workers", 0.6), ("Middle class", "Owners", 0.3), ("Owners", "Middle class", 1));
        Trait faith = MakeTrait("Religion", TraitChange.ByChance, ("Believers", 60), ("Not religious", 40)) with { Pull = 30 };
        faith = Moving(faith, ("Believers", "Not religious", 1), ("Not religious", "Believers", 0.3));
        Trait region = MakeTrait("Region", TraitChange.Never, ("North", 40), ("Centre", 35), ("Coast", 25));

        Party left = MakeParty("Socialists", 1);
        Party green = MakeParty("Greens", 2) with { From = At(society, 0.4) };
        Party liberal = MakeParty("Liberals", 3);
        Party right = MakeParty("Conservatives", 0);
        society = society with
        {
            People = 20_000_000, GroupSize = 10_000, Growth = 0.4, Turnout = 72,
            Traits = new List<Trait> { generation, work, faith, region }, Parties = new List<Party> { left, green, liberal, right },
        };
        society = Liking(society, left, ("Workers", 1), ("Owners", -2), ("Believers", -0.5), ("North", 0.5));
        society = Liking(society, green, (Everybody, -0.5), ("18 to 34", 1), ("65 and over", -1), ("Not religious", 0.5));
        society = Liking(society, liberal, (Everybody, -0.5), ("Middle class", 1), ("Owners", 0.5), ("Coast", 0.5));
        society = Liking(society, right, ("Owners", 1.5), ("Believers", 1), ("65 and over", 1), ("Workers", -0.5));
        society = Voting(society, ("18 to 34", -0.5), ("65 and over", 0.5));

        RuleGroup adults = new RuleGroup(RuleGroupKind.All, new List<VoterRule> { Is(generation, true, "Under 18") });
        OfficeElection parliament = new OfficeElection(SocietyBook.NewId("el"), "Parliament")
        {
            Governs = true, Laws = new List<ElectionLaw> { new ElectionLaw { TermYears = 4, Seats = 300, Threshold = 5, WhoVotes = adults } },
        };
        OfficeElection president = new OfficeElection(SocietyBook.NewId("el"), "President")
        {
            Laws = new List<ElectionLaw> { new ElectionLaw { TermYears = 5, Seats = 1, System = VotingSystem.OneWinnerTwoRounds, WhoVotes = adults } },
        };
        return society with { Elections = new List<OfficeElection> { parliament, president } };
    }

    private static Society CenturyOfReforms(Society society)
    {
        Trait sex = MakeTrait("Sex", TraitChange.Never, ("Men", 50), ("Women", 50));
        Trait generation = MakeAges(("Under 21", 45, 21), ("21 to 50", 40, 30), ("Over 50", 15, 15));
        Trait wealth = MakeTrait("Wealth", TraitChange.ByChance, ("Rich", 4), ("Comfortable", 21), ("Poor", 75));
        wealth = Moving(wealth, ("Poor", "Comfortable", 0.8), ("Comfortable", "Poor", 1.2), ("Comfortable", "Rich", 0.2), ("Rich", "Comfortable", 0.8));
        Trait place = MakeTrait("Place", TraitChange.ByChance, ("Villages", 80), ("Towns", 20));
        place = Moving(place, ("Villages", "Towns", 0.8), ("Towns", "Villages", 0.2));

        Party conservative = MakeParty("Conservatives", 0);
        Party liberal = MakeParty("Liberals", 3);
        Party labour = MakeParty("Workers' League", 1) with { From = At(society, 0.5) };
        society = society with
        {
            People = 10_000_000, GroupSize = 1_000, Growth = 0.8, Turnout = 70,
            Traits = new List<Trait> { sex, generation, wealth, place }, Parties = new List<Party> { labour, liberal, conservative },
        };
        society = Liking(society, conservative, ("Rich", 1), ("Villages", 1), ("Over 50", 0.5), ("Poor", -0.5));
        society = Liking(society, liberal, ("Comfortable", 1), ("Towns", 1));
        society = Liking(society, labour, ("Poor", 1), ("Rich", -3), ("Comfortable", -1), ("Towns", 1), ("Villages", -1));

        VoterRule grown = Is(generation, true, "Under 21");
        VoterRule men = Is(sex, false, "Men");
        ElectionLaw first = new ElectionLaw
        {
            TermYears = 5, Seats = 400, System = VotingSystem.DistrictsOneRound,
            WhoVotes = new RuleGroup(RuleGroupKind.All, new List<VoterRule> { men, grown, Is(wealth, false, "Rich") }),
        };
        ElectionLaw allMen = first with { From = At(society, 0.45), WhoVotes = new RuleGroup(RuleGroupKind.All, new List<VoterRule> { men, grown }) };
        ElectionLaw all = allMen with { From = At(society, 0.85), System = VotingSystem.Proportional, WhoVotes = new RuleGroup(RuleGroupKind.All, new List<VoterRule> { grown }) };
        OfficeElection parliament = new OfficeElection(SocietyBook.NewId("el"), "Parliament") { Governs = true, Laws = new List<ElectionLaw> { first, allMen, all } };
        return society with { Elections = new List<OfficeElection> { parliament } };
    }

    private static Society EstatesOfAKingdom(Society society)
    {
        Trait estate = MakeTrait("Estate", TraitChange.Never, ("Clergy", 2), ("Nobles", 3), ("Townspeople", 15), ("Peasants", 80));
        Trait generation = MakeAges(("Children", 38, 15), ("Adults", 48, 35), ("Elders", 14, 12));
        Trait land = MakeTrait("Land", TraitChange.ByChance, ("Owns land", 25), ("Owns nothing", 75));
        land = SocietyEditing.StartsVaryingWith(land, estate);
        foreach ((string name, double owners) in new[] { ("Clergy", 60.0), ("Nobles", 95.0), ("Townspeople", 30.0), ("Peasants", 15.0) })
        {
            NumberTable starts = land.Starts.With(NumberTable.Key(IdOf(estate, name), land.Values[0].Id), owners);
            land = land with { Starts = starts.With(NumberTable.Key(IdOf(estate, name), land.Values[1].Id), 100 - owners) };
        }

        land = Moving(land, ("Owns land", "Owns nothing", 0.5), ("Owns nothing", "Owns land", 0.2));
        Party court = MakeParty("Friends of the Crown", 0);
        Party church = MakeParty("Church party", 5);
        Party reform = MakeParty("Party of the Charters", 2);
        society = society with
        {
            People = 2_000_000, GroupSize = 500, Growth = 0.1, Turnout = 60, Swings = 4, Institutes = 0,
            Traits = new List<Trait> { estate, generation, land }, Parties = new List<Party> { reform, church, court },
        };
        society = Liking(society, court, ("Nobles", 1), ("Owns land", 0.5));
        society = Liking(society, church, ("Clergy", 2.5), ("Peasants", 1), ("Elders", 0.5));
        society = Liking(society, reform, ("Townspeople", 1.5), ("Owns nothing", 0.5), ("Clergy", -1));

        VoterRule highBorn = Is(estate, false, "Clergy", "Nobles");
        VoterRule either = new RuleGroup(RuleGroupKind.Any, new List<VoterRule> { highBorn, Is(land, false, "Owns land") });
        ElectionLaw law = new ElectionLaw
        {
            TermYears = 7, Seats = 120, SeatsByTrait = estate.Id, Sharing = SeatSharing.Same,
            WhoVotes = new RuleGroup(RuleGroupKind.All, new List<VoterRule> { Is(generation, true, "Children"), either }),
        };
        OfficeElection estates = new OfficeElection(SocietyBook.NewId("el"), "Estates") { Governs = true, Laws = new List<ElectionLaw> { law } };
        return society with { Elections = new List<OfficeElection> { estates } };
    }

    private static Society AlmostEmpty(Society society)
    {
        Trait place = MakeTrait("Place", TraitChange.Never, ("Villages", 70), ("Towns", 30));
        society = society with
        {
            Traits = new List<Trait> { place }, Parties = new List<Party> { MakeParty("First party", 0), MakeParty("Second party", 1) },
        };
        return society with { Elections = new List<OfficeElection> { new OfficeElection(SocietyBook.NewId("el"), "Council") { Governs = true } } };
    }

    // ---- Small helpers that let the societies above be read like a description ----

    private static Trait MakeTrait(string name, TraitChange change, params (string Name, double Share)[] values)
    {
        List<TraitValue> made = new List<TraitValue>();
        NumberTable starts = NumberTable.Empty;
        foreach ((string valueName, double share) in values)
        {
            TraitValue value = new TraitValue(SocietyBook.NewId("tv"), valueName) { Colour = ElectionColours.At(made.Count) };
            made.Add(value);
            starts = starts.With(NumberTable.Key(Everybody, value.Id), share);
        }

        return new Trait(SocietyBook.NewId("tr"), name) { Change = change, Values = made, Starts = starts };
    }

    private static Trait MakeAges(params (string Name, double Share, double Years)[] ages)
    {
        Trait trait = MakeTrait("Generation", TraitChange.Ages, Array.ConvertAll(ages, age => (age.Name, age.Share)));
        List<TraitValue> values = new List<TraitValue>();
        for (int i = 0; i < ages.Length; i++)
        {
            values.Add(trait.Values[i] with { Years = ages[i].Years });
        }

        return trait with { Values = values };
    }

    // The chances of changing at each cycle, in percent, for everybody.
    private static Trait Moving(Trait trait, params (string From, string To, double Percent)[] moves)
    {
        NumberTable table = trait.Moves;
        foreach ((string from, string to, double percent) in moves)
        {
            table = table.With(NumberTable.Key(Everybody, IdOf(trait, from), IdOf(trait, to)), percent);
        }

        return trait with { Moves = table };
    }

    private static Party MakeParty(string name, int colour)
    {
        return new Party(SocietyBook.NewId("pa"), name) { Colour = ElectionColours.At(colour) };
    }

    private static Society Liking(Society society, Party party, params (string Value, double Points)[] leanings)
    {
        return Leaning(society, party.Id, leanings);
    }

    private static Society Voting(Society society, params (string Value, double Points)[] leanings)
    {
        return Leaning(society, Society.TurnoutKey, leanings);
    }

    private static Society Leaning(Society society, string key, (string Value, double Points)[] leanings)
    {
        NumberTable table = society.Leanings;
        foreach ((string name, double points) in leanings)
        {
            string valueId = Everybody;
            foreach (Trait trait in society.Traits)
            {
                valueId = new List<TraitValue>(trait.Values).Find(value => value.Name == name)?.Id ?? valueId;
            }

            table = table.With(NumberTable.Key(key, valueId), points);
        }

        return society with { Leanings = table };
    }

    private static RuleIs Is(Trait trait, bool isNot, params string[] values)
    {
        return new RuleIs(trait.Id, Array.ConvertAll(values, name => IdOf(trait, name)), isNot);
    }

    private static string IdOf(Trait trait, string valueName)
    {
        return new List<TraitValue>(trait.Values).Find(value => value.Name == valueName)?.Id
            ?? throw new ArgumentException("No value '" + valueName + "' in " + trait.Name + ".");
    }

    // The year at a part (0 to 1) of the way from the start to the end, without decimals.
    private static double At(Society society, double part)
    {
        return Math.Round(society.Start + ((society.End - society.Start) * part));
    }
}
