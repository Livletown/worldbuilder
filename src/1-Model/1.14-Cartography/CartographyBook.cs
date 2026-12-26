// CartographyBook.cs
//
// WHAT: the whole Cartography layer of a map: its look and its drawings.
//
// NEVER CHANGED IN PLACE: each change gives a new book that shares the
// drawings with the old one, so an undo step only costs a list of
// references (8 bytes per drawing). The table of IDs is
// made only when something is searched, so old undo steps do not each keep one.
// The commands are in subset 1.5.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Cartography;

/// <summary>The Cartography layer (see the file header). Example: <c>CartographyBook.Empty.With(new[] { mountain }, null)</c>.</summary>
public sealed class CartographyBook
{
    /// <summary>A layer with the default look and no drawing.</summary>
    public static readonly CartographyBook Empty = new CartographyBook(CartographyLook.Default, new List<Drawing>());

    private readonly List<Drawing> drawings;
    private Dictionary<string, Drawing>? byId;

    /// <summary>Creates a layer (the list is copied).</summary>
    /// <param name="look">Its look.</param>
    /// <param name="drawings">Its drawings, in the order they were made.</param>
    /// <exception cref="ArgumentException">When two drawings have the same ID.</exception>
    public CartographyBook(CartographyLook look, IEnumerable<Drawing> drawings)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(drawings);
        Look = look.Checked();
        this.drawings = new List<Drawing>(drawings);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Drawing drawing in this.drawings)
        {
            if (!ids.Add(drawing.Id))
            {
                throw new ArgumentException("Two drawings have the ID '" + drawing.Id + "'.", nameof(drawings));
            }
        }
    }

    /// <summary>How the layer looks.</summary>
    public CartographyLook Look { get; }

    /// <summary>The drawings, in the order they were made.</summary>
    public IReadOnlyList<Drawing> Drawings
    {
        get { return drawings; }
    }

    /// <summary>True when there is nothing to save: no drawing and the default look.</summary>
    public bool IsDefault
    {
        get { return drawings.Count == 0 && Look == CartographyLook.Default; }
    }

    /// <summary>Finds a drawing by its ID.</summary>
    /// <param name="id">The ID.</param>
    /// <returns>The drawing, or null.</returns>
    public Drawing? Find(string id)
    {
        if (byId == null)
        {
            byId = new Dictionary<string, Drawing>(StringComparer.Ordinal);
            foreach (Drawing drawing in drawings)
            {
                byId.Add(drawing.Id, drawing);
            }
        }

        return byId.GetValueOrDefault(id);
    }

    /// <summary>The file names of the user's own pictures the symbols show, each once (format 1.32).</summary>
    /// <returns>A new list.</returns>
    public List<string> PictureFileNames()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<string> names = new List<string>();
        foreach (Drawing drawing in drawings)
        {
            if (drawing is DrawnSymbol symbol && symbol.PictureFile != null && seen.Add(symbol.PictureFile))
            {
                names.Add(symbol.PictureFile);
            }
        }

        return names;
    }

    /// <summary>The same drawings with another look.</summary>
    /// <param name="look">The look.</param>
    /// <returns>A new layer.</returns>
    public CartographyBook WithLook(CartographyLook look)
    {
        return new CartographyBook(look, drawings);
    }

    /// <summary>This layer with drawings added, changed or taken away.</summary>
    /// <param name="put">Drawings to add; one with the ID of an existing drawing takes its place.</param>
    /// <param name="removedIds">IDs of drawings to take away (unknown ones are ignored).</param>
    /// <returns>A new layer.</returns>
    public CartographyBook With(IEnumerable<Drawing>? put, IEnumerable<string>? removedIds)
    {
        HashSet<string> removed = new HashSet<string>(removedIds ?? new string[0], StringComparer.Ordinal);
        Dictionary<string, Drawing> changed = new Dictionary<string, Drawing>(StringComparer.Ordinal);
        List<Drawing> newOnes = new List<Drawing>(put ?? new Drawing[0]);
        foreach (Drawing drawing in newOnes)
        {
            changed[drawing.Id] = drawing;
        }

        List<Drawing> result = new List<Drawing>(drawings.Count + newOnes.Count);
        foreach (Drawing drawing in drawings)
        {
            if (removed.Contains(drawing.Id))
            {
                continue;
            }

            if (changed.Remove(drawing.Id, out Drawing? replacement))
            {
                result.Add(replacement);
            }
            else
            {
                result.Add(drawing);
            }
        }

        foreach (Drawing drawing in newOnes)
        {
            // What is left in "changed" replaced nothing: it is new.
            if (changed.Remove(drawing.Id, out Drawing? added))
            {
                result.Add(added);
            }
        }

        return new CartographyBook(Look, result);
    }
}
