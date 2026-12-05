// EraseBordersCommand.cs
//
// WHAT: the command "erase borders" (the eraser tool, step 6b). All the
// borders the user touched in one stroke of the eraser are erased together.
//
// WHY ONE COMMAND FOR ONE STROKE: dragging the eraser over five borders is
// one gesture, so one "Undo" must bring all five back. What erasing does to
// the provinces (join, open, vanish) is explained in BorderEraser.cs (1.1).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Erases borders. Example: <c>editor.Execute(new EraseBordersCommand(new[] { "bd-a" }))</c>
/// joins the two provinces on either side of border "bd-a".
/// </summary>
public sealed class EraseBordersCommand : IMapCommand
{
    private readonly List<string> borderIds;

    /// <summary>Prepares the command.</summary>
    /// <param name="borderIds">The borders to erase, at least one.</param>
    /// <exception cref="ArgumentException">When the list is empty.</exception>
    public EraseBordersCommand(IEnumerable<string> borderIds)
    {
        ArgumentNullException.ThrowIfNull(borderIds);
        this.borderIds = new List<string>(borderIds);
        if (this.borderIds.Count == 0)
        {
            throw new ArgumentException("Give at least one border to erase.", nameof(borderIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return borderIds.Count == 1 ? "Erase border" : "Erase borders"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        ProvinceChanges changes = map.EraseBorders(borderIds);
        return changes.RefusalReason;
    }
}
