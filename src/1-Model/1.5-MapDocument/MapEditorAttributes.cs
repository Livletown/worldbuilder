// MapEditorAttributes.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the attributes the user created and the
// provinces' values (step 7), changed only through attribute commands.
//
// WHY UNDO IS SIMPLE HERE: the attribute book is never changed in place
// (AttributeBook.cs); every command gives a new book. An undo step keeps
// the book before and after, and undo or redo puts one of them back.
//
// Map commands (shapes) can also change values: a province cut in two
// gives its values to the new piece (AttributeInheritance.cs). That happens
// in Execute(IMapCommand), in MapEditor.cs, within the same undo step.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Model.MapDocument;

/// <summary>Attributes of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>
    /// Raised after the attributes or values changed (attribute command,
    /// a cut province giving its values to a new piece, undo, redo).
    /// The screen recolours the map and refreshes its lists.
    /// </summary>
    public event EventHandler? AttributesChanged;

    /// <summary>The attributes the user created and the provinces' values. Read it; change it only with commands.</summary>
    public AttributeBook Attributes { get; private set; } = AttributeBook.Empty;

    /// <summary>
    /// Runs an attribute command, records it as one undo step and raises
    /// Changed and AttributesChanged. A refused command changes nothing.
    /// </summary>
    /// <param name="command">The command, for example a <see cref="SetAttributeValueCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IAttributeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        AttributeEdit edit = command.Apply(Attributes, Map);
        if (edit.Book == null)
        {
            return CommandResult.Refused(command.Name, edit.RefusalReason ?? "Refused.");
        }

        if (ReferenceEquals(edit.Book, Attributes))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // No shape changed: the undo step holds empty element records.
        ElementStates noElements = EmptyStates();
        AttributeBook before = Attributes;
        Attributes = edit.Book;
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, before, Attributes, Features, Features));
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        ChangeCount++;
        Changed?.Invoke(this, noShapeChanges);
        AttributesChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    // Undo and redo: puts a book and the features back, THEN tells the
    // listeners (shapes first, then attributes, then features), so that no
    // listener ever sees the new shapes with the old values.
    private void PutBackAndTell(AttributeBook book, MapFeatures features, ProvinceChanges changes)
    {
        bool attributesDiffer = !ReferenceEquals(book, Attributes);
        bool featuresDiffer = !ReferenceEquals(features, Features);
        Attributes = book;
        Features = features;
        ChangeCount++;
        Changed?.Invoke(this, changes);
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
