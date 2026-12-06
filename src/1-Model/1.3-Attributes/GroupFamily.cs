// GroupFamily.cs
//
// WHAT: the parts of a group family (step 7 part B): its LEVELS (for
// example "Area", then "Region", then "Empire", smallest first) and its
// GROUPS (for example "Léon", an area, inside "Brittany", a region).
// A family is an attribute of kind Groups (AttributeDefinition.Levels and
// .Groups); a province's value is the ID of its own group, the smallest
// one it belongs to. The larger groups follow from the parents.
//
// WHY THIS SHAPE (the project owner's choices, 5 December 2026):
//   - The user names everything: families, levels and groups. Nothing is
//     built in ("regions where we drink alcohol" is as good as "dioceses").
//   - Families are independent: a diocese may cover half of one region and
//     half of another, because they are in two different families.
//   - Inside a family, groups nest cleanly: each group has at most one
//     parent, on the level just above its own; so a province is in at most
//     one group per level.
//   - Provinces are never split by a group: a group is a set of whole provinces.
//
// FAVOURITE AND LAST USED (0.18.0, format 1.9): with thousands of groups
// (as many as the counties of a grand strategy game, the project owner's
// plan), the lists must show the groups being worked on first. A group can
// be a favourite (starred by the user), and remembers when it was last
// used: LastUsed is a counter, not a date (bigger = more recent; 0 = never),
// so the file does not depend on the computer's clock.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>One level of a group family, such as "Area" or "Region". Example: <c>new GroupLevel("lv-1", "Area")</c>.</summary>
public sealed class GroupLevel
{
    /// <summary>Creates a level.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewLevelId"/>.</param>
    /// <param name="name">The name shown to the user.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public GroupLevel(string id, string name, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The level's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}

/// <summary>
/// One group of provinces, on one level of its family, perhaps inside a
/// larger group (its parent). Example: <c>new ProvinceGroup("gr-1", "Léon", colour, "lv-area", "gr-brittany")</c>.
/// </summary>
public sealed class ProvinceGroup
{
    /// <summary>Creates a group.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewGroupId"/>.</param>
    /// <param name="name">The name shown to the user.</param>
    /// <param name="colour">Its colour on the map.</param>
    /// <param name="levelId">The ID of its level.</param>
    /// <param name="parentId">The ID of the group it lies in (on the next level up), or null for none.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    /// <param name="favourite">True when the user starred it (shown first in the lists).</param>
    /// <param name="lastUsed">When it was last used: bigger is more recent, 0 means never (see the file header).</param>
    public ProvinceGroup(string id, string name, MapColour colour, string levelId, string? parentId, ExtraFields? extras = null,
        bool favourite = false, int lastUsed = 0)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(levelId);
        Id = id;
        Name = name;
        Colour = colour;
        LevelId = levelId;
        ParentId = parentId;
        Extras = extras ?? ExtraFields.None;
        Favourite = favourite;
        LastUsed = Math.Max(0, lastUsed);
    }

    /// <summary>The group's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>Its colour on the map (in the map mode of its level).</summary>
    public MapColour Colour { get; }

    /// <summary>The ID of its level.</summary>
    public string LevelId { get; }

    /// <summary>The group it lies in, on the next level up, or null.</summary>
    public string? ParentId { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when the user starred it: the lists show it first (0.18.0).</summary>
    public bool Favourite { get; }

    /// <summary>When provinces were last put in it: bigger is more recent, 0 means never (0.18.0).</summary>
    public int LastUsed { get; }

    /// <summary>A copy inside another parent (or none).</summary>
    /// <param name="parentId">The new parent's ID, or null.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithParent(string? parentId)
    {
        return new ProvinceGroup(Id, Name, Colour, LevelId, parentId, Extras, Favourite, LastUsed);
    }

    /// <summary>A copy starred, or not.</summary>
    /// <param name="favourite">True for a favourite.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithFavourite(bool favourite)
    {
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, favourite, LastUsed);
    }

    /// <summary>A copy with another "last used" counter.</summary>
    /// <param name="lastUsed">The new counter (bigger is more recent).</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithLastUsed(int lastUsed)
    {
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, Favourite, lastUsed);
    }

    /// <summary>True when two groups say exactly the same thing.</summary>
    /// <param name="other">The other group.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(ProvinceGroup other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Name == other.Name && Colour == other.Colour && LevelId == other.LevelId
            && ParentId == other.ParentId && ReferenceEquals(Extras, other.Extras)
            && Favourite == other.Favourite && LastUsed == other.LastUsed;
    }
}
