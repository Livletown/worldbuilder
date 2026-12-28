// ElectionRun.cs
//
// WHAT: runs a society from its first year to its last (README.md gives the
// order of a cycle), and answers "how many can vote?" without running it.
//
// WHEN AN ELECTION IS HELD: at the end of each term, so the first one comes one
// term after the start (the project owner's idea: a set of cycles, then an
// election). The term is that of the law in force; it is rounded to whole cycles.
//
// What comes out of a vote is put together in ElectionRunCount.cs.
//
// It may take some seconds for a large society, so the window runs it beside the
// app and can stop it.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Runs the simulation (see the file header).</summary>
public sealed partial class ElectionRun
{
    // What is noted about one election while the years pass.
    private sealed class Notes
    {
        public List<IReadOnlyList<double>> Opinion { get; } = new List<IReadOnlyList<double>>();

        public List<double> CanVote { get; } = new List<double>();

        public List<double> Turnout { get; } = new List<double>();

        public List<Poll> Polls { get; } = new List<Poll>();

        public List<ElectionOutcome> Outcomes { get; } = new List<ElectionOutcome>();

        public int LastElection { get; set; }

        public required Chamber Chamber { get; init; }

        // Who can vote under a law, worked out once per law.
        public Dictionary<ElectionLaw, bool[]> WhoFits { get; } = new Dictionary<ElectionLaw, bool[]>(ReferenceEqualityComparer.Instance);

        // Who can be elected under a law, in the same way.
        public Dictionary<ElectionLaw, bool[]> WhoSits { get; } = new Dictionary<ElectionLaw, bool[]>(ReferenceEqualityComparer.Instance);
    }

    private readonly Society society;
    private readonly SettingsInTime settings;
    private readonly Population people;
    private readonly Opinion opinion;
    private readonly List<Notes> notes = new List<Notes>();
    private readonly bool[] governing;
    private Society now;  // the society with its settings of the year reached

    private ElectionRun(Society society)
    {
        this.society = society;
        settings = new SettingsInTime(society);
        now = settings.At(society.Start);
        people = Population.AtStart(society);
        opinion = new Opinion(now, people.Kinds);
        governing = new bool[society.Parties.Count];
        foreach (OfficeElection _ in society.Elections)
        {
            notes.Add(new Notes { Chamber = new Chamber(society) });
        }
    }

    /// <summary>Runs a society.</summary>
    /// <param name="society">The society; <see cref="SocietyCheck.Problems"/> must be empty.</param>
    /// <param name="stop">Stops the run early.</param>
    /// <returns>The whole history. The same society always gives the same one.</returns>
    /// <exception cref="ArgumentException">When the society has a problem.</exception>
    /// <exception cref="OperationCanceledException">When it was stopped.</exception>
    public static ElectionHistory Of(Society society, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<string> problems = SocietyCheck.Problems(society);
        if (problems.Count > 0)
        {
            throw new ArgumentException(problems[0], nameof(society));
        }

        return new ElectionRun(society).Run(stop);
    }

