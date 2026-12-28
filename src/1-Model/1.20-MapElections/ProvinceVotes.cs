// ProvinceVotes.cs
//
// WHAT: colours the provinces of the country's state by the party that comes
// first there, at each election: a map of the results, that changes with the date
// shown.
//
// HOW A PROVINCE VOTES: the simulation knows no provinces, only kinds of people.
// The traits taken from the map (StateOnMap.cs) tell what the people of a province
// are: Catholic, of the north... The share of a party there is worked out from
// its share in the whole country, multiplied for each such trait by how much more
// (or less) the people with that value like it:
//     share(party) * share(party among Catholics) / share(party) * ...
// (the traits are taken as if each acted alone: "naive Bayes", an approximation).
// Each province also likes each party a little more or less for ever, by the
// setting "Local touch", as the districts do (Districts.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapElections;

/// <summary>The votes of the provinces (see the file header).</summary>
internal static class ProvinceVotes
{
    /// <summary>A history of the provinces with the attribute "Votes".</summary>
    /// <param name="timed">The provinces' values at every date.</param>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <param name="done">Where to say what was done.</param>
    /// <returns>The new history; the same one when the country has no state.</returns>
    public static TimedAttributes In(TimedAttributes timed, ElectionHistory history, ResultsChoice choice, List<string> done)
    {
        Society society = history.Society;
        List<ElectionTrack> tracks = new List<ElectionTrack>(history.Elections);
        ElectionTrack? track = tracks.Find(one => one.ElectionId == choice.ProvincesOf) ?? tracks.Find(one => society.FindElection(one.ElectionId)!.Governs) ?? (tracks.Count > 0 ? tracks[0] : null);
        if (society.StateId == null || track == null)
        {
            return timed;
        }

        string id = "at-" + society.Id + "-votes";
        AttributeBook start = timed.StateAt(null);
        AttributeBook with = start.WithoutAttribute(id);
        string name = PutResultsCommand.AttributeName("Votes", society, with.Attributes);
        timed = timed.WithEdit(start, with, null);
        timed = timed.WithEdit(with, with.WithNewAttribute(AttributeDefinition.MakeCategory(id, name, PutResultsCommand.PartyChoices(history, choice))), null);
        int elections = 0;
        foreach (ElectionOutcome outcome in track.Outcomes)
        {
            if (choice.Wants(outcome.Year) && outcome.Voted > 0)
            {
                timed = WithElection(timed, society, outcome, id);
                elections++;
            }
        }

        done.Add("votes of the provinces at " + elections + (elections == 1 ? " election" : " elections"));
        return timed;
    }

    private static TimedAttributes WithElection(TimedAttributes timed, Society society, ElectionOutcome outcome, string attributeId)
    {
        society = SettingsInTime.At(society, outcome.Year);  // how much places differ may change with time
        HistoryDate? date = timed.Timeline.FindByOrder(outcome.Year);
        if (date == null)
        {
            date = new HistoryDate(StableIds.NewDateId(), "Year " + AttributeColours.FormatNumber(outcome.Year), outcome.Year);
            timed = timed.WithDate(date);
        }

        AttributeBook book = timed.StateAt(date.Id);
        List<KeyValuePair<string, AttributeValue?>> values = new List<KeyValuePair<string, AttributeValue?>>();
        List<string> provinces = StateOnMap.ProvincesOf(book, society.StateId!);
        HashSet<string> ours = new HashSet<string>(provinces, StringComparer.Ordinal);
        foreach (KeyValuePair<string, AttributeValue> earlier in book.ValuesOf(attributeId))
        {
            if (!ours.Contains(earlier.Key))
            {
                values.Add(new KeyValuePair<string, AttributeValue?>(earlier.Key, null));  // it has left the state: it votes here no more
            }
        }

        foreach (string province in provinces)
        {
            values.Add(new KeyValuePair<string, AttributeValue?>(province, AttributeValue.FromChoice(society.Parties[FirstIn(book, society, outcome, province)].Id)));
        }

        return timed.WithEdit(book, book.WithValues(attributeId, values), date.Id);
    }

    // The party that comes first in a province: its place among the society's.
    private static int FirstIn(AttributeBook book, Society society, ElectionOutcome outcome, string province)
    {
        int first = 0;
        double best = -1;
        for (int p = 0; p < society.Parties.Count; p++)
        {
            double overall = outcome.ScoreOf(society.Parties[p].Id)?.Share ?? 0;
            if (overall <= 0)
            {
                continue;  // it did not run, or nobody voted for it
            }

            double share = overall;
            for (int t = 0; t < outcome.ByTrait.Count; t++)
            {
                Trait trait = society.Traits[t];
                int value = trait.AttributeId == null ? -1 : trait.IndexOf(StateOnMap.ValueIdIn(book, trait, province));
                double votes = 0;
                foreach (double one in value < 0 ? Array.Empty<double>() : outcome.ByTrait[t].Votes[value])
                {
                    votes += one;
                }

                share *= votes > 0 ? outcome.ByTrait[t].Votes[value][p] / votes / overall : 1;
            }

            // Its own taste, the same at every election.
            share *= PlainNumbers.Exp(society.LocalDifferences * Districts.DifferencePerLevel * Luck.For(society.Seed, "province" + province + society.Parties[p].Id).Bell());
            if (share > best)
            {
                best = share;
                first = p;
            }
        }

        return first;
    }
}
