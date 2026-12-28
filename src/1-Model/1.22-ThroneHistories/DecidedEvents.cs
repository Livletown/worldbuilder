// DecidedEvents.cs
//
// WHAT: before the history of a throne is made, holds the votes of its events "Election" and writes in
// each event who takes the throne: whoever stood for the party that won. The rest of
// the code then knows nothing of parties. Afterwards, puts the
// result of the vote back beside the event the user wrote.

using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>The events, once the votes are held (see the file header).</summary>
internal sealed class DecidedEvents
{
    private readonly List<(ThroneEvent Decided, ThroneEvent Asked, VoteResult Vote)> votes = new List<(ThroneEvent Decided, ThroneEvent Asked, VoteResult Vote)>();

    // The elections in which nobody voted.
    private readonly List<EventOutcome> failed = new List<EventOutcome>();

    /// <summary>Holds the votes.</summary>
    /// <param name="request">The request.</param>
    /// <param name="stop">Stops the work.</param>
    public DecidedEvents(ThroneRequest request, CancellationToken stop)
    {
        List<ThroneEvent> events = new List<ThroneEvent>();
        foreach (ThroneEvent one in request.Plan.Events.Where(one => ThroneCheck.Problem(request, one) == null))
        {
            if (one.Taker != ThroneTaker.ElectionWinner)
            {
                events.Add(one);
                continue;
            }

            VoteResult result = request.Votes.Hold(one.Vote!, one.Year, stop);
            if (result.WinnerId == null)
            {
                failed.Add(new EventOutcome(one, false, result.Words + " The throne stays with the family.") { Vote = result });
                continue;
            }

            ThroneEvent decided = Decide(request, one, result.WinnerId);
            votes.Add((decided, one, result));
            events.Add(decided);
        }

        events.Sort((a, b) => a.Year.CompareTo(b.Year));
        Events = events;
    }

    /// <summary>The events that can happen, by year, each with someone who takes the throne.</summary>
    public IReadOnlyList<ThroneEvent> Events { get; }

    /// <summary>The outcomes for the events as the user wrote them.</summary>
    /// <param name="outcomes">The outcomes of <see cref="Events"/>.</param>
    /// <returns>The outcomes with the votes, by year.</returns>
    public List<EventOutcome> AsAsked(List<EventOutcome> outcomes)
    {
        List<EventOutcome> all = new List<EventOutcome>(failed);
        foreach (EventOutcome outcome in outcomes)
        {
            (ThroneEvent Decided, ThroneEvent Asked, VoteResult Vote) voted = votes.Find(one => ReferenceEquals(one.Decided, outcome.Event));
            all.Add(voted.Asked == null ? outcome : new EventOutcome(voted.Asked, outcome.Worked, voted.Vote.Words + " " + outcome.Words) { Vote = voted.Vote });
        }

        all.Sort((a, b) => a.Event.Year.CompareTo(b.Event.Year));
        return all;
    }

    private static ThroneEvent Decide(ThroneRequest request, ThroneEvent one, string winnerId)
    {
        VoteCamp camp = request.Votes.CampOf(one.Vote!, one.Year, winnerId);
        return one with
        {
            Taker = camp.Taker,
            TakerDynastyId = camp.Taker == ThroneTaker.DynastyOfMap ? camp.DynastyId : null,
            TakerPersonId = camp.Taker == ThroneTaker.PersonOfMap ? camp.PersonId : null,
            NewDynastyName = camp.NewDynastyName,
            Vote = null,
        };
    }
}
