// Likings.cs
//
// WHAT: how much each kind of people likes each party because of the user's grid
// of leanings, and how likely it is to go and vote. What moves with the years
// (mood, wear of power, waves) is added in Opinion.cs.
//
// WHY ONLY THE PARTIES THAT EXIST THIS YEAR: a country may have hundreds of parties
// in its history and only eight at a time. With 20,000 kinds of people, a table of
// all of them would be forty times larger, and the simulation forty times slower.
// Everything that goes by kind therefore has one column per party PRESENT.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>What each kind of people likes, from the leanings (see the file header).</summary>
internal sealed class Likings
{
    private Society society;  // with the settings of the year reached (SettingsInTime)
    private readonly Kinds kinds;
    private readonly double[][] leanings;  // of everybody, then of each value of each trait: [party or "go and vote"][place]
    private readonly double[][] factors;   // the same places, for followed people: e to the power of each leaning
    private double startingOdds;
    private List<(int Party, double Part)>[] sources = Array.Empty<List<(int, double)>>();  // for each party present: itself, and those that joined it

    /// <summary>Works out the likings of the first year.</summary>
    /// <param name="society">The society.</param>
    /// <param name="kinds">Its kinds of people.</param>
    public Likings(Society society, Kinds kinds)
    {
        this.society = society;
        this.kinds = kinds;
        int parties = society.Parties.Count;
        Turnout = new double[kinds.Count];
        leanings = new double[parties + 1][];
        factors = new double[parties + 1][];
        ReadLeanings();
        Present = PresentAt(society.Start);
        sources = SourcesAt(society.Start);
        WorkOutAll();
    }

    /// <summary>The places (in Society.Parties) of the parties that exist this year, in their order.</summary>
    public int[] Present { get; private set; }

    /// <summary>The weights: [kind * number of parties present + place in <see cref="Present"/>].</summary>
    public double[] Weights { get; private set; } = Array.Empty<double>();

    /// <summary>The chance that each kind goes to vote, before the law.</summary>
    public double[] Turnout { get; }

    /// <summary>Moves on to a year: the parties founded and dissolved since then come and go, and the leanings written for some years move.</summary>
    /// <param name="year">The year.</param>
    /// <param name="settings">The society with its settings of that year.</param>
    public void MoveTo(double year, Society settings)
    {
        // Without a leaning written for a later year, or after the last one, the table is the same: nothing is then worked out again.
        bool haveMoved = !ReferenceEquals(settings.Leanings, society.Leanings) || settings.Turnout != society.Turnout;
        society = settings;
        if (haveMoved)
        {
            ReadLeanings();
        }

        int[] now = PresentAt(year);
        if (haveMoved || !now.SequenceEqual(Present))
        {
            Present = now;  // a party that joins another one ends, so this list changes too
            sources = SourcesAt(year);
            WorkOutAll();
        }
    }

    /// <summary>Works out what one kind of people likes, from its values: at the start, and when followed people have changed.</summary>
    /// <param name="kind">The kind.</param>
    public void WorkOut(int kind)
    {
        for (int i = 0; i < Present.Length; i++)
        {
            double weight = 0;
            foreach ((int party, double part) in sources[i])
            {
                weight += part * LikingOf(party, kind);
            }

            Weights[(kind * Present.Length) + i] = weight;
        }

        double odds = startingOdds * LikingOf(society.Parties.Count, kind);
        Turnout[kind] = odds / (1 + odds);
    }

    private void ReadLeanings()
    {
        startingOdds = Odds(society.Turnout / 100);
        for (int p = 0; p < leanings.Length; p++)
        {
            leanings[p] = LeaningsOf(p < society.Parties.Count ? society.Parties[p].Id : Society.TurnoutKey);
            factors[p] = Array.ConvertAll(leanings[p], leaning => PlainNumbers.Exp(Opinion.PointOfLeaning * leaning));
        }
    }

    private void WorkOutAll()
    {
        Weights = new double[kinds.Count * Present.Length];
        for (int kind = 0; kind < kinds.Count; kind++)
        {
            WorkOut(kind);
        }
    }

    // Whose supporters each party present has (JoinedParties.cs).
    private List<(int Party, double Part)>[] SourcesAt(double year)
    {
        List<Party> parties = new List<Party>(society.Parties);
        return Array.ConvertAll(Present, p => JoinedParties.With(society, parties[p], year).ConvertAll(one => (parties.IndexOf(one.Party), one.Part)));
    }

    private int[] PresentAt(double year)
    {
        List<int> present = new List<int>();
        for (int p = 0; p < society.Parties.Count; p++)
        {
            if (society.Parties[p].ExistsAt(year))
            {
                present.Add(p);
            }
        }

        return present.ToArray();
    }

    // The leaning of everybody plus those of the kind's values, then e to the power of the sum.
    //
    // WHY TWO WAYS: followed people are worked out again at every cycle, and multiplying
    // the ready-made powers (e^(a+b) = e^a * e^b) is about ten times faster. The other way
    // stays for the countries whose kinds are counted: the last digit may differ, and the
    // histories of maps already saved must not change.
    private double LikingOf(int party, int kind)
    {
        bool isReady = kinds.AreFollowed;
        double[] numbers = isReady ? factors[party] : leanings[party];
        double result = numbers[0];
        int first = 1;  // the place of the trait's first value
        for (int t = 0; t < kinds.Traits.Count; t++)
        {
            if (kinds.Traits[t].Values.Count > 0)
            {
                double number = numbers[first + kinds.ValueOf(kind, t)];
                result = isReady ? result * number : result + number;
                first += kinds.Traits[t].Values.Count;
            }
        }

        return isReady ? result : PlainNumbers.Exp(Opinion.PointOfLeaning * result);
    }

    // The leanings towards one party in a plain list: looking them up by name for 20,000 rows would take too long.
    private double[] LeaningsOf(string party)
    {
        List<double> found = new List<double> { society.Leanings.Of(NumberTable.Key(party, "")) };
        foreach (Trait trait in kinds.Traits)
        {
            foreach (TraitValue value in trait.Values)
            {
                found.Add(society.Leanings.Of(NumberTable.Key(party, value.Id)));
            }
        }

        return found.ToArray();
    }

    // 0.75 gives 3 (three go for one who stays); never infinite.
    private static double Odds(double chance)
    {
        chance = Math.Clamp(chance, 0, 0.9999);
        return chance / (1 - chance);
    }
}
