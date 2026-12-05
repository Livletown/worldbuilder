// TransformProvincesCommand.cs
//
// WHAT: the command "move, resize or turn provinces" (step 10c): every
// selected province is moved, resized and/or turned together, as one undo
// step. With a transform that changes nothing and a fit distance, it is
// "fit provinces": the whole selection is fitted to its neighbours in place. They keep their IDs, names and values. Like a single move, they
// never take land from other provinces: they fill only empty space.
//
// WHY: the merged Select tool moves a whole selection, and the Scale and
// rotate tool resizes and turns it. Doing every province in ONE placing
// (ProvinceMap.PlaceShapes, 1.1) keeps neighbours inside the selection
// together: moved one by one, the first would land on the second.
//
// "Regenerate border styles" (the project owner's request): when resizing,
// borders that still have their recipe are generated again at the new
// size (BorderRestyler.cs), instead of having their details resized too.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves, resizes or turns provinces together. Example:
/// <c>editor.Execute(new TransformProvincesCommand(new[] { "pv-a", "pv-b" }, ShapeTransform.Move(new Position(50, 0)), 0, 0.5))</c>.
/// </summary>
public sealed class TransformProvincesCommand : IMapCommand, ICopiesValues
{
    private readonly List<string> provinceIds;
    private readonly ShapeTransform transform;
    private readonly double fitDistance;
    private readonly double snapDistance;
    private readonly BorderRestyler? restyler;
    private Dictionary<string, string> valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="transform">The move, resize and turn.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise the widest gap or overlap to close, in map units.</param>
    /// <param name="snapDistance">The snap distance, in map units, above 0 (as for the pen). The outlines are drawn with the smaller FineSnap.From(snapDistance).</param>
    /// <param name="restyler">Null: borders are only resized. Otherwise, when the size changes, borders with a
    /// recipe are generated again at the new size.</param>
    /// <exception cref="ArgumentException">No province, or a distance that is not a usable number.</exception>
    public TransformProvincesCommand(IEnumerable<string> provinceIds, ShapeTransform transform, double fitDistance,
        double snapDistance, BorderRestyler? restyler = null)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(transform);
        this.provinceIds = new List<string>(provinceIds);
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }

        if (!double.IsFinite(fitDistance) || fitDistance < 0)
        {
            throw new ArgumentException("The fit distance must be 0 or more.", nameof(fitDistance));
        }

        if (!double.IsFinite(snapDistance) || snapDistance <= 0)
        {
            throw new ArgumentException("The snap distance must be above 0.", nameof(snapDistance));
        }

        this.transform = transform;
        this.fitDistance = fitDistance;
        this.snapDistance = snapDistance;
        this.restyler = restyler;
    }

    /// <inheritdoc/>
    public string Name
    {
        get
        {
            string what = provinceIds.Count == 1 ? "province" : "provinces";
            if (transform.ChangesNothing)
            {
                return "Fit " + what;
            }

            if (transform.Scale != 1)
            {
                return "Resize " + what;
            }

            return transform.AngleDegrees != 0 ? "Rotate " + what : "Move " + what;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string> ValuesFrom
    {
        get { return valuesFrom; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);
        // A transform that changes nothing is "fit in place": allowed only
        // with fitting, and refused when no border is near enough to fit to.
        bool fitInPlace = transform.ChangesNothing;
        if (fitInPlace && fitDistance <= 0)
        {
            return "The provinces were not moved.";
        }

        // Styles are generated again only when the size changes (a move or
        // a turn alone keeps the details at their size).
        Func<string, List<Position>?>? newLineOf = null;
        if (restyler != null && transform.Scale != 1)
        {
            double gap = 2 * FineSnap.From(snapDistance);
            newLineOf = borderId => restyler.NewLine(map, borderId, transform, gap);
        }

        List<ShapeToPlace> shapes = new List<ShapeToPlace>();
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                return "A selected province no longer exists.";
            }

            List<Position>? outline = map.TransformedOutline(provinceId, transform.Apply, newLineOf);
            if (outline == null)
            {
                return "Provinces with a hole (a lake or a province inside) cannot be moved yet.";
            }

            shapes.Add(new ShapeToPlace(provinceId, outline, string.Empty));
        }

        // The outlines are always drawn with the fine snap distance
        // (FineSnap.cs), as a styled pen line is. Bug found with a map of
        // the project owner: a moved outline used to be drawn with the
        // pen's snap distance (8 screen pixels). A styled border ("fjords")
        // comes closer than that to itself, so its close parts were glued
        // together: the moved province fell into a big province, tiny loop
        // provinces and stray lines. The outline's details already exist
        // (they were drawn, or regenerated just above), so nothing needs
        // the pen's coarse snap. Fitting, if on, still pulls the outlines
        // onto the neighbours' borders before they are drawn.
        double drawSnap = FineSnap.From(snapDistance);
        ProvinceChanges changes = map.PlaceShapes(shapes, fitDistance, drawSnap, out Dictionary<string, string> pieces, fitInPlace);
        valuesFrom = pieces;
        return changes.RefusalReason;
    }
}
