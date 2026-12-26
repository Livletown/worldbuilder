// MapEditorCartography.cs
//
// WHAT: another part of the MapEditor class ("partial class"): the
// Cartography layer (subset 1.14), its drawings and its look.
//
// DRAWINGS ARE UNDO STEPS, THE LOOK IS NOT, exactly like the names on the map
// (MapEditorLook.cs): undoing a tree must not switch the paper back. So an
// undo puts back the drawings and keeps the look of the moment.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The Cartography layer of a map open for editing.</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the drawings or the look of the layer changed.</summary>
    public event EventHandler? CartographyChanged;

    /// <summary>The Cartography layer. Read it; change it only with <see cref="Execute(ChangeDrawingsCommand)"/> and <see cref="SetCartographyLook"/>.</summary>
    public CartographyBook Cartography { get; private set; } = CartographyBook.Empty;

    /// <summary>Changes drawings, as one undo step.</summary>
    /// <param name="command">The change.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(ChangeDrawingsCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        CartographyBook after = command.Apply(Cartography);
        if (ReferenceEquals(after, Cartography))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            CartographyBefore = Cartography,
            CartographyAfter = after,
        });
        Cartography = after;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        CartographyChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    /// <summary>Changes the layer's look (not an undo step: see the file header). Nothing happens when it is the same.</summary>
    /// <param name="look">The new look; its numbers are brought within their ranges.</param>
    public void SetCartographyLook(CartographyLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (StopsInViewMode() || look.Checked() == Cartography.Look)
        {
            return;
        }

        Cartography = Cartography.WithLook(look);
        ChangeCount++;
        CartographyChanged?.Invoke(this, EventArgs.Empty);
    }

    // Puts back the drawings kept in an undo step (undo and redo); nothing
    // for a step that did not change them (null).
    private void PutBackCartography(CartographyBook? kept)
    {
        if (kept == null)
        {
            return;
        }

        Cartography = kept.WithLook(Cartography.Look);
        CartographyChanged?.Invoke(this, EventArgs.Empty);
    }
}
