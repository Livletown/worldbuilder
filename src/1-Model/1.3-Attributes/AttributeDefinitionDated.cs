// AttributeDefinitionDated.cs
//
// WHAT: the part of AttributeDefinition ("partial class") for DATED MOVES
// of groups (format 1.10, ParentChange.cs): the checks, the family as it
// is at a date, and keeping the dated moves when a family is edited.
//
// HOW A DATE IS GIVEN: subset 1.3 knows nothing about dates, so the
// caller (subset 1.4, TimedAttributes) passes each date's ordering number
// ("orders": date ID to number) and the number of the date wanted.
//
// EDITING AT A DATE (KeepDatedParents): commands and the attribute window
// work on the family as it is at the date shown. When the result comes
// back, each group keeps its dated moves, and a larger group changed at
// that date changes what holds there: the dated move in effect, or the
// group's first larger group when no move is in effect yet. So moving a
// group in the side panel while 1204 is shown rewrites only what holds at
// 1204, which may have started earlier (the move in effect, or the start).
// A group with no dated move keeps the rule of 0.18.0: its larger group
// changes at every date. Moving from a date on is the "Move..." window's
// job (MoveGroupUnderCommand), which always writes a move at that date.
//
// LEVELS CHANGED: when the edit leaves a dated move pointing at a group
// that is gone or no longer just above (a level added, removed or changed
// in the attribute window), that move is dropped, not turned into "in no
// larger group": the history then falls back on the moves around it.
//
// WHY A SEPARATE FILE: AttributeDefinitionGroups.cs stays under the
// 300-line limit.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

