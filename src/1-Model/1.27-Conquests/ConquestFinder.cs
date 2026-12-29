// ConquestFinder.cs
//
// WHAT: finds every province that changed between two dates, and says how
// (LandChange.cs). The first date is "before", the second "after".
//
// HOW THE KIND IS CHOSEN, the first that fits:
//   same holder before and after:
//     1. it had no overlord, now it has one           -> became a vassal
//     2. it had one, now it has none                  -> became independent
//     3. another overlord                             -> changed overlord
//   another holder:
//     4. nobody before / nobody after                 -> empty land taken / left empty
//     5. the new holder held nothing just before the change:
//          and the old one holds nothing any more     -> replaced by a new state
//          and the old one still holds land           -> became independent
//     6. the old holder holds nothing any more        -> annexed whole
//     7. a war with the state it was taken from       -> conquered
//     8. otherwise                                    -> gained without a war
// These rules are [inferred]: the map says who holds what, never why.
//
// WHEN, AND FROM WHOM: a province may change several times between the two
// dates. It is compared at both ends only, so one lost and won back did not
// change. "Since" is the date from which it stayed as it is at the end. For
// rule 7, the war must have been fought between the date before "since" and
// "since", against whoever held the province just before: a war ended fifty
// years earlier is not how the province was taken.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.Conquests;

/// <summary>Finds what changed between two dates (see the file header).</summary>
internal sealed class ConquestFinder
{
    private readonly TimedAttributes timed;
    private readonly WarList wars;
    private readonly LandHistory history;
    private readonly IReadOnlyList<string> provinceIds;

    // The states that hold land, by place of the date in the history; filled when asked for.
    private readonly Dictionary<int, HashSet<string>> holdersAt = new Dictionary<int, HashSet<string>>();

    /// <summary>Prepares a search.</summary>
    /// <param name="timed">The attributes with their history.</param>
    /// <param name="wars">The wars.</param>
    /// <param name="history">The states of the provinces, from the first date to the second.</param>
    /// <param name="provinceIds">Every province of the map.</param>
    public ConquestFinder(TimedAttributes timed, WarList wars, LandHistory history, IReadOnlyList<string> provinceIds)
    {
        this.provinceIds = provinceIds;
        this.timed = timed;
        this.wars = wars;
        this.history = history;
    }

    /// <summary>Finds the provinces that changed.</summary>
    /// <returns>The changes, in the order of the provinces.</returns>
    public List<LandChange> Find()
    {
        List<LandChange> changes = new List<LandChange>();
        foreach (string provinceId in provinceIds)
        {
            if (!IsSame(history.First, history.Last, provinceId))
            {
                changes.Add(ChangeOf(provinceId));
            }
        }

        return changes;
    }

    private HashSet<string> HoldersAt(int place)
    {
        if (!holdersAt.TryGetValue(place, out HashSet<string>? holders))
        {
            holders = new HashSet<string>(StringComparer.Ordinal);
            foreach (string provinceId in provinceIds)
            {
                string? holder = history.At(place).HolderOf(provinceId);
                if (holder != null)
                {
                    holders.Add(holder);
                }
            }

            holdersAt.Add(place, holders);
        }

        return holders;
    }

    // Same holder, under the same overlord.
    private static bool IsSame(LandAtDate one, LandAtDate other, string provinceId)
    {
        string? holder = one.HolderOf(provinceId);
        return holder == other.HolderOf(provinceId) && one.OverlordOf(holder) == other.OverlordOf(holder);
    }

    private LandChange ChangeOf(string provinceId)
    {
        LandAtDate first = history.First;
        LandAtDate last = history.Last;
        string? before = first.HolderOf(provinceId);
        string? after = last.HolderOf(provinceId);

        // Back in time from the second date, while the province stays the same.
        int since = history.Count - 1;
        while (since > 1 && IsSame(history.At(since - 1), last, provinceId))
        {
            since--;
        }

        string sinceId = history.At(since).DateId!;  // never the start: a later date follows it
        if (before == after)
        {
            return OverlordChange(provinceId, after!, sinceId);
        }

        LandChangeKind kind = KindOf(provinceId, before, after, since - 1, sinceId);
        return new LandChange(provinceId, kind, after, before, before, after, sinceId);
    }

    // Rules 1 to 3 of the file header.
    private LandChange OverlordChange(string provinceId, string holder, string sinceId)
    {
        string? overlordBefore = history.First.OverlordOf(holder);
        string? overlordAfter = history.Last.OverlordOf(holder);
        if (overlordAfter == null)
        {
            return new LandChange(provinceId, LandChangeKind.Independent, holder, overlordBefore, holder, holder, sinceId);
        }

        LandChangeKind kind = overlordBefore == null ? LandChangeKind.Vassalised : LandChangeKind.ChangedOverlord;
        return new LandChange(provinceId, kind, overlordAfter, overlordBefore, holder, holder, sinceId);
    }

    // Rules 4 to 8 of the file header. "justBefore" is the place, in the history, of the last date before the change.
    private LandChangeKind KindOf(string provinceId, string? before, string? after, int justBefore, string sinceId)
    {
        if (before == null)
        {
            return LandChangeKind.Settled;
        }

        if (after == null)
        {
            return LandChangeKind.Abandoned;
        }

        bool loserIsGone = !HoldersAt(history.Count - 1).Contains(before);
        if (!HoldersAt(justBefore).Contains(after))
        {
            return loserIsGone ? LandChangeKind.Replaced : LandChangeKind.Independent;
        }

        if (loserIsGone)
        {
            return LandChangeKind.Annexed;
        }

        HistoryDate since = timed.Timeline.Find(sinceId)!;
        double dateBefore = timed.Timeline.Previous(sinceId)?.Order ?? double.NegativeInfinity;
        bool war = wars.AreEnemies(history.At(justBefore).ChainOf(provinceId), history.Last.ChainOf(provinceId), dateBefore, since.Order);
        return war ? LandChangeKind.Conquered : LandChangeKind.Ceded;
    }
}
