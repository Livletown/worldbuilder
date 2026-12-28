// ElectedPeople.cs
//
// WHAT: turns the seats won at each election into people: who sits, for which
// party, from when to when. At each election, three sitting members out of four
// stand again; those whose party keeps enough seats are elected again, and new
// people take the other seats. (The share is a plain choice of this app: real
// parliaments go from less than half to nine out of ten.)
//
// WHAT THEY ARE (a noble, a Catholic, of the north) comes from the simulation, which
// drew a kind of person for each seat (SeatWinners.cs, MemberTraits.cs). A member whom
// a new law no longer lets sit does not stand again; where seats are drawn by lot,
// nobody does.
//
// THE SEAT OF A REGION goes to a member again only when they are of this region. After a
// reform that shares the seats by another trait, their own value of this trait counts.
//
// MADE-UP LIVES: a new member has the age drawn for them, or is 28 to 60 years old in
// a country without ages, does not stand again after four fifths of the longest life (80
// years), and never dies in office: a death would need an election of its own.
//
// WHO SITS UNTIL WHEN is worked out before (SeatTerms.cs).
//
// SEATS ALREADY TAKEN: people the user put in the office by hand stay there; the
// elected people share the seats left, taken from the parties with the most.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MapElections;

/// <summary>One elected person, and the time they sit without a break.</summary>
internal sealed class Member
{
    /// <summary>The person.</summary>
    public required Character Person { get; init; }

    /// <summary>Their party.</summary>
    public required string PartyId { get; init; }

    /// <summary>The trait whose values were the regions when they were first elected; null without regions.</summary>
    public string? RegionTraitId { get; init; }

    /// <summary>The year they were first elected.</summary>
    public required double Start { get; init; }

    /// <summary>What they are: the kind of person drawn for their seat.</summary>
    public required ElectedGroup Kind { get; init; }

    /// <summary>The year their last term ends.</summary>
    public double End { get; set; }
}

/// <summary>Makes the people elected to one office (see the file header).</summary>
internal sealed class ElectedPeople
{
    private const int StandAgainPercent = 75;
    private const double OldestMember = 0.8;  // of the longest life

    private const int YoungestNew = 28;
    private const int OldestNew = 60;

    private readonly MemberTraits traits;
    private readonly SeededRandom random;
    private readonly int womenPercent;
    private readonly bool carryTraits;
    private readonly Func<Sex, SeededRandom, string> nameOf;
    private readonly Func<string> newId;
    private readonly List<Member> members = new List<Member>();

    /// <summary>Prepares the making.</summary>
    /// <param name="traits">Says what a person is.</param>
    /// <param name="random">The luck: the same number gives the same people.</param>
    /// <param name="womenPercent">How many women among 100.</param>
    /// <param name="carryTraits">Whether they get their traits as attributes.</param>
    /// <param name="nameOf">Gives a name.</param>
    /// <param name="newId">Gives the ID of a new person; a mark is added to it (EarlierPeople.cs).</param>
    public ElectedPeople(MemberTraits traits, SeededRandom random, int womenPercent, bool carryTraits, Func<Sex, SeededRandom, string> nameOf, Func<string> newId)
    {
        this.traits = traits;
        this.random = random;
        this.womenPercent = womenPercent;
        this.carryTraits = carryTraits;
        this.nameOf = nameOf;
        this.newId = newId;
    }

    /// <summary>Everyone elected so far.</summary>
    public IReadOnlyList<Member> Members
    {
        get { return members; }
    }

    /// <summary>Fills the seats of one term.</summary>
    /// <param name="term">The years, and the seats of each party.</param>
    /// <param name="taken">Seats already held by people the user chose.</param>
    /// <param name="winners">Whom the election drew; those named here leave it.</param>
    public void Elect(SeatTerm term, int taken, SeatWinners winners)
    {
        List<Member> sitting = members.FindAll(member => member.End == term.Start);
        foreach (KeyValuePair<string, int> seats in SeatsLeft(term, taken))
        {
            int left = seats.Value;
            foreach (Member member in sitting)
            {
                bool standsAgain = left > 0 && member.PartyId == seats.Key && CanStay(member, term) && random.Chance(StandAgainPercent);
                if (!standsAgain)
                {
                    continue;
                }

                bool isElected = winners.GiveBack(seats.Key, term.Part, RegionOf(member, term.Outcome.Law));
                if (isElected)
                {
                    member.End = term.End;
                    left--;
                }
            }

            for (; left > 0; left--)
            {
                members.Add(NewMember(seats.Key, term, winners.Next(seats.Key, term.Part)));
            }
        }
    }

