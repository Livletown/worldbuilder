// ThroneVotes.cs
//
// WHAT: holds the vote that gives a throne, with the election simulator (subset 1.19).
//
// A VOTE OUT OF TURN: a throne falls empty when its ruler dies, not when a term is over. So the
// country gets one more election, held once, in that year: same people, same law, one seat. It does not
// change the other elections of the country, because nobody governs through it and
// it has its own random numbers (they are drawn from the ID of the election).
// When the simulator holds this very election in that year, its result is taken as it is, so
// that the throne and the window "Elections" say the same.
//
// WHICH YEAR: the simulator goes by cycles; the vote is held in the cycle under way.
//
// RESULTS ARE KEPT: the window makes the history again at each change of a box, and
// a large country takes seconds.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>How a vote for a throne ended.</summary>
/// <param name="Outcome">The votes of each party.</param>
/// <param name="WinnerId">The party that won, or null when nobody voted.</param>
/// <param name="Words">The result in words, for example "Victory for Liberals with 43.2 % of the votes.".</param>
public sealed record VoteResult(ElectionOutcome Outcome, string? WinnerId, string Words);

/// <summary>The votes for thrones in the countries of a map (see the file header).</summary>
public sealed class ThroneVotes
{
    private const double Tiny = 0.000001;  // 1 / 0.1 must give 10, not 9
    private const string OutOfTurn = "throne-";  // begins the ID of the election that is added

    private readonly IReadOnlyList<Society> countries;
    private readonly Dictionary<(string Society, string Election, double Year), VoteResult> held = new Dictionary<(string Society, string Election, double Year), VoteResult>();

    /// <summary>Prepares the votes.</summary>
    /// <param name="countries">The countries, their elections with the seats of their offices (LinkedOffices, subset 1.20).</param>
    public ThroneVotes(IReadOnlyList<Society> countries)
    {
        ArgumentNullException.ThrowIfNull(countries);
        this.countries = countries;
    }

    /// <summary>No country at all.</summary>
    public static ThroneVotes None { get; } = new ThroneVotes(new List<Society>());

    /// <summary>Every election that can be asked for, by country.</summary>
    public IReadOnlyList<(Society Country, OfficeElection Election)> All
    {
        get { return countries.SelectMany(country => country.Elections.Select(election => (country, election))).ToList(); }
    }

    /// <summary>The vote proposed for an office: its own election, else the first one.</summary>
    /// <param name="officeId">The office.</param>
    /// <returns>The vote, or null when the map has no election.</returns>
    public ThroneVote? Usual(string officeId)
    {
        IReadOnlyList<(Society Country, OfficeElection Election)> all = All;
        if (all.Count == 0)
        {
            return null;
        }

        int own = all.ToList().FindIndex(one => one.Election.OfficeId == officeId);
        (Society country, OfficeElection election) = all[Math.Max(0, own)];
        return new ThroneVote(country.Id, election.Id, new List<VoteCamp>());
    }

    /// <summary>Whether an office has its own election in the simulator.</summary>
    /// <param name="officeId">The office.</param>
    /// <returns>True when one is tied to it.</returns>
    public bool HasOwn(string officeId)
    {
        return All.Any(one => one.Election.OfficeId == officeId);
    }

    /// <summary>An event with the usual answers: for an election, a vote when the office has its own election in the simulator.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="year">When.</param>
    /// <param name="officeId">The throne.</param>
    /// <returns>The event.</returns>
    public ThroneEvent UsualEvent(ThroneEventKind kind, double year, string officeId)
    {
        ThroneEvent usual = ThroneEvent.Of(kind, year);
        return kind == ThroneEventKind.Election && HasOwn(officeId) ? usual with { Taker = ThroneTaker.ElectionWinner, Vote = Usual(officeId) } : usual;
    }

    /// <summary>The parties that people can vote for in a year.</summary>
    /// <param name="vote">The vote.</param>
    /// <param name="year">The year.</param>
    /// <returns>The parties; empty when the country is gone. In a year without any, all of them.</returns>
    public IReadOnlyList<Party> PartiesAt(ThroneVote? vote, double year)
    {
        Society? country = CountryOf(vote);
        if (country == null)
        {
            return new List<Party>();
        }

        double then = Problem(vote, year) == null ? ElectionHistory.YearOf(country, CycleOf(country, year)) : year;
        List<Party> there = country.Parties.Where(party => party.ExistsAt(then)).ToList();
        return there.Count > 0 ? there : country.Parties;
    }