/// <summary>Dated moves of groups (see the file header).</summary>
public sealed partial class AttributeDefinition
{
    /// <summary>True when a group of this family has dated moves (format 1.10).</summary>
    public bool HasParentChanges
    {
        get
        {
            foreach (ProvinceGroup group in Groups)
            {
                if (group.ParentChanges.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The dated move that holds at a date: the latest at or before it, or null.</summary>
    /// <param name="group">The group.</param>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date wanted.</param>
    /// <returns>The change, or null when none has started yet (or none names a known date).</returns>
    public static ParentChange? ChangeInEffect(ProvinceGroup group, IReadOnlyDictionary<string, double> orders, double upTo)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(orders);
        ParentChange? best = null;
        double bestOrder = double.NegativeInfinity;
        foreach (ParentChange change in group.ParentChanges)
        {
            if (orders.TryGetValue(change.DateId, out double order) && order <= upTo && order >= bestOrder)
            {
                best = change;
                bestOrder = order;
            }
        }

        return best;
    }

    /// <summary>
    /// The family as it is at a date: each group in the larger groups of its
    /// dated move in effect there (its dated moves stay listed).
    /// </summary>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date wanted.</param>
    /// <returns>A copy, or this same family when nothing moves.</returns>
    public AttributeDefinition WithParentsAt(IReadOnlyDictionary<string, double> orders, double upTo)
    {
        ArgumentNullException.ThrowIfNull(orders);
        if (Kind != AttributeKind.Groups || !HasParentChanges)
        {
            return this;
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in Groups)
        {
            ParentChange? change = ChangeInEffect(group, orders, upTo);
            groups.Add(change == null ? group : group.WithParents(change.ParentId, change.OtherParentIds));
        }

        return WithFamily(Levels, groups);
    }

    /// <summary>
    /// Brings this family's dated moves into an edited copy of it (see the
    /// file header). "this" is the family as stored (before any date);
    /// <paramref name="after"/> was made from the family as it was at the date.
    /// </summary>
    /// <param name="after">The edited family.</param>
    /// <param name="orders">Each date's ordering number, by date ID.</param>
    /// <param name="upTo">The number of the date edited, or null for the starting values.</param>
    /// <returns>The edited family with the dated moves, fitted to its groups.</returns>
    public AttributeDefinition KeepDatedParents(AttributeDefinition after, IReadOnlyDictionary<string, double> orders, double? upTo)
    {
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(orders);
        if (Kind != AttributeKind.Groups || after.Kind != AttributeKind.Groups || !HasParentChanges)
        {
            return after;
        }

        AttributeDefinition atDate = upTo == null ? this : WithParentsAt(orders, upTo.Value);
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup edited in after.Groups)
        {
            ProvinceGroup? stored = FindGroup(edited.Id);
            ProvinceGroup? seen = atDate.FindGroup(edited.Id);
            if (stored == null || seen == null || stored.ParentChanges.Count == 0)
            {
                groups.Add(edited);
                continue;
            }

            groups.Add(Merged(stored, seen, edited, after, upTo == null ? null : ChangeInEffect(stored, orders, upTo.Value)));
        }

        return after.WithFamily(after.Levels, groups);
    }

    /// <summary>A copy without the dated moves made at a date (the date is being deleted).</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>A copy, or this same family when no move is at that date.</returns>
    public AttributeDefinition WithoutParentChangesAt(string dateId)
    {
        ArgumentNullException.ThrowIfNull(dateId);
        if (Kind != AttributeKind.Groups || !HasParentChanges)
        {
            return this;
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in Groups)
        {
            List<ParentChange> kept = new List<ParentChange>(group.ParentChanges);
            kept.RemoveAll(change => change.DateId == dateId);
            groups.Add(kept.Count == group.ParentChanges.Count ? group : group.WithParentChanges(kept));
        }

        return WithFamily(Levels, groups);
    }

    // One group after an edit: its stored first larger groups and dated
    // moves, with the edit written where it holds (see the file header),
    // then fitted to the edited family.
    private static ProvinceGroup Merged(ProvinceGroup stored, ProvinceGroup seen, ProvinceGroup edited,
        AttributeDefinition after, ParentChange? inEffect)
    {
        string? firstParent = stored.ParentId;
        IReadOnlyList<string> firstOthers = stored.OtherParentIds;
        List<ParentChange> changes = new List<ParentChange>(stored.ParentChanges);
        bool moved = edited.ParentId != seen.ParentId || !ParentChange.SameIds(edited.OtherParentIds, seen.OtherParentIds);
        if (moved && inEffect != null)
        {
            changes[changes.IndexOf(inEffect)] = inEffect.WithParents(edited.ParentId, edited.OtherParentIds);
        }
        else if (moved)
        {
            firstParent = edited.ParentId;
            firstOthers = edited.OtherParentIds;
        }

        KeyValuePair<string?, List<string>> first = FitParents(after, edited.LevelId, firstParent, firstOthers);
        List<ParentChange> kept = new List<ParentChange>();
        foreach (ParentChange change in changes)
        {
            KeyValuePair<string?, List<string>> fitted = FitParents(after, edited.LevelId, change.ParentId, change.OtherParentIds);
            if (change.ParentId == null || fitted.Key != null)
            {
                kept.Add(change.WithParents(fitted.Key, fitted.Value));
            }
        }

        return edited.WithParents(first.Key, first.Value).WithParentChanges(kept);
    }

    // Larger groups that still fit the family: on the level just above,
    // each once; other ones only when overlaps are allowed. When the main
    // one is gone, the first other one takes its place.
    private static KeyValuePair<string?, List<string>> FitParents(AttributeDefinition family, string levelId,
        string? parentId, IReadOnlyList<string> otherIds)
    {
        int above = family.LevelIndex(levelId) + 1;
        List<string> fitting = new List<string>();
        List<string> candidates = new List<string>();
        if (parentId != null)
        {
            candidates.Add(parentId);
        }

        if (family.GroupsMayOverlap)
        {
            candidates.AddRange(otherIds);
        }

        foreach (string candidate in candidates)
        {
            ProvinceGroup? group = family.FindGroup(candidate);
            if (group != null && family.LevelIndex(group.LevelId) == above && !fitting.Contains(candidate))
            {
                fitting.Add(candidate);
            }
        }

        if (fitting.Count == 0)
        {
            return new KeyValuePair<string?, List<string>>(null, fitting);
        }

        string main = fitting[0];
        fitting.RemoveAt(0);
        return new KeyValuePair<string?, List<string>>(main, fitting);
    }

    // The dated-move rules (format 1.10): each change at its own date, and
    // its larger groups follow the same rules as the first ones.
    private static void CheckParentChanges(Family family, Dictionary<string, int> levelIndex, Dictionary<string, ProvinceGroup> groups)
    {
        foreach (ProvinceGroup group in family.Groups)
        {
            HashSet<string> dates = new HashSet<string>(StringComparer.Ordinal);
            foreach (ParentChange change in group.ParentChanges)
            {
                if (!dates.Add(change.DateId))
                {
                    throw new ArgumentException("The group '" + group.Name + "' moves twice at the same date.");
                }

                List<string> all = new List<string>();
                if (change.ParentId != null)
                {
                    all.Add(change.ParentId);
                }
                else if (change.OtherParentIds.Count > 0)
                {
                    throw new ArgumentException("The group '" + group.Name + "' moves into other larger groups but no main one.");
                }

                if (change.OtherParentIds.Count > 0 && !family.Overlapping)
                {
                    throw new ArgumentException("The group '" + group.Name + "' moves into several larger groups, but this family does not allow overlaps.");
                }

                all.AddRange(change.OtherParentIds);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string parentId in all)
                {
                    bool fits = seen.Add(parentId) && groups.TryGetValue(parentId, out ProvinceGroup? parent)
                        && levelIndex[parent.LevelId] == levelIndex[group.LevelId] + 1;
                    if (!fits)
                    {
                        throw new ArgumentException("The group '" + group.Name + "' moves into a group that is not on the level just above, or names one twice.");
                    }
                }
            }
        }
    }
}
