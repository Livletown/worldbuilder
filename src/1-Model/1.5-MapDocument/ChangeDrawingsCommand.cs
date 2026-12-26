// ChangeDrawingsCommand.cs
//
// WHAT: the only command of the Cartography layer: it adds, changes and
// takes away drawings, all in one undo step. One brush stroke that leaves
// 200 trees is one command.
//
// WHY ONE FOR ALL: stamping, moving, resizing, retyping and erasing are the
// same thing for the map: some drawings are put, some are removed. Only the
// name in the undo list differs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds, changes and takes away drawings of the Cartography layer (see the file header).</summary>
public sealed class ChangeDrawingsCommand
{
    private readonly List<Drawing> put;
    private readonly List<string> removedIds;

    /// <summary>Prepares the change.</summary>
    /// <param name="name">Its name in the undo list, for example "Draw mountains".</param>
    /// <param name="put">Drawings to add; one with the ID of an existing drawing takes its place. Null for none.</param>
    /// <param name="removedIds">IDs of drawings to take away. Null for none.</param>
    public ChangeDrawingsCommand(string name, IEnumerable<Drawing>? put, IEnumerable<string>? removedIds = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
        this.put = new List<Drawing>(put ?? Array.Empty<Drawing>());
        this.removedIds = new List<string>(removedIds ?? Array.Empty<string>());
    }

    /// <summary>The command's name in the undo list.</summary>
    public string Name { get; }

    /// <summary>Works out the layer after the command; it changes nothing itself.</summary>
    /// <param name="book">The layer before.</param>
    /// <returns>The layer after; the same object when nothing changes.</returns>
    public CartographyBook Apply(CartographyBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        bool changes = put.Exists(drawing => !drawing.Equals(book.Find(drawing.Id)))
            || removedIds.Exists(id => book.Find(id) != null);
        return changes ? book.With(put, removedIds) : book;
    }
}
