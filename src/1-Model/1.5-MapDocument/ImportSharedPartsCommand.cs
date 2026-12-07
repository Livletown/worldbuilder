// ImportSharedPartsCommand.cs
//
// WHAT: "Import characters and states" (the project owner's
// characters-and-states spec, section 6): adds to this map the shared
// parts of another map (SharedParts.cs): its characters, lineages,
// functions, attributes of characters and states, relations, leagues and
// flags, and its states with their kinds of link, in ONE undo step.
//
// WHERE THE STATES GO: each imported States attribute becomes a new
// attribute of this map; or, if the user picks one of this map's States
// attributes, all imported states and kinds of link are added to it (so
// one map mode shows old and new states together). Imported states own no
// province here: the user paints them in.
//
// DATES: the dated links between imported states name history dates. The
// storage set has already given each of them this map's date with the
// same number, when there is one (so "1477" stays one date); the others
// are added to this map's timeline.
//
// CONFLICTS: "keep both copies" (spec, inferred). The storage set gives
// every imported thing a new ID before this command runs, so nothing can
// clash; importing the same file twice gives two copies of everything.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds another map's characters and states to this map (see the file header).
/// Example: <c>editor.Execute(new ImportSharedPartsCommand(shared, null))</c>.
/// </summary>
public sealed class ImportSharedPartsCommand : IStatesAndCharactersCommand
{
    private readonly MapDocument shared;
    private readonly string? targetStatesId;

    /// <summary>Creates the command.</summary>
    /// <param name="shared">The parts to add, with IDs of their own (as read for an import by the storage set).</param>
    /// <param name="targetStatesId">A States attribute of this map to put every imported state in, or null to add each imported States attribute as a new one.</param>
    public ImportSharedPartsCommand(MapDocument shared, string? targetStatesId)
    {
        ArgumentNullException.ThrowIfNull(shared);
        this.shared = shared;
        this.targetStatesId = targetStatesId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Import characters and states"; }
    }

    /// <inheritdoc/>
    public StatesAndCharactersEdit Apply(TimedAttributes history, CharacterBook characters)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(characters);
        if (SharedParts.IsEmpty(shared))
        {
            return StatesAndCharactersEdit.Refused("The file has no characters and no states to import.");
        }

        try
        {
            Timeline timeline = WithDates(history.Timeline);
            AttributeBook starting = WithStates(history.Starting);
            CharacterBook book = characters.WithAllOf(shared.Characters);
            return StatesAndCharactersEdit.Done(new TimedAttributes(starting, timeline, history.Log), book);
        }
        catch (ArgumentException broken)
        {
            return StatesAndCharactersEdit.Refused("The import does not fit this map: " + broken.Message);
        }
    }

    // This map's dates, plus each shared date that it does not have yet.
    private Timeline WithDates(Timeline timeline)
    {
        foreach (HistoryDate date in shared.Time.Timeline.Dates)
        {
            if (timeline.Find(date.Id) == null)
            {
                // Throws when another date already has the same number, which
                // the storage set prevents by giving such a date this map's ID.
                timeline = timeline.WithDate(date);
            }
        }

        return timeline;
    }

    // This map's attributes with the imported States attributes added, or
    // with their states and kinds of link added to the chosen one.
    private AttributeBook WithStates(AttributeBook starting)
    {
        AttributeDefinition? target = null;
        if (targetStatesId != null)
        {
            target = starting.Find(targetStatesId);
            if (target == null || target.Kind != AttributeKind.States)
            {
                throw new ArgumentException("the chosen States attribute no longer exists.");
            }
        }

        List<LinkKind> kinds = new List<LinkKind>(target?.LinkKinds ?? new List<LinkKind>());
        List<PoliticalState> states = new List<PoliticalState>(target?.States ?? new List<PoliticalState>());
        foreach (AttributeDefinition attribute in shared.Time.Starting.Attributes)
        {
            if (attribute.Kind != AttributeKind.States)
            {
                continue;
            }

            if (target == null)
            {
                starting = starting.WithNewAttribute(attribute);
            }
            else
            {
                kinds.AddRange(attribute.LinkKinds);
                states.AddRange(attribute.States);
            }
        }

        return target == null ? starting : starting.WithChangedAttribute(target.WithStates(kinds, states));
    }
}
