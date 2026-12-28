// PutResultsCommand.cs
//
// WHAT: puts the results of a country's elections on the map, as one undo step:
// the elected people in their offices, the events of the timeline, the ruling
// party of the state, and the votes of the provinces, as the user ticked
// (ResultsChoice.cs). Each part has its own file: OfficesFilled.cs,
// ElectionEvents.cs, RulingParties.cs, ProvinceVotes.cs.
//
// DONE AGAIN: what an earlier use put there for the same country is replaced,
// never doubled. It is known by its IDs, which hold the country's ID.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.MapElections;

/// <summary>Puts results on the map (see the file header).</summary>
public sealed class PutResultsCommand : IWorldCommand
{
    /// <summary>The most people one use can add: more would make the lists of the app slow.</summary>
    public const int MostPeople = 5000;

    private readonly ElectionHistory history;
    private readonly ResultsChoice choice;
    private readonly NameList? names;
    private readonly List<string> done = new List<string>();

    /// <summary>Creates the command.</summary>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <param name="names">The list the elected people are named from; null: they have no name.</param>
    public PutResultsCommand(ElectionHistory history, ResultsChoice choice, NameList? names)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(choice);
        this.history = history;
        this.choice = choice;
        this.names = names;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Put elections on the map"; }
    }

    /// <summary>What was done, in words. Example: "412 people in Parliament".</summary>
    public IReadOnlyList<string> Done
    {
        get { return done; }
    }

    /// <summary>The number of people the choice would make, worked out quickly; to warn before.</summary>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <returns>About how many people.</returns>
    public static int AboutHowManyPeople(ElectionHistory history, ResultsChoice choice)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(choice);
        double people = 0;
        foreach (ElectionTrack track in history.Elections)
        {
            bool isFirst = true;
            foreach (ElectionOutcome outcome in track.Outcomes)
            {
                if (choice.People && choice.Wants(outcome.Year) && history.Society.FindElection(track.ElectionId)?.OfficeId != null)
                {
                    people += outcome.Seats * (isFirst ? 1 : 0.35);  // about a third are new at each election
                    isFirst = false;
                }
            }
        }

        return (int)Math.Min(int.MaxValue, Math.Ceiling(people));
    }

    /// <inheritdoc/>
    public WorldParts Apply(WorldParts before)
    {
        ArgumentNullException.ThrowIfNull(before);
        done.Clear();
        WorldParts parts = before;
        if (choice.People)
        {
            parts = parts with { Characters = OfficesFilled.In(parts.Characters, history, choice, names, done) };
        }

        if (choice.RulingParty)
        {
            parts = parts with { Characters = RulingParties.In(parts.Characters, history, choice, done) };
        }

        if (choice.Events)
        {
            parts = parts with { Timeline = ElectionEvents.In(parts.Timeline, history, choice, done) };
        }

        if (choice.Provinces)
        {
            parts = parts with { History = ProvinceVotes.In(parts.History, history, choice, done) };
        }

        return parts;
    }

    /// <summary>The IDs of what belongs to a country begin like this. Example: "ch-sy-3f9k2m7q0x1z-".</summary>
    /// <param name="prefix">What it names: "ch" person, "hd" holding, "te" event, "at" attribute.</param>
    /// <param name="society">The country.</param>
    /// <returns>The beginning.</returns>
    internal static string IdStart(string prefix, Society society)
    {
        return prefix + "-" + society.Id + "-";
    }

    /// <summary>
    /// The parties as the choices of an attribute, each with its colour and its short name: it is written on the
    /// provinces. Only those that ran in an election put on the map: a long history has hundreds of others.
    /// </summary>
    /// <param name="history">The results.</param>
    /// <param name="wanted">Which elections are put on the map.</param>
    /// <returns>One choice for each party; the choice has the party's ID.</returns>
    internal static List<Attributes.CategoryChoice> PartyChoices(ElectionHistory history, ResultsChoice wanted)
    {
        HashSet<string> ran = new HashSet<string>(StringComparer.Ordinal);
        foreach (ElectionTrack track in history.Elections)
        {
            foreach (ElectionOutcome outcome in track.Outcomes)
            {
                if (wanted.Wants(outcome.Year))
                {
                    ran.UnionWith(new List<PartyScore>(outcome.Scores).ConvertAll(score => score.PartyId));
                }
            }
        }

        return new List<Party>(history.Society.Parties).FindAll(party => ran.Contains(party.Id))
            .ConvertAll(party => new Attributes.CategoryChoice(party.Id, party.NameInShort, party.Colour));
    }

    /// <summary>A name no attribute has yet: "Party", or else "Party (Valmere)".</summary>
    /// <param name="wanted">The plain name.</param>
    /// <param name="society">The country.</param>
    /// <param name="others">The other attributes.</param>
    /// <returns>The name.</returns>
    internal static string AttributeName(string wanted, Society society, IEnumerable<Attributes.AttributeDefinition> others)
    {
        foreach (Attributes.AttributeDefinition other in others)
        {
            if (string.Equals(other.Name, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return wanted + " (" + society.Name + ")";
            }
        }

        return wanted;
    }
}
