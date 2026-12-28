// Opinion.cs
//
// WHAT: how much each kind of people likes each party, and how it moves.
//
// THE CHOICE OF A VOTE is the "multinomial logit" (Daniel McFadden, 1974, the
// usual model of voting studies): each party has a WEIGHT for a kind of people,
// and the chance of voting for it is its weight divided by the sum of all. The
// weight is e to the power of a sum:
//     0.7 * (leaning of everybody + leanings of the person's values)  [the user's grid]
//   + mood of the country towards the party                           [luck]
//   - wear of power                                                   [when it governs]
//   + waves: scandals, successes, groups changing side, written events.
// One point of leaning therefore doubles a party's chances (e^0.7 = 2.01), and
// the strongest leaning, 3, multiplies them by 8.
//
// WHY MOOD AND WAVES MATTER (agreed with the project owner): if each group of
// people voted by its own luck only, a million little lucks would cancel out,
// and every election would give the same result. Here luck moves everybody, or
// a whole kind of people, at once.
//
// THE NUMBERS BELOW are chosen by hand so that a party moves by about 6 points
// between two elections at the usual level (3 of 10), 3 points at level 1 and 16
// at level 10 (measured on the ready-made "Modern democracy", 39 histories).
// They are not measured from real elections.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The opinion of the people, as weights of each party for each kind (see the file header).</summary>
internal sealed class Opinion
{
    /// <summary>What one point of leaning adds to the sum.</summary>
    public const double PointOfLeaning = 0.7;

    private const double SwingPerLevel = 0.025;    // spread of the mood in one year, for each level of Swings
    private const double MoodFading = 0.15;        // the part of the mood that fades each year
    private const double WaveFading = 0.25;        // the same for a wave: about half is left after 3 years
    private const double SurprisePerLevel = 0.04;  // events per year, for each level of Surprises
    private const double WearPerLevel = 0.015;     // wear of a year of power, for each level of WearOfPower
    private const double WearFading = 0.2;
    private const double MostWear = 2;

    // A wave of opinion: for one party, among everybody (Trait below 0) or the people with one value.
    private sealed record Wave(int Party, int Trait, int Value, double Size);

    private readonly Society society;
    private readonly Kinds kinds;
    private readonly double[] fixedWeights;  // from the leanings: [kind * parties + party]
    private readonly double[][] leanings;    // of everybody, then of each value of each trait: [party or "go and vote"][place]
    private readonly double[][] factors;     // the same places, for followed people: e to the power of each leaning
    private readonly double startingOdds;
    private readonly double[] turnout;       // chance of voting of each kind, before the law
    private readonly double[] mood;
    private readonly double[] wear;
    private readonly List<Wave> waves = new List<Wave>();
    private readonly HashSet<string> eventsPast = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Works out the opinion at the start.</summary>
    /// <param name="society">The society.</param>
    /// <param name="kinds">Its kinds of people.</param>
    public Opinion(Society society, Kinds kinds)
    {
        this.society = society;
        this.kinds = kinds;
        int parties = society.Parties.Count;
        mood = new double[parties];
        wear = new double[parties];
        fixedWeights = new double[kinds.Count * parties];
        turnout = new double[kinds.Count];
        startingOdds = Odds(society.Turnout / 100);
        leanings = new double[parties + 1][];
        factors = new double[parties + 1][];
        for (int p = 0; p <= parties; p++)
        {
            leanings[p] = LeaningsOf(p < parties ? society.Parties[p].Id : Society.TurnoutKey);
            factors[p] = Array.ConvertAll(leanings[p], leaning => PlainNumbers.Exp(PointOfLeaning * leaning));
        }

        for (int kind = 0; kind < kinds.Count; kind++)
        {
            WorkOut(kind);
        }
    }

    /// <summary>Works out what one kind of people likes, from its values: at the start, and when followed people have changed.</summary>
    /// <param name="kind">The kind.</param>
    public void WorkOut(int kind)
    {
        int parties = society.Parties.Count;
        for (int p = 0; p < parties; p++)
        {
            fixedWeights[(kind * parties) + p] = LikingOf(p, kind);
        }

        double odds = startingOdds * LikingOf(parties, kind);
        turnout[kind] = odds / (1 + odds);
    }

    /// <summary>The chance that each kind goes to vote.</summary>
    /// <param name="compulsory">True when voting is a duty: of 20 people who would have stayed at home, one still does.</param>
    /// <returns>One chance per kind, from 0 to 1.</returns>
    public double[] TurnoutUnder(bool compulsory)
    {
        if (!compulsory)
        {
            return turnout;
        }

        double[] higher = new double[turnout.Length];
        for (int kind = 0; kind < turnout.Length; kind++)
        {
            higher[kind] = 1 - ((1 - turnout[kind]) / 20);
        }

        return higher;
    }