    private bool CanStay(Member member, SeatTerm term)
    {
        double age = term.Start - (member.Person.Birth.Number ?? 0);
        ElectionLaw law = term.Outcome.Law;
        bool isAlive = member.End == term.Start && member.Person.Death.Number > term.End && age < OldestMember * traits.LongestLife;
        bool isAllowed = member.Kind.Values.Count == 0 || term.Outcome.NobodyCouldSit || traits.CanSit(law, member.Kind.Values, age);
        return isAlive && isAllowed && law.System != VotingSystem.ByLot;
    }

    // The place of the region a member can speak for under a law; -1 when the seats have no regions.
    private int RegionOf(Member member, ElectionLaw law)
    {
        string? trait = RegionTraitOf(law);
        if (trait == null || member.Kind.Values.Count == 0)
        {
            return -1;
        }

        return trait == member.RegionTraitId ? member.Kind.Region : member.Kind.Values[traits.PlaceOf(trait)];
    }

    // Null too when the law names a trait that is no longer there.
    private string? RegionTraitOf(ElectionLaw law)
    {
        bool hasRegions = !law.HasOneWinner && law.SeatsByTrait != null && traits.PlaceOf(law.SeatsByTrait) >= 0;
        return hasRegions ? law.SeatsByTrait : null;
    }

    // The seats of each party once those already taken are left out.
    private static List<KeyValuePair<string, int>> SeatsLeft(SeatTerm term, int taken)
    {
        List<KeyValuePair<string, int>> seats = new List<KeyValuePair<string, int>>(term.Seats);
        for (int i = 0; i < taken; i++)
        {
            int most = 0;
            for (int p = 1; p < seats.Count; p++)
            {
                most = seats[p].Value > seats[most].Value ? p : most;
            }

            if (seats.Count == 0 || seats[most].Value == 0)
            {
                break;
            }

            seats[most] = new KeyValuePair<string, int>(seats[most].Key, seats[most].Value - 1);
        }

        return seats;
    }

    // Without a kind (a party whose winners are all taken), only the age and the sex are made up.
    private Member NewMember(string partyId, SeatTerm term, ElectedGroup? drawn)
    {
        double year = term.Start;
        double until = term.End;
        ElectedGroup kind = drawn ?? new ElectedGroup(0, -1, Array.Empty<int>(), 1);
        bool isKnown = kind.Values.Count > 0;
        Sex? given = isKnown ? traits.SexOf(kind.Values) : null;
        Sex sex = given ?? (random.Chance(womenPercent) ? Sex.Female : Sex.Male);
        (int youngest, int oldest) = isKnown ? traits.AgesFor(kind.Values, YoungestNew, OldestNew) : (YoungestNew, OldestNew);
        int age = random.Between(youngest, oldest);
        if (isKnown && traits.AreTheOldest(kind.Values))
        {
            age = Math.Min(age, Math.Min(random.Between(youngest, oldest), random.Between(youngest, oldest)));  // among old people, few are very old
        }

        double birth = Math.Floor(year) - age;
        double lives = Math.Round(traits.LongestLife * random.Between(60, 90) / 100);
        double death = Math.Max(birth + lives, Math.Ceiling(until) + random.Between(1, 15));
        string name = nameOf(sex, random);
        List<CharacterValue> values = carryTraits && isKnown ? traits.ValuesFor(kind.Values) : new List<CharacterValue>();
        Character person = new Character(newId() + "-" + EarlierPeople.TraitsMarkOf(values) + EarlierPeople.MarkOf(name, sex, birth, death), name)
        {
            Sex = sex, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, ""), Values = values,
        };
        return new Member { Person = person, PartyId = partyId, Start = year, End = until, Kind = kind, RegionTraitId = RegionTraitOf(term.Outcome.Law) };
    }
}
