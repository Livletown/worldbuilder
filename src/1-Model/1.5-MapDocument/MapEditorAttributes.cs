// MapEditorAttributes.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the attributes the user created and the
// provinces' values (step 7), changed only through attribute commands,
// and (step 9) the date the map is shown at.
//
// WHY UNDO IS SIMPLE HERE: the attributes are never changed in place
// (AttributeBook.cs, TimedAttributes.cs); every command gives a new
// object. An undo step keeps the one before and after, and undo or redo
// puts one of them back.
//
// TIME (step 9): the editor keeps the attributes WITH their history
// (Timed) and the date shown (ShownDateId, or null for the starting
// values). "Attributes" is the state at the date shown, an ordinary book,
// so the screen code of steps 7 and 8 shows any date unchanged. An
// attribute command works on that state; TimedAttributes.WithEdit then
// writes what it changed as "from this date on". The date shown is not
// a change of the map: choosing it is not undone and not saved.
//
// Map commands (shapes) can also change values: a province cut in two
// gives its values to the new piece (AttributeInheritance.cs). That happens
// in Execute(IMapCommand), in MapEditor.cs, within the same undo step.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Attributes of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    private TimedAttributes timed = TimedAttributes.Empty;

    // The state at the date shown, worked out once and kept until the
    // history or the date changes (null: to be worked out again).
    private AttributeBook? shownState;

    /// <summary>
    /// Raised after the attributes or values changed (attribute command,
    /// a cut province giving its values to a new piece, undo, redo, or
    /// another date shown). The screen recolours the map and refreshes its lists.
    /// </summary>
    public event EventHandler? AttributesChanged;

    /// <summary>
    /// The attributes and the provinces' and cities' values at the date shown (see
    /// <see cref="ShownDateId"/>). Read it; change it only with commands.
    /// </summary>
    public AttributeBook Attributes
    {
        get
        {
            shownState ??= timed.StateAt(ShownDateId);
            return shownState;
        }
    }

    /// <summary>The attributes with their whole history: starting values, dates, dated changes (step 9).</summary>
    public TimedAttributes Timed
    {
        get
        {
            return timed;
        }

        private set
        {
            if (ReferenceEquals(value, timed))
            {
                // Unchanged (most shape commands): the state shown stays valid.
                return;
            }

            timed = value;
            shownState = null;
            if (ShownDateId != null && timed.Timeline.Find(ShownDateId) == null)
            {
                // The date shown was deleted (or undone): show the starting values.
                ShownDateId = null;
            }
        }
    }

    /// <summary>
    /// Runs an attribute command, records it as one undo step and raises
    /// Changed and AttributesChanged. A refused command changes nothing.
    /// While a date is shown, the values it changes hold from that date on.
    /// </summary>
    /// <param name="command">The command, for example a <see cref="SetAttributeValueCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IAttributeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        AttributeBook state = Attributes;
        AttributeEdit edit = command.Apply(state, Map);
        if (edit.Book == null)
        {
            return CommandResult.Refused(command.Name, edit.RefusalReason ?? "Refused.");
        }

        if (ReferenceEquals(edit.Book, state))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // The new state at the date shown is exactly the command's book
        // (TimedAttributes.WithEdit writes it so), so it is kept instead of
        // being worked out again.
        return RecordAttributeStep(command.Name, Timed.WithEdit(state, edit.Book, ShownDateId), edit.Book);
    }

    // Stores a new history as one undo step (no shape changed) and tells
    // the listeners: first the date shown, if it changed (its date was
    // deleted), then the attributes. "stateShown" is the state at the date
    // shown after the step, when already known (null: worked out later).
    // "newCharacters", when given, is a book of characters changed by the
    // same step (hiding a tag, MapEditorTags.cs): it goes in the same undo step;
    // so do "newTimeline" and "newSocieties" (IWorldCommand.cs).
    private CommandResult RecordAttributeStep(string name, TimedAttributes after, AttributeBook? stateShown, CharacterBook? newCharacters = null, TimelineBook? newTimeline = null, SocietyBook? newSocieties = null)
    {
        ElementStates noElements = EmptyStates();
        TimedAttributes before = Timed;
        AttributeBook bookBefore = Attributes;
        string? dateBefore = ShownDateId;
        Timed = after;
        if (stateShown != null && dateBefore == ShownDateId)
        {
            shownState = stateShown;
        }

        // Functions of states this step removed go in the same step (MapEditorFunctions.cs).
        CharacterBook charactersBefore = Characters;
        Characters = newCharacters ?? Characters;
        CharacterBook charactersAfter = WithoutFunctionsOfRemovedStates(bookBefore, Attributes);
        bool charactersChanged = !ReferenceEquals(charactersBefore, charactersAfter);
        Characters = charactersAfter;
        TimelineBook timelineBefore = TimelineBook;
        TimelineBook = newTimeline ?? TimelineBook;
        bool timelineChanged = !ReferenceEquals(timelineBefore, TimelineBook);
        SocietyBook societiesBefore = Societies;
        Societies = newSocieties ?? Societies;
        bool societiesChanged = !ReferenceEquals(societiesBefore, Societies);
        History.AddNew(new HistoryEntry(name, noElements, noElements, new List<BorderRecipe>(), null, before, Timed, Features, Features)
        {
            CharactersBefore = charactersChanged ? charactersBefore : null,
            CharactersAfter = charactersChanged ? charactersAfter : null,
            TimelineBefore = timelineChanged ? timelineBefore : null,
            TimelineAfter = timelineChanged ? TimelineBook : null,
            SocietiesBefore = societiesChanged ? societiesBefore : null,
            SocietiesAfter = societiesChanged ? Societies : null,
        });
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        ChangeCount++;
        Changed?.Invoke(this, noShapeChanges);
        if (dateBefore != ShownDateId)
        {
            ShownDateChanged?.Invoke(this, EventArgs.Empty);
        }

        AttributesChanged?.Invoke(this, EventArgs.Empty);
        if (charactersChanged)
        {
            // A second notice for the rare step that removed a state with functions
            // or hid a tag of character attributes; listeners refreshing twice is
            // accepted (it happens once per such step).
            CharactersChanged?.Invoke(this, EventArgs.Empty);
        }

        if (timelineChanged)
        {
            TimelineChanged?.Invoke(this, EventArgs.Empty);
        }

        if (societiesChanged)
        {
            SocietiesChanged?.Invoke(this, EventArgs.Empty);
        }

        return CommandResult.Done(name, noShapeChanges);
    }

    // Undo and redo: puts the attributes and the features back, THEN tells
    // the listeners (shapes first, then attributes, then features), so that
    // no listener ever sees the new shapes with the old values.
    private void PutBackAndTell(TimedAttributes attributes, MapFeatures features, ProvinceChanges changes)
    {
        bool attributesDiffer = !ReferenceEquals(attributes, Timed);
        bool featuresDiffer = !ReferenceEquals(features, Features);
        string? dateBefore = ShownDateId;
        Timed = attributes;
        Features = features;
        ChangeCount++;
        Changed?.Invoke(this, changes);
        if (dateBefore != ShownDateId)
        {
            ShownDateChanged?.Invoke(this, EventArgs.Empty);
        }

        if (attributesDiffer)
        {
            AttributesChanged?.Invoke(this, EventArgs.Empty);
        }

        if (featuresDiffer)
        {
            FeaturesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static ElementStates EmptyStates()
    {
        return new ElementStates(
            new Dictionary<string, MapPoint?>(),
            new Dictionary<string, Border?>(),
            new Dictionary<string, Province?>());
    }
}
