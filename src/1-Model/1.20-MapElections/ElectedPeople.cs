// ElectedPeople.cs
//
// WHAT: turns the seats won at each election into people: who sits, for which
// party, from when to when. At each election, three sitting members out of four
// stand again; those whose party keeps enough seats are elected again, and new
// people take the other seats. (The share is a plain choice of this app: real
// parliaments go from less than half to nine out of ten.)
//
// MADE-UP LIVES: a new member is 28 to 60 years old, stops at 80, and never dies
// in office: a death would need an election of its own between two others.
//
// SEATS ALREADY TAKEN: people the user put in the office by hand stay there; the
// elected people share the seats left, taken from the parties with the most.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MapElections;

/// <summary>One elected person, and the time they sit without a break.</summary>
internal sealed class Member
{
    /// <summary>The person.</summary>
    public required Character Person { get; init; }

    /// <summary>Their party.</summary>
    public required string PartyId { get; init; }

    /// <summary>The year they were first elected.</summary>
    public required double Start { get; init; }

    /// <summary>The year their last term ends.</summary>
    public double End { get; set; }
}

/// <summary>Makes the people elected to one office (see the file header).</summary>
internal sealed class ElectedPeople
{
    private const int StandAgainPercent = 75;
    private const double OldestMember = 80;

    private readonly SeededRandom random;
    private readonly int womenPercent;
    private readonly Func<Sex, SeededRandom, string> nameOf;
    private readonly Func<string> newId;
    private readonly List<Member> members = new List<Member>();

    /// <summary>Prepares the making.</summary>
    /// <param name="random">The luck: the same number gives the same people.</param>
    /// <param name="womenPercent">How many women among 100.</param>
    /// <param name="nameOf">Gives a name.</param>
    /// <param name="newId">Gives the ID of a new person; a mark is added to it (EarlierPeople.cs).</param>
    public ElectedPeople(SeededRandom random, int womenPercent, Func<Sex, SeededRandom, string> nameOf, Func<string> newId)
    {
        this.random = random;
        this.womenPercent = womenPercent;
        this.nameOf = nameOf;
        this.newId = newId;
    }

    /// <summary>Everyone elected so far.</summary>
    public IReadOnlyList<Member> Members
    {
        get { return members; }
    }

    /// <summary>Fills the seats of one election.</summary>
    /// <param name="outcome">The election.</param>
    /// <param name="until">The year of the next one.</param>
    /// <param name="taken">Seats already held by people the user chose.</param>
    public void Elect(ElectionOutcome outcome, double until, int taken)
    {
        List<Member> sitting = members.FindAll(member => member.End == outcome.Year);
        foreach (KeyValuePair<string, int> seats in SeatsLeft(outcome, taken))
        {
            int left = seats.Value;
            foreach (Member member in sitting)
            {
                bool canStay = member.Person.Death.Number > until && outcome.Year - member.Person.Birth.Number < OldestMember;
                if (left > 0 && member.PartyId == seats.Key && canStay && random.Chance(StandAgainPercent))
                {
                    member.End = until;
                    left--;
                }
            }

            for (; left > 0; left--)
            {
                members.Add(NewMember(seats.Key, outcome.Year, until));
            }
        }
    }

    // The seats of each party once those already taken are left out.
    private static List<KeyValuePair<string, int>> SeatsLeft(ElectionOutcome outcome, int taken)
    {
        List<KeyValuePair<string, int>> seats = new List<KeyValuePair<string, int>>();
        foreach (PartyScore score in outcome.Scores)
        {
            seats.Add(new KeyValuePair<string, int>(score.PartyId, score.Seats));
        }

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

    private Member NewMember(string partyId, double year, double until)
    {
        Sex sex = random.Chance(womenPercent) ? Sex.Female : Sex.Male;
        double birth = Math.Floor(year) - random.Between(28, 60);
        double death = Math.Max(birth + random.Between(60, 90), Math.Ceiling(until) + random.Between(1, 15));
        string name = nameOf(sex, random);
        Character person = new Character(newId() + "-" + EarlierPeople.MarkOf(name, sex, birth, death), name)
        {
            Sex = sex, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, ""),
        };
        return new Member { Person = person, PartyId = partyId, Start = year, End = until };
    }
}
