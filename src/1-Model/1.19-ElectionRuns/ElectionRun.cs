// ElectionRun.cs
//
// WHAT: runs a society from its first year to its last (README.md gives the
// order of a cycle), and answers "how many can vote?" without running it.
//
// WHEN AN ELECTION IS HELD: at the end of each term, so the first one comes one
// term after the start (the project owner's idea: a set of cycles, then an
// election). The term is that of the law in force; it is rounded to whole cycles.
//
// It may take some seconds for a large society, so the window runs it beside the
// app and can stop it.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Runs the simulation (see the file header).</summary>
public sealed class ElectionRun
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

        // Who can vote under a law, worked out once per law.
        public Dictionary<ElectionLaw, bool[]> WhoFits { get; } = new Dictionary<ElectionLaw, bool[]>(ReferenceEqualityComparer.Instance);
    }

    private readonly Society society;
    private readonly Population people;
    private readonly Opinion opinion;
    private readonly List<Notes> notes = new List<Notes>();
    private readonly bool[] governing;

    private ElectionRun(Society society)
    {
        this.society = society;
        people = Population.AtStart(society);
        opinion = new Opinion(society, people.Kinds);
        governing = new bool[society.Parties.Count];
        foreach (OfficeElection _ in society.Elections)
        {
            notes.Add(new Notes());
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
        double[] shares = Population.StartingShares(kinds);
        bool[] fits = kinds.WhoFits(rule);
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
            if (cycle > 0)
            {
                PeopleMoves.Pass(people, Luck.For(society.Seed, "moves", cycle));
                PeopleAges.Pass(society, people, Luck.For(society.Seed, "ages", cycle));
                FollowChanges();
                events.AddRange(opinion.Pass(cycle, governing, Luck.For(society.Seed, "opinion", cycle)));
            }

            count.Add(people.Total * society.GroupSize);
            for (int t = 0; t < shares.Count; t++)
            {
                shares[t].Add(SharesOf(people.ByValue(t)));
            }

            double[] weights = opinion.WeightsAt(ElectionHistory.YearOf(society, cycle), null);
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
            opinion.WorkOut(row);
            foreach (Notes noted in notes)
            {
                foreach ((ElectionLaw law, bool[] mayVote) in noted.WhoFits)
                {
                    mayVote[row] = people.Kinds.Fits(law.WhoVotes, row);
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
        Ballot today = Vote(election, law, noted, weights, Luck.For(society.Seed, "today" + election.Id, cycle));
        noted.Opinion.Add(today.Shares());
        noted.CanVote.Add((double)today.CanVote / Math.Max(1, people.Total));
        noted.Turnout.Add((double)today.Voted / Math.Max(1, today.CanVote));
        List<Poll> polls = Polls.Of(society, election.Id, cycle, noted.Opinion[cycle]);
        noted.Polls.AddRange(polls);

        double term = Math.Max(1, Math.Round(law.TermYears / society.CycleYears));
        if (cycle - noted.LastElection >= term)
        {
            noted.LastElection = cycle;
            double[] lastDay = opinion.WeightsAt(ElectionHistory.YearOf(society, cycle), Luck.For(society.Seed, "lastdays", cycle));
            Ballot real = Vote(election, law, noted, lastDay, Luck.For(society.Seed, "vote" + election.Id, cycle));
            noted.Outcomes.Add(Count(election, law, cycle, real, polls));
        }
    }

    private Ballot Vote(OfficeElection election, ElectionLaw law, Notes noted, double[] weights, Luck luck)
    {
        if (!noted.WhoFits.TryGetValue(law, out bool[]? mayVote))
        {
            mayVote = people.Kinds.WhoFits(law.WhoVotes);
            noted.WhoFits[law] = mayVote;
        }

        int regions = law.HasOneWinner ? -1 : people.Kinds.TraitIndex(law.SeatsByTrait);
        return Ballot.Hold(people, mayVote, opinion.TurnoutUnder(law.Compulsory), weights, society.Parties.Count, regions, luck);
    }

    private ElectionOutcome Count(OfficeElection election, ElectionLaw law, int cycle, Ballot ballot, List<Poll> polls)
    {
        double year = ElectionHistory.YearOf(society, cycle);
        (int[] seats, SecondRoundScore? secondRound) = SeatCount.Of(society, election, law, ballot);
        List<PartyScore> scores = new List<PartyScore>();
        for (int p = 0; p < seats.Length; p++)
        {
            if (society.Parties[p].ExistsAt(year))
            {
                double share = ballot.Voted == 0 ? 0 : (double)ballot.Votes[p] / ballot.Voted;
                scores.Add(new PartyScore(society.Parties[p].Id, ballot.Votes[p] * society.GroupSize, share, seats[p], Polls.Average(polls, p)));
            }
        }

        List<int> government = Coalition.Of(society, seats, ballot.Votes);
        for (int p = 0; p < governing.Length && election.Governs; p++)
        {
            governing[p] = government.Contains(p);
        }

        return new ElectionOutcome
        {
            ElectionId = election.Id, Cycle = cycle, Year = year, Law = law, Scores = scores, SecondRound = secondRound,
            CouldVote = ballot.CanVote * society.GroupSize, Voted = ballot.Voted * society.GroupSize, People = people.Total * society.GroupSize,
            Government = government.ConvertAll(p => society.Parties[p].Id), ByTrait = WhoVotedWhat(ballot),
        };
    }

    // The votes by value of each trait, in people.
    private List<TraitVotes> WhoVotedWhat(Ballot ballot)
    {
        List<TraitVotes> all = new List<TraitVotes>();
        for (int t = 0; t < society.Traits.Count; t++)
        {
            List<IReadOnlyList<double>> votes = new List<IReadOnlyList<double>>();
            foreach (long[] ofValue in ballot.VotesByValue(t))
            {
                votes.Add(Array.ConvertAll(ofValue, groups => groups * society.GroupSize));
            }

            all.Add(new TraitVotes(society.Traits[t].Id, votes));
        }

        return all;
    }

    private static List<double> SharesOf(long[] counts)
    {
        long total = 0;
        foreach (long count in counts)
        {
            total += count;
        }

        return new List<long>(counts).ConvertAll(count => total == 0 ? 0 : (double)count / total);
    }
}
