// RulingParties.cs
//
// WHAT: gives the state of the country a value of the state attribute "Ruling
// party", from each change of power on. The map can then be coloured by it, at
// every date.
//
// ONE ATTRIBUTE FOR ALL COUNTRIES, unlike the others of this subset: a map mode
// shows one attribute, and the map should show who rules in every country at once.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionsOnMap;

/// <summary>The ruling party of a state (see the file header).</summary>
internal static class RulingParties
{
    /// <summary>The ID of the attribute, the same in every map.</summary>
    public const string AttributeId = "at-ruling-party";

    /// <summary>A book where the state has its ruling parties.</summary>
    /// <param name="book">The characters and states' values of the map.</param>
    /// <param name="history">The results.</param>
    /// <param name="choice">What is wanted.</param>
    /// <param name="done">Where to say what was done.</param>
    /// <returns>The new book; the same one when the country has no state or no election that governs.</returns>
    public static CharacterBook In(CharacterBook book, ElectionHistory history, ResultsChoice choice, List<string> done)
    {
        Society society = history.Society;
        ElectionTrack? track = new List<ElectionTrack>(history.Elections).Find(one => society.FindElection(one.ElectionId)!.Governs);
        if (society.StateId == null || track == null)
        {
            return book;
        }

        HashSet<string> ours = new HashSet<string>(new List<Party>(society.Parties).ConvertAll(party => party.Id), StringComparer.Ordinal);
        List<StateValue> values = new List<StateValue>(book.StateValues).FindAll(value => value.StateId != society.StateId || value.AttributeId != AttributeId);
        string? ruling = null;
        int changes = 0;
        foreach (ElectionOutcome outcome in track.Outcomes)
        {
            if (choice.Wants(outcome.Year) && outcome.Government.Count > 0 && outcome.Government[0] != ruling)
            {
                ruling = outcome.Government[0];
                values.Add(new StateValue(society.StateId, AttributeId, outcome.Year, AttributeValue.FromChoice(ruling)));
                changes++;
            }
        }

        if (changes == 0)
        {
            return book;
        }

        // The choices: the parties of this country as they are now, and those other states still use.
        AttributeDefinition? old = book.FindStateAttribute(AttributeId);
        List<CategoryChoice> choices = old == null ? new List<CategoryChoice>() : new List<CategoryChoice>(old.Choices)
            .FindAll(one => !ours.Contains(one.Id) && values.Exists(value => value.AttributeId == AttributeId && value.Value.ChoiceId == one.Id));
        choices.AddRange(PutResultsCommand.PartyChoices(society));
        List<AttributeDefinition> attributes = new List<AttributeDefinition>(book.StateAttributes);
        if (old == null)
        {
            attributes.Add(AttributeDefinition.MakeCategory(AttributeId, PutResultsCommand.AttributeName("Ruling party", society, attributes), choices));
        }
        else
        {
            attributes[attributes.IndexOf(old)] = old.WithChoices(choices);
        }

        done.Add("ruling party of the state, " + changes + (changes == 1 ? " value" : " values"));
        return new CharacterBook(book.Characters, book.Marriages, book.Lineages, book.Functions, book.Holdings, book.CharacterAttributes, attributes, values,
            book.RelationKinds, book.Relations, book.Leagues, book.Flags);
    }
}