    /// <summary>Lets one cycle pass.</summary>
    /// <param name="cycle">The cycle that begins.</param>
    /// <param name="governing">For each party, whether it governs.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>The events that happened.</returns>
    public List<HistoryEvent> Pass(int cycle, bool[] governing, Luck luck)
    {
        double years = society.CycleYears;
        double year = ElectionHistory.YearOf(society, cycle);
        double moodKept = PlainNumbers.Exp(-MoodFading * years);
        double wearKept = PlainNumbers.Exp(-WearFading * years);
        double waveKept = PlainNumbers.Exp(-WaveFading * years);
        for (int p = 0; p < mood.Length; p++)
        {
            mood[p] = (mood[p] * moodKept) + (society.Swings * SwingPerLevel * Math.Sqrt(years) * luck.Bell());
            wear[p] = governing[p] ? Math.Min(MostWear, wear[p] + (society.WearOfPower * WearPerLevel * years)) : wear[p] * wearKept;
        }

        for (int i = 0; i < waves.Count; i++)
        {
            waves[i] = waves[i] with { Size = waves[i].Size * waveKept };
        }

        waves.RemoveAll(wave => Math.Abs(wave.Size) < 0.01);
        List<HistoryEvent> happened = WrittenEvents(cycle, year);
        double chance = 1 - PlainNumbers.Exp(-society.Surprises * SurprisePerLevel * years);
        if (society.Parties.Count > 0 && luck.Fraction() < chance)
        {
            HistoryEvent? surprise = Surprise(cycle, year, luck);
            if (surprise != null)
            {
                happened.Add(surprise);
            }
        }

        return happened;
    }

    /// <summary>The weight of each party for each kind of people in a year.</summary>
    /// <param name="year">The year: parties that do not exist weigh 0.</param>
    /// <param name="lastMinute">Draws for the last days before an election; null for an ordinary day.</param>
    /// <returns>The weights: [kind * number of parties + party].</returns>
    public double[] WeightsAt(double year, Luck? lastMinute)
    {
        int parties = society.Parties.Count;
        double[] weights = (double[])fixedWeights.Clone();
        for (int p = 0; p < parties; p++)
        {
            double sum = mood[p] - wear[p];
            sum += lastMinute == null ? 0 : society.Swings * SwingPerLevel * 0.5 * lastMinute.Bell();
            double factor = society.Parties[p].ExistsAt(year) ? PlainNumbers.Exp(sum) : 0;
            for (int kind = 0; kind < kinds.Count; kind++)
            {
                weights[(kind * parties) + p] *= factor;
            }
        }

        foreach (Wave wave in waves)
        {
            double factor = PlainNumbers.Exp(wave.Size);
            for (int kind = 0; kind < kinds.Count; kind++)
            {
                if (wave.Trait < 0 || kinds.ValueOf(kind, wave.Trait) == wave.Value)
                {
                    weights[(kind * parties) + wave.Party] *= factor;
                }
            }
        }

        return weights;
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

        return isReady ? result : PlainNumbers.Exp(PointOfLeaning * result);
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

    private List<HistoryEvent> WrittenEvents(int cycle, double year)
    {
        List<HistoryEvent> happened = new List<HistoryEvent>();
        foreach (OpinionEvent one in society.Events)
        {
            int party = new List<Party>(society.Parties).FindIndex(p => p.Id == one.PartyId);
            if (party < 0 || one.Year > year || one.Year <= society.Start - society.CycleYears || !eventsPast.Add(one.Id))
            {
                continue;
            }

            int trait = kinds.TraitIndex(one.OnlyTrait);
            int value = trait < 0 ? -1 : kinds.Traits[trait].IndexOf(one.OnlyValue);
            waves.Add(new Wave(party, value < 0 ? -1 : trait, value, one.Strength * PointOfLeaning));
            happened.Add(new HistoryEvent(cycle, year, one.Name, one.PartyId, one.Strength > 0, true));
        }

        return happened;
    }

    // Half of the surprises are scandals, a quarter successes, a quarter a kind of people that changes side.
    private HistoryEvent? Surprise(int cycle, double year, Luck luck)
    {
        List<int> present = new List<int>();
        for (int p = 0; p < society.Parties.Count; p++)
        {
            if (society.Parties[p].ExistsAt(year))
            {
                present.Add(p);
            }
        }

        if (present.Count == 0)
        {
            return null;
        }

        int party = present[luck.Below(present.Count)];
        Party who = society.Parties[party];
        double size = 0.2 + (0.5 * luck.Fraction());  // roughly 5 to 16 points of a party at 40 %
        double sort = luck.Fraction();
        List<int> traits = TraitsWithSeveralValues();
        if (sort >= 0.75 && traits.Count > 0)
        {
            int trait = traits[luck.Below(traits.Count)];
            int value = luck.Below(kinds.Traits[trait].Values.Count);
            bool towards = luck.Fraction() < 0.5;
            waves.Add(new Wave(party, trait, value, towards ? size : -size));
            string text = kinds.Traits[trait].Values[value].Name + (towards ? " move towards " : " move away from ") + who.Name;
            return new HistoryEvent(cycle, year, text, who.Id, towards, false);
        }

        bool scandal = sort < 0.5;
        waves.Add(new Wave(party, -1, 0, scandal ? -size : size));
        return new HistoryEvent(cycle, year, (scandal ? "Scandal: " : "Success: ") + who.Name, who.Id, !scandal, false);
    }

    private List<int> TraitsWithSeveralValues()
    {
        List<int> found = new List<int>();
        for (int t = 0; t < kinds.Traits.Count; t++)
        {
            if (kinds.Traits[t].Values.Count > 1)
            {
                found.Add(t);
            }
        }

        return found;
    }
}
