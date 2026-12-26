// MoveProvinceCommand.cs
//
// WHAT: the command "move province" (step 6b): a province is dragged to
// another place, keeping its ID and name, and can be fitted to the borders
// of the provinces it lands next to. With no offset and fitting on, it is
// the command "fit province to neighbours": the province stays where it is
// and only closes its thin gaps and overlaps.
//
// WHY: the project owner asked to move provinces and to "fit" them to their neighbours'
// borders. How the move works (lift out, shift, neighbours win, fill gaps)
// is explained in ProvinceMover.cs (1.1).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves (and optionally fits) one province. Example:
/// <c>editor.Execute(new MoveProvinceCommand("pv-a", new Position(50, 0), 5, 0.5))</c>
/// moves province "pv-a" 50 units to the right and closes gaps narrower than 5 units.
/// </summary>
public sealed class MoveProvinceCommand : IMapCommand
{
    private readonly string provinceId;
    private readonly Position offset;
    private readonly double fitDistance;
    private readonly double snapDistance;

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceId">The province to move.</param>
    /// <param name="offset">How far to move it, in map units.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise the widest gap or overlap to close, in map units.</param>
    /// <param name="snapDistance">The snap distance, in map units, greater than 0 (as for the pen). The outlines are drawn with the smaller FineSnap.From(snapDistance).</param>
    /// <exception cref="ArgumentException">When a distance is not a usable number.</exception>
    public MoveProvinceCommand(string provinceId, Position offset, double fitDistance, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!double.IsFinite(fitDistance) || fitDistance < 0)
        {
            throw new ArgumentException("The fit distance must be 0 or more.", nameof(fitDistance));
        }

        if (!double.IsFinite(snapDistance) || snapDistance <= 0)
        {
            throw new ArgumentException("The snap distance must be above 0.", nameof(snapDistance));
        }

        this.provinceId = provinceId;
        this.offset = offset;
        this.fitDistance = fitDistance;
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return offset.X == 0 && offset.Y == 0 ? "Fit province" : "Move province"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.HasProvince(provinceId))
        {
            return "The province no longer exists.";
        }

        // Drawn with the fine snap distance, as a moved group is
        // (TransformProvincesCommand.cs explains why).
        ProvinceChanges changes = map.MoveProvince(provinceId, offset, fitDistance, FineSnap.From(snapDistance));
        return changes.RefusalReason;
    }
}
