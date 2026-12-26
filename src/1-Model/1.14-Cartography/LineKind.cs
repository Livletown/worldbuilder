// LineKind.cs
//
// WHAT: the list of the lines the Cartography tool can draw.
//
// WHY TEXT IDS: as for symbols (SymbolKind.cs): a line of an unknown kind,
// from a newer app, is kept in the file and not drawn. Never reuse an ID.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Cartography;

/// <summary>One kind of line (see the file header).</summary>
/// <param name="Id">Its ID in map files, for example "road".</param>
/// <param name="Name">Its name on screen.</param>
public sealed record LineKind(string Id, string Name)
{
    /// <summary>Every kind, in the palette's order.</summary>
    public static readonly IReadOnlyList<LineKind> All = new List<LineKind>
    {
        new("road", "Road"),
        new("path", "Path"),
        new("river", "River"),
        new("route", "Sea route"),
        new("wall", "Great wall"),
        new("cliff", "Cliff"),
    };

    /// <summary>The line of the pen: exactly what the hand drew. It is not in <see cref="All"/>, since it has an action of its own.</summary>
    public static readonly LineKind Pen = new LineKind("pen", "Pen line");

    /// <summary>Finds a kind by its ID.</summary>
    /// <param name="id">For example "road".</param>
    /// <returns>The kind, or null when this app does not know it.</returns>
    public static LineKind? Find(string id)
    {
        foreach (LineKind kind in All)
        {
            if (string.Equals(kind.Id, id, StringComparison.Ordinal))
            {
                return kind;
            }
        }

        return string.Equals(Pen.Id, id, StringComparison.Ordinal) ? Pen : null;
    }
}