    /// <summary>Who stands for a party: as the user said, else the usual answer for its place in the list.</summary>
    /// <param name="vote">The vote.</param>
    /// <param name="year">When.</param>
    /// <param name="partyId">The party.</param>
    /// <returns>The camp.</returns>
    public VoteCamp CampOf(ThroneVote vote, double year, string partyId)
    {
        ArgumentNullException.ThrowIfNull(vote);
        int place = PartiesAt(vote, year).ToList().FindIndex(party => party.Id == partyId);
        return vote.CampOf(partyId) ?? VoteCamp.Usual(partyId, place);
    }

    /// <summary>Why a vote cannot be held.</summary>
    /// <param name="vote">The vote, or null when none is chosen.</param>
    /// <param name="year">When.</param>
    /// <returns>A sentence, or null when it can.</returns>
    public string? Problem(ThroneVote? vote, double year)
    {
        if (countries.Count == 0)
        {
            return "The election simulator has no country yet: make one with World > Elections.";
        }

        Society? country = CountryOf(vote);
        if (country?.FindElection(vote!.ElectionId) == null)
        {
            return "Choose an election of the simulator.";
        }

        List<string> problems = SocietyCheck.Problems(country);
        if (problems.Count > 0)
        {
            return "World > Elections, " + country.Name + ": " + problems[0];
        }

        double first = country.Start + country.CycleYears;  // nothing has happened before the first cycle is over
        if (year < first || year > country.End)
        {
            return "The simulator knows " + country.Name + " from " + CharacterDate.NumberText(first) + " to " + CharacterDate.NumberText(country.End)
                + ": choose a year between them, or change its years in World > Elections.";
        }

        return null;
    }

    /// <summary>Holds a vote.</summary>
    /// <param name="vote">The vote; <see cref="Problem"/> must be null.</param>
    /// <param name="year">When.</param>
    /// <param name="stop">Stops the work.</param>
    /// <returns>The result. The same country and year always give the same one.</returns>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public VoteResult Hold(ThroneVote vote, double year, CancellationToken stop)
    {
        ArgumentNullException.ThrowIfNull(vote);
        Society country = CountryOf(vote) ?? throw new ArgumentException("This country is not in the simulator.", nameof(vote));
        (string Id, string ElectionId, double Year) key = (country.Id, vote.ElectionId, year);
        lock (held)
        {
            if (held.TryGetValue(key, out VoteResult? known))
            {
                return known;
            }
        }

        VoteResult result = Run(country, country.FindElection(vote.ElectionId)!, year, stop);
        lock (held)
        {
            held[key] = result;
        }

        return result;
    }

    private static VoteResult Run(Society country, OfficeElection election, double year, CancellationToken stop)
    {
        int cycle = CycleOf(country, year);
        double years = cycle * country.CycleYears;
        ElectionLaw law = election.LawAt(country.Start + years).ForSeats(1) with { From = null, TermYears = years };
        OfficeElection added = new OfficeElection(OutOfTurn + election.Id, election.Name) { Laws = new List<ElectionLaw> { law } };
        ElectionHistory history = ElectionRun.Of(country with
        {
            // What comes after this year does not matter.
            End = Math.Min(country.End, Math.Max(country.Start + years, Math.Floor(year) + 1)),
            Elections = new List<OfficeElection>(country.Elections) { added },
        }, stop);

        ElectionTrack track = history.TrackOf(election.Id)!;
        int index = track.Outcomes.ToList().FindIndex(outcome => Math.Floor(outcome.Year + Tiny) == Math.Floor(year) && outcome.Law.HasOneWinner);
        if (index < 0)
        {
            track = history.TrackOf(added.Id)!;
            index = 0;  // held once its "term", from the start to this cycle, is over
        }

        ElectionOutcome result = track.Outcomes[index];
        bool hasWinner = result.Voted > 0 && result.Government.Count > 0;  // with no vote at all, the count still names the first party
        return new VoteResult(result, hasWinner ? result.Government[0] : null, OutcomeWords.Of(history, track, index));
    }

    // The cycle under way in a year.
    private static int CycleOf(Society country, double year)
    {
        return Math.Max(1, (int)Math.Floor(((year - country.Start) / country.CycleYears) + Tiny));
    }

    private Society? CountryOf(ThroneVote? vote)
    {
        return vote == null ? null : countries.FirstOrDefault(country => country.Id == vote.SocietyId);
    }
}
