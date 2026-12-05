// Province.cs
//
// WHAT: a province, described by the borders that surround it.
//
// WHY: with shared borders (design decision 6) a province does not own a
// shape of its own; it lists the borders around it. Moving a border then
// changes both neighbouring provinces at once, so they can never overlap or
// leave a gap.
//
// How the outline is written: a province has one or more RINGS. A ring is a
// closed walk along borders: each step follows one border, either in its own
// direction (start to end) or backwards. The end of each step is the start of
// the next one, and the last step comes back to where the first one began.
//   - Ring 0 is the outer edge of the province.
//   - Any further rings are holes: a lake, or another province lying inside.
//
// Province names are plain text in any language. Owners, cultures and other
// attributes arrive in later steps (subsets 1.3 and 1.4).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>One step of a ring: follow a border forwards or backwards.</summary>
/// <param name="BorderId">The border to follow.</param>
/// <param name="Reversed">False: walk from the border's start to its end. True: from end to start.</param>
public readonly record struct BorderStep(string BorderId, bool Reversed);

/// <summary>A closed walk along borders (see the file header for the rules).</summary>
public sealed class ProvinceRing
{
    /// <summary>Creates a ring from its steps, in walking order.</summary>
    /// <param name="steps">The steps. Copied.</param>
    public ProvinceRing(IEnumerable<BorderStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        Steps = new List<BorderStep>(steps);
    }

    /// <summary>The steps of the ring, in walking order.</summary>
    public IReadOnlyList<BorderStep> Steps { get; }
}

/// <summary>
/// A province: a name and the rings of borders around it.
/// Example: an island province has one ring made of a single loop border.
/// </summary>
public sealed class Province
{
    /// <summary>Creates a province.</summary>
    /// <param name="id">Stable ID, normally made by <see cref="StableIds.NewProvinceId"/>.</param>
    /// <param name="name">Display name, any text (may be empty).</param>
    /// <param name="rings">Ring 0 is the outer edge; further rings are holes. Copied.</param>
    /// <param name="extras">Fields from newer file versions (null means none).</param>
    public Province(string id, string name, IEnumerable<ProvinceRing> rings, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(rings);
        Id = id;
        Name = name;
        Rings = new List<ProvinceRing>(rings);
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The province's stable ID, unique in the map.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>Ring 0 is the outer edge; any others are holes.</summary>
    public IReadOnlyList<ProvinceRing> Rings { get; }

    /// <summary>Fields written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}
