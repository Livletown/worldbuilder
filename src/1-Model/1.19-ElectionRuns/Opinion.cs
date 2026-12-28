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
using System.Linq;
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

    private Society society;  // with the settings of the year reached (SettingsInTime)
    private readonly Kinds kinds;
    private readonly PartyLuck moodLuck;
    private readonly PartyLuck lastDaysLuck;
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
        moodLuck = new PartyLuck(society, "mood");
        lastDaysLuck = new PartyLuck(society, "lastdays");
        Likings = new Likings(society, kinds);
    }

    /// <summary>What the leanings alone give, and which parties are present.</summary>
    public Likings Likings { get; }

    /// <summary>The chance that each kind goes to vote.</summary>
    /// <param name="compulsory">True when voting is a duty: of 20 people who would have stayed at home, one still does.</param>
    /// <returns>One chance per kind, from 0 to 1.</returns>
    public double[] TurnoutUnder(bool compulsory)
    {
        double[] turnout = Likings.Turnout;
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
    /// <param name="settings">The society with its settings of that year.</param>
    /// <param name="governing">For each party, whether it governs; a new party takes over the power of those it replaces.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>The events that happened.</returns>
    public List<HistoryEvent> Pass(int cycle, Society settings, bool[] governing, Luck luck)
    {
        society = settings;
        double years = society.CycleYears;
        double year = ElectionHistory.YearOf(society, cycle);
        double moodKept = PlainNumbers.Exp(-MoodFading * years);
        double wearKept = PlainNumbers.Exp(-WearFading * years);
        double waveKept = PlainNumbers.Exp(-WaveFading * years);
        Likings.MoveTo(year, settings);
        PassOnToNewParties(year, governing);
        double[] swings = moodLuck.Bells(luck, cycle);
        for (int p = 0; p < mood.Length; p++)
        {
            mood[p] = (mood[p] * moodKept) + (society.Swings * SwingPerLevel * Math.Sqrt(years) * swings[p]);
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

    /// <summary>The weight of each party present for each kind of people in the cycle reached.</summary>
    /// <param name="cycle">The cycle.</param>
    /// <param name="isLastDay">True for the day of an election, when the last days have changed some minds; false for an ordinary day.</param>
    /// <returns>The weights: [kind * number of parties present + place in Likings.Present].</returns>
    public double[] WeightsAt(int cycle, bool isLastDay)
    {
        int[] present = Likings.Present;
        double[] weights = (double[])Likings.Weights.Clone();
        double[]? minds = isLastDay ? lastDaysLuck.Bells(Luck.For(society.Seed, "lastdays", cycle), cycle) : null;
        for (int i = 0; i < present.Length; i++)
        {
            int p = present[i];
            double sum = mood[p] - wear[p];
            sum += minds == null ? 0 : society.Swings * SwingPerLevel * 0.5 * minds[p];
            double factor = PlainNumbers.Exp(sum);
            for (int kind = 0; kind < kinds.Count; kind++)
            {
                weights[(kind * present.Length) + i] *= factor;
            }
        }

        foreach (Wave wave in waves)
        {
            int place = Array.IndexOf(present, wave.Party);
            double factor = PlainNumbers.Exp(wave.Size);
            for (int kind = 0; place >= 0 && kind < kinds.Count; kind++)
            {
                if (wave.Trait < 0 || kinds.ValueOf(kind, wave.Trait) == wave.Value)
                {
                    weights[(kind * present.Length) + place] *= factor;
                }
            }
        }

        return weights;
    }

    // A party that replaces others begins as they were: with their mood, their wear of power and their waves
    // (the average of them, when several merge). It also governs if one of them did, until the next election.
    private void PassOnToNewParties(double year, bool[] governing)
    {
        double before = year - society.CycleYears;
        for (int p = 0; p < mood.Length; p++)
        {
            Party party = society.Parties[p];
            if (party.Replaces.Count == 0 || !party.ExistsAt(year) || party.ExistsAt(before))
            {
                continue;
            }

            List<int> old = new List<int>();
            AddForerunners(party, before, old, new HashSet<string>(StringComparer.Ordinal) { party.Id });
            if (old.Count > 0)
            {
                mood[p] = old.Average(one => mood[one]);
                wear[p] = old.Average(one => wear[one]);
                governing[p] = old.Exists(one => governing[one]);
                foreach (Wave wave in waves.FindAll(one => old.Contains(one.Party)))
                {
                    waves.Add(wave with { Party = p, Size = wave.Size / old.Count });
                }
            }
        }
    }

    // The parties of the cycle before that a party comes from. One that began and ended between two cycles was
    // never seen: those before it are looked for instead.
    private void AddForerunners(Party party, double before, List<int> found, HashSet<string> seen)
    {
        for (int other = 0; other < mood.Length; other++)
        {
            Party old = society.Parties[other];
            if (!new List<string>(party.Replaces).Contains(old.Id) || !seen.Add(old.Id))
            {
                continue;
            }

            if (old.ExistsAt(before))
            {
                found.Add(other);
            }
            else if (old.From > before)
            {
                AddForerunners(old, before, found, seen);
            }
        }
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
