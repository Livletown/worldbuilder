// ClaimRules.cs
//
// WHAT: the special rules an edit can give ProvinceUpdater for deciding which
// province each changed area belongs to. Drawing a line needs none of them;
// merging, erasing and moving each need one or two.
//
// WHY ONE SMALL CLASS: without it, ProvinceUpdater.Apply would take a long
// list of optional parameters that most callers leave empty. Grouping them
// names each rule and keeps the call short.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Optional rules for ProvinceUpdater.Apply (see the file header). Every rule is off by default.</summary>
internal sealed class ClaimRules
{
    /// <summary>
    /// Merge and erase: maps a claiming province to the one that takes its
    /// place (for example the absorbed province to the kept one). Null: no renaming.
    /// </summary>
    public Func<string, string>? Rename { get; init; }

    /// <summary>
    /// For an area that no province claims by position: gives the province
    /// it belongs to anyway (an ID), or null. Erase: an empty lake joins
    /// the province around it. Move: empty space inside the moved outline
    /// joins the moved province. Called with the area and a position inside it.
    /// </summary>
    public Func<Face, Position, string?>? ClaimUnclaimed { get; init; }

    /// <summary>
    /// Move (and since step 10c also paste): the moved provinces, already
    /// taken out of the store, or new pasted ones. Areas given to one of
    /// their IDs by ClaimUnclaimed get its name and extra fields.
    /// </summary>
    public IReadOnlyList<Province>? DetachedProvinces { get; init; }

    /// <summary>
    /// Move: an area that nobody claims stays empty, instead of becoming a
    /// new province with an empty name (an empty hole left behind by a
    /// move is not a province the user asked for).
    /// </summary>
    public bool LeaveUnclaimedEmpty { get; init; }
}
