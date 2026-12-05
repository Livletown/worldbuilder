// ShapeRecord.cs
//
// WHAT: what a river remembers, in memory only, about the shapes it changed
// (step 7b), so that its effect can be taken back exactly later:
//   - a WATER CHANNEL: the elements the carving touched, before and just
//     after it, the channel's outline (the area where land was removed), and
//     the borders that lay in it untouched (an island left in the fjord), so
//     that anything drawn in the water LATER can be noticed;
//   - a SPLIT: the lines of the borders that already lay along the river
//     before it split anything (the user's own borders, which switching
//     Split off must not erase).
//
// WHY IN MEMORY ONLY: the record names elements by ID and only makes sense
// while the map stays open. It is not written in the file: after the map is
// opened again, a channel can no longer be filled by switching it off (Undo
// or the pen still can), and switching Split off erases every border along
// the river.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>What a river remembers about the shapes it changed (see the file header).</summary>
public sealed class ShapeRecord
{
    private ShapeRecord(ElementStates? before, ElementStates? after, IReadOnlyList<Position>? channelArea,
        IReadOnlySet<string> untouchedInside, IReadOnlyList<IReadOnlyList<Position>> keptLines)
    {
        UntouchedInside = untouchedInside;
        Before = before;
        After = after;
        ChannelArea = channelArea;
        KeptLines = keptLines;
    }

    /// <summary>For a channel: the touched elements before the carving; null for a split.</summary>
    public ElementStates? Before { get; }

    /// <summary>For a channel: the same elements just after it; null for a split.</summary>
    public ElementStates? After { get; }

    /// <summary>For a channel: its closed outline; null for a split.</summary>
    public IReadOnlyList<Position>? ChannelArea { get; }

    /// <summary>For a channel: the IDs of borders lying in it that the carving did not touch.</summary>
    public IReadOnlySet<string> UntouchedInside { get; }

    /// <summary>For a split: the lines of the borders that lay along the river before it (empty for a channel).</summary>
    public IReadOnlyList<IReadOnlyList<Position>> KeptLines { get; }

    /// <summary>The record of a carved channel.</summary>
    /// <param name="before">The touched elements before the carving.</param>
    /// <param name="after">The same elements just after it.</param>
    /// <param name="channelArea">The channel's closed outline.</param>
    /// <param name="untouchedInside">The IDs of borders lying in the channel that the carving did not touch.</param>
    /// <returns>The record.</returns>
    public static ShapeRecord ForChannel(ElementStates before, ElementStates after, IReadOnlyList<Position> channelArea,
        IEnumerable<string> untouchedInside)
    {
        ArgumentNullException.ThrowIfNull(untouchedInside);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(channelArea);
        return new ShapeRecord(before, after, new List<Position>(channelArea),
            new HashSet<string>(untouchedInside, StringComparer.Ordinal), new List<IReadOnlyList<Position>>());
    }

    /// <summary>The record of a split.</summary>
    /// <param name="keptLines">The lines of the borders that already lay along the river.</param>
    /// <returns>The record.</returns>
    public static ShapeRecord ForSplit(IReadOnlyList<IReadOnlyList<Position>> keptLines)
    {
        ArgumentNullException.ThrowIfNull(keptLines);
        return new ShapeRecord(null, null, null, new HashSet<string>(), new List<IReadOnlyList<Position>>(keptLines));
    }
}