    /// <summary>The share of the people who could vote at the start under a rule.</summary>
    /// <param name="society">The society.</param>
    /// <param name="rule">The rule.</param>
    /// <returns>From 0 to 1.</returns>
    public static double ShareWhoCanVote(Society society, RuleGroup rule)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(rule);
        Kinds kinds = Kinds.Of(society);
        return ShareOf(kinds, kinds.WhoFits(rule));
    }

    /// <summary>The share of the people who could be elected at the start under a law.</summary>
    /// <param name="society">The society.</param>
    /// <param name="law">The law.</param>
    /// <returns>From 0 to 1.</returns>
    public static double ShareWhoCanSit(Society society, ElectionLaw law)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(law);
        Kinds kinds = Kinds.Of(society);
        return ShareOf(kinds, WhoCanSit(society, kinds, law));
    }

    private static double ShareOf(Kinds kinds, bool[] fits)
    {
        double[] shares = Population.StartingShares(kinds);
        double sum = 0;
        for (int kind = 0; kind < shares.Length; kind++)
        {
            sum += fits[kind] ? shares[kind] : 0;
        }

        return Math.Min(1, sum);
    }

    /// <summary>The share of each value of each trait among everybody at the start.</summary>
    /// <param name="society">The society.</param>
    /// <returns>For each trait, one share per value, from 0 to 1.</returns>
    public static List<double[]> SharesAtStart(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<double[]> all = new List<double[]>();
        foreach (Trait trait in society.Traits)
        {
            all.Add(new double[trait.Values.Count]);
        }

        Kinds kinds = Kinds.Of(society);
        double[] shares = Population.StartingShares(kinds);
        for (int t = 0; t < all.Count; t++)
        {
            for (int kind = 0; kind < shares.Length && all[t].Length > 0; kind++)
            {
                all[t][kinds.ValueOf(kind, t)] += shares[kind];
            }
        }

        return all;
    }

    private ElectionHistory Run(CancellationToken stop)
    {
        int cycles = SocietyCheck.Cycles(society);
        List<double> count = new List<double>();
        List<HistoryEvent> events = new List<HistoryEvent>();
        List<List<IReadOnlyList<double>>> shares = new List<List<IReadOnlyList<double>>>();
        foreach (Trait _ in society.Traits)
        {
            shares.Add(new List<IReadOnlyList<double>>());
        }

        for (int cycle = 0; cycle <= cycles; cycle++)
        {
            stop.ThrowIfCancellationRequested();
            now = settings.At(ElectionHistory.YearOf(society, cycle));
            if (cycle > 0)
            {
                PeopleMoves.Pass(now, people, Luck.For(society.Seed, "moves", cycle));
                PeopleAges.Pass(now, people, Luck.For(society.Seed, "ages", cycle));
                FollowChanges();
                events.AddRange(opinion.Pass(cycle, now, governing, Luck.For(society.Seed, "opinion", cycle)));
            }

            count.Add(people.Total * society.GroupSize);
            for (int t = 0; t < shares.Count; t++)
            {
                shares[t].Add(SharesOf(people.ByValue(t)));
            }

            double[] weights = opinion.WeightsAt(cycle, false);
            for (int e = 0; e < society.Elections.Count; e++)
            {
                PassElection(e, cycle, weights);
            }
        }

        List<TraitTrack> traits = new List<TraitTrack>();
        for (int t = 0; t < shares.Count; t++)
        {
            traits.Add(new TraitTrack(society.Traits[t].Id, shares[t]));
        }

        List<ElectionTrack> tracks = new List<ElectionTrack>();
        for (int e = 0; e < notes.Count; e++)
        {
            tracks.Add(new ElectionTrack(society.Elections[e].Id, notes[e].Opinion, notes[e].CanVote, notes[e].Turnout, notes[e].Polls, notes[e].Outcomes));
        }

        return new ElectionHistory(society, count, traits, tracks, events);
    }

    // Followed people have other traits than before: what they like and whether they can vote is worked out again.
    private void FollowChanges()
    {
        foreach (int row in people.Kinds.Changed)
        {
            opinion.Likings.WorkOut(row);
            foreach (Notes noted in notes)
            {
                foreach ((ElectionLaw law, bool[] mayVote) in noted.WhoFits)
                {
                    mayVote[row] = people.Kinds.Fits(law.WhoVotes, row);
                }

                foreach ((ElectionLaw law, bool[] canSit) in noted.WhoSits)
                {
                    canSit[row] = CanSit(society, people.Kinds, law, row);
                }
            }
        }

        people.Kinds.ForgetChanges();
    }

    // One cycle of one election: the true opinion, the polls, and the vote when the term is over.
    private void PassElection(int e, int cycle, double[] weights)
    {
        OfficeElection election = society.Elections[e];
        Notes noted = notes[e];
        ElectionLaw law = election.LawAt(ElectionHistory.YearOf(society, cycle));
        weights = StandingFor(law, noted, weights).WeightsWithLikeness(LikenessOf(law));
        Ballot today = Vote(election, law, noted, weights, Luck.For(society.Seed, "today" + election.Id, cycle));
        noted.Opinion.Add(today.Shares());
        noted.CanVote.Add((double)today.CanVote / Math.Max(1, people.Total));
        noted.Turnout.Add((double)today.Voted / Math.Max(1, today.CanVote));
        List<Poll> polls = Polls.Of(now, election.Id, cycle, noted.Opinion[cycle]);
        noted.Polls.AddRange(polls);

        double term = Math.Max(1, Math.Round(law.TermYears / society.CycleYears));
        if (cycle - noted.LastElection >= term)
        {
            noted.LastElection = cycle;
            double[] lastDay = StandingFor(law, noted, opinion.WeightsAt(cycle, true)).WeightsWithLikeness(LikenessOf(law));
            Ballot real = Vote(election, law, noted, lastDay, Luck.For(society.Seed, "vote" + election.Id, cycle));
            noted.Outcomes.Add(Count(election, law, cycle, real, polls, noted.Chamber, StandingFor(law, noted, lastDay)));
        }
    }

    private Ballot Vote(OfficeElection election, ElectionLaw law, Notes noted, double[] weights, Luck luck)
    {
        if (!noted.WhoFits.TryGetValue(law, out bool[]? mayVote))
        {
            mayVote = people.Kinds.WhoFits(law.WhoVotes);
            noted.WhoFits[law] = mayVote;
        }

        return Ballot.Hold(people, mayVote, opinion.TurnoutUnder(law.Compulsory), weights, Present(), RegionTrait(law), luck);
    }

    private PartiesPresent Present()
    {
        return new PartiesPresent(opinion.Likings.Present, society.Parties.Count);
    }

    // The place of the trait whose values are regions; -1 for the whole country together.
    private int RegionTrait(ElectionLaw law)
    {
        return law.HasOneWinner && law.System != VotingSystem.Electors ? -1 : people.Kinds.TraitIndex(law.SeatsByTrait);
    }

    // Nobody stands where the seats are drawn by lot.
    private static double LikenessOf(ElectionLaw law)
    {
        return law.System == VotingSystem.ByLot ? 0 : law.LikeThemselves;
    }

    private Candidates StandingFor(ElectionLaw law, Notes noted, double[] weights)
    {
        if (!noted.WhoSits.TryGetValue(law, out bool[]? canSit))
        {
            canSit = WhoCanSit(society, people.Kinds, law);
            noted.WhoSits[law] = canSit;
        }

        return new Candidates(society, people, canSit, weights, Present());
    }

    private static bool[] WhoCanSit(Society society, Kinds kinds, ElectionLaw law)
    {
        bool[] canSit = new bool[kinds.Count];
        for (int kind = 0; kind < canSit.Length; kind++)
        {
            canSit[kind] = CanSit(society, kinds, law, kind);
        }

        return canSit;
    }

    private static bool CanSit(Society society, Kinds kinds, ElectionLaw law, int kind)
    {
        return SittingRule.Fits(society, law, traitId => kinds.ValueIdOf(kind, traitId));
    }
}
