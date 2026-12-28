// ElectionEvents.cs
//
// WHAT: writes each election as an event of the timeline, in the colour of the
// party that comes first, with its result in words; and each reform of an
// election's law. Those of an earlier use are replaced.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Elections on the timeline (see the file header).</summary>
internal static class ElectionEvents
{
    /// <summary>A timeline with the elections.</summary>
    /// <param name="timeline">The map's timeline.</param>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <param name="done">Where to say what was done.</param>
    /// <returns>The new timeline.</returns>
    public static TimelineBook In(TimelineBook timeline, ElectionHistory history, ResultsChoice choice, List<string> done)
    {
        Society society = history.Society;
        string start = PutResultsCommand.IdStart("te", society);
        List<TimelineEvent> events = new List<TimelineEvent>(timeline.Events).FindAll(one => !one.Id.StartsWith(start, StringComparison.Ordinal));
        int before = events.Count;
        foreach (ElectionTrack track in history.Elections)
        {
            OfficeElection election = society.FindElection(track.ElectionId)!;
            for (int i = 0; i < track.Outcomes.Count; i++)
            {
                ElectionOutcome outcome = track.Outcomes[i];
                if (choice.Wants(outcome.Year))
                {
                    string id = start + election.Id + "-" + outcome.Cycle.ToString(CultureInfo.InvariantCulture);
                    string text = OutcomeWords.Of(history, track, i) + Results(society, outcome);
                    events.Add(new TimelineEvent(id, society.Name + ": " + election.Name + " elected", DateOf(outcome.Year)) { Text = text, Colour = ColourOf(society, outcome) });
                }
            }

            AddReforms(events, start, history, election, choice);
        }

        if (events.Count > before)
        {
            done.Add((events.Count - before) + (events.Count - before == 1 ? " event" : " events") + " on the timeline");
        }

        return new TimelineBook(timeline.Periods, events, timeline.RulersStateId) { Extras = timeline.Extras };
    }

    private static void AddReforms(List<TimelineEvent> events, string start, ElectionHistory history, OfficeElection election, ResultsChoice choice)
    {
        Society society = history.Society;
        for (int i = 0; i < election.Laws.Count; i++)
        {
            ElectionLaw law = election.Laws[i];
            if (choice.OnlyYear == null && law.From != null && law.From >= society.Start && law.From <= society.End)
            {
                string id = start + election.Id + "-law-" + i.ToString(CultureInfo.InvariantCulture);
                string text = "Who can vote: " + VoterRuleWords.Of(law.WhoVotes, society.Traits) + ".";
                string sitters = SittingRule.InWords(society, law);
                text += sitters.Length == 0 ? "" : "\nWho can be elected: " + sitters + ".";
                events.Add(new TimelineEvent(id, society.Name + ": reform of the elections (" + election.Name + ")", DateOf(law.From.Value)) { Text = text });
            }
        }
    }

    // "\nSocialists 34.2 %, 120 seats\n..."
    private static string Results(Society society, ElectionOutcome outcome)
    {
        List<PartyScore> scores = new List<PartyScore>(outcome.Scores);
        scores.Sort((a, b) => b.Votes.CompareTo(a.Votes));
        string text = "";
        foreach (PartyScore score in scores)
        {
            text += "\n" + (society.FindParty(score.PartyId)?.BothNames ?? "?") + " " + OutcomeWords.Percent(score.Share)
                + (outcome.Law.HasOneWinner ? "" : ", " + score.Seats + (score.Seats == 1 ? " seat" : " seats"));
        }

        return text;
    }

    private static Attributes.MapColour ColourOf(Society society, ElectionOutcome outcome)
    {
        return society.FindParty(outcome.Government.Count > 0 ? outcome.Government[0] : null)?.Colour ?? TimelineEvent.DefaultColour;
    }

    // The year, and the month too when an election falls inside a year.
    private static TimelineDate DateOf(double year)
    {
        return TimelineDate.Nearest(year, Math.Floor(year) != year, false);
    }
}
