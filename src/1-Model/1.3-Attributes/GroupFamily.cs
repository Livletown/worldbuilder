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
//
// OVERLAPPING GROUPS (format 1.10, the project owner's choice after
// 0.18.0): in a family whose switch "groups may overlap" is on
// (AttributeDefinition.GroupsMayOverlap), a group may lie in SEVERAL groups
// of the level just above: its main parent (ParentId, the one an older app
// sees) and other parents (OtherParentIds). Its provinces then belong to
// each of those larger groups: selecting one selects them, and the larger
// level's map shows them striped in the colours of all of them. The owner
// wants this to navigate more easily with a suggestive hierarchy.
//
// DATED MOVES (format 1.10, the project owner's request "including through
// dates"): a group may move to another larger group from a date on
// (ParentChanges, ParentChange.cs). The family itself does not change with
// time; subset 1.4 works out each group's larger group at a date.
//
// TAGS AND HIDDEN (format 1.10): a group can carry tags (TagList.cs) and be
// hidden: a hidden group is left out of the lists (still drawn on the map),
// so a level with thousands of groups shows only the ones worked on.

using System;
using System.Collections.Generic;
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
    /// <param name="otherParentIds">Its other larger groups (overlapping families only, format 1.10); null means none.</param>
    /// <param name="tags">Its tags (cleaned by <see cref="TagList.Clean"/>); null means none.</param>
    /// <param name="hidden">True when it is left out of the lists (format 1.10).</param>
    /// <param name="parentChanges">Its dated moves to other larger groups (format 1.10); null means none.</param>
    public ProvinceGroup(string id, string name, MapColour colour, string levelId, string? parentId, ExtraFields? extras = null,
        bool favourite = false, int lastUsed = 0, IEnumerable<string>? otherParentIds = null, IEnumerable<string>? tags = null,
        bool hidden = false, IEnumerable<ParentChange>? parentChanges = null)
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
        OtherParentIds = otherParentIds == null ? new List<string>() : new List<string>(otherParentIds);
        Tags = TagList.Clean(tags);
        Hidden = hidden;
        ParentChanges = parentChanges == null ? new List<ParentChange>() : new List<ParentChange>(parentChanges);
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

    /// <summary>Its other larger groups, after the main one (format 1.10; empty unless its family allows overlaps).</summary>
    public IReadOnlyList<string> OtherParentIds { get; }

    /// <summary>Its tags, for example "draft" (format 1.10).</summary>
    public IReadOnlyList<string> Tags { get; }

    /// <summary>True when it is left out of the lists (format 1.10); it is still drawn on the map.</summary>
    public bool Hidden { get; }

    /// <summary>
    /// Its dated moves (format 1.10): from each change's date on, it lies in
    /// that change's larger groups instead (ParentChange.cs). ParentId and
    /// OtherParentIds hold before the first change. In a book worked out at
    /// a date (subset 1.4), ParentId and OtherParentIds already are the ones
    /// of that date.
    /// </summary>
    public IReadOnlyList<ParentChange> ParentChanges { get; }

    /// <summary>Every larger group it lies in: the main parent first, then the others.</summary>
    /// <returns>A new list of group IDs, empty for none.</returns>
    public List<string> AllParentIds()
    {
        List<string> all = new List<string>();
        if (ParentId != null)
        {
            all.Add(ParentId);
        }

        all.AddRange(OtherParentIds);
        return all;
    }

    /// <summary>
    /// A copy inside another main parent. Null takes it out of every larger
    /// group (its other parents too: "in no larger group" means none). The
    /// new main parent is taken out of the other parents, so it is not named twice.
    /// </summary>
    /// <param name="parentId">The new parent's ID, or null.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithParent(string? parentId)
    {
        List<string> others = new List<string>();
        if (parentId != null)
        {
            others.AddRange(OtherParentIds);
            others.Remove(parentId);
        }

        return new ProvinceGroup(Id, Name, Colour, LevelId, parentId, Extras, Favourite, LastUsed, others, Tags, Hidden, ParentChanges);
    }

    /// <summary>A copy starred, or not.</summary>
    /// <param name="favourite">True for a favourite.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithFavourite(bool favourite)
    {
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, favourite, LastUsed, OtherParentIds, Tags, Hidden, ParentChanges);
    }

    /// <summary>A copy with another "last used" counter.</summary>
    /// <param name="lastUsed">The new counter (bigger is more recent).</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithLastUsed(int lastUsed)
    {
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, Favourite, lastUsed, OtherParentIds, Tags, Hidden, ParentChanges);
    }

    /// <summary>A copy with other larger groups besides the main one (format 1.10).</summary>
    /// <param name="otherParentIds">The other parents' IDs (empty for none).</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithOtherParents(IEnumerable<string> otherParentIds)
    {
        ArgumentNullException.ThrowIfNull(otherParentIds);
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, Favourite, LastUsed, otherParentIds, Tags, Hidden, ParentChanges);
    }

    /// <summary>A copy with other tags and hidden or not (format 1.10).</summary>
    /// <param name="tags">The new tags.</param>
    /// <param name="hidden">True to leave it out of the lists.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithLabels(IEnumerable<string> tags, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, Favourite, LastUsed, OtherParentIds, tags, hidden, ParentChanges);
    }

    /// <summary>True when two groups say exactly the same thing.</summary>
    /// <param name="other">The other group.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(ProvinceGroup other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Name == other.Name && Colour == other.Colour && LevelId == other.LevelId
            && ParentId == other.ParentId && ReferenceEquals(Extras, other.Extras)
            && Favourite == other.Favourite && LastUsed == other.LastUsed
            && ParentChange.SameIds(OtherParentIds, other.OtherParentIds) && TagList.Same(Tags, other.Tags) && Hidden == other.Hidden
            && SameChanges(ParentChanges, other.ParentChanges);
    }

    /// <summary>A copy with other main and other larger groups; its dated moves stay.</summary>
    /// <param name="parentId">The main larger group, or null.</param>
    /// <param name="otherParentIds">The other larger groups.</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithParents(string? parentId, IEnumerable<string> otherParentIds)
    {
        ArgumentNullException.ThrowIfNull(otherParentIds);
        return new ProvinceGroup(Id, Name, Colour, LevelId, parentId, Extras, Favourite, LastUsed, otherParentIds, Tags, Hidden, ParentChanges);
    }

    /// <summary>A copy with other dated moves (format 1.10).</summary>
    /// <param name="parentChanges">The new dated moves (empty for none).</param>
    /// <returns>The copy.</returns>
    public ProvinceGroup WithParentChanges(IEnumerable<ParentChange> parentChanges)
    {
        ArgumentNullException.ThrowIfNull(parentChanges);
        return new ProvinceGroup(Id, Name, Colour, LevelId, ParentId, Extras, Favourite, LastUsed, OtherParentIds, Tags, Hidden, parentChanges);
    }

    // True when two lists of dated moves say the same thing, in the same order.
    private static bool SameChanges(IReadOnlyList<ParentChange> first, IReadOnlyList<ParentChange> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (!first[i].SameAs(second[i]))
            {
                return false;
            }
        }

        return true;
    }
}
