// MapModeSteps.cs (subset 3.3 Interface)
//
// WHAT: two small rules for the Select tool's clicks on map modes (0.34.0):
//   - Next: which mode a Ctrl+click shows: the next mode in the list
//     (after the last one, the first again); a Ctrl+right click shows the
//     previous one (before the first, the last);
//   - StateLevelOf: on which level of states a right click selects a
//     whole state, for each map mode of a States attribute.
//
// WHY: the project owner chose (December 2026) "next map mode in the list"
// for Ctrl+click. Wrapping round is our addition, so that clicking on and
// on visits every mode. Kept apart from the window so that it can be
// tested without one.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Rules for moving between map modes with clicks (see the file header).</summary>
public static class MapModeSteps
{
    /// <summary>
    /// The position of the next (or previous) mode, going round. Example:
    /// with 4 modes, Next(4, 3, false) is 0 and Next(4, 0, true) is 3.
    /// </summary>
    /// <param name="count">How many modes the list has.</param>
    /// <param name="current">The position of the mode shown.</param>
    /// <param name="previous">True for the previous mode, false for the next one.</param>
    /// <returns>The position, or -1 when the list has fewer than two modes.</returns>
    public static int Next(int count, int current, bool previous)
    {
        if (count < 2)
        {
            return -1;
        }

        int step = previous ? count - 1 : 1;  // "count - 1" forward is one step back, going round
        int start = current < 0 || current >= count ? 0 : current;
        return (start + step) % count;
    }

    /// <summary>
    /// The level of a States attribute's mode whose states a right click
    /// selects whole: the level of a level mode or of a state attribute's
    /// mode, and the top states (0) for the rulers', holders' and relations
    /// modes (they colour top states or their functions; inferred, simplest).
    /// </summary>
    /// <param name="levelKey">The mode's level key, or null.</param>
    /// <returns>The level, 0 for the top states.</returns>
    public static int StateLevelOf(string? levelKey)
    {
        if (StateLevels.TryReadLevel(levelKey, out int level))
        {
            return level;
        }

        if (FunctionMapModes.TryReadStateValueKey(levelKey, out string unusedAttributeId, out int valueLevel))
        {
            return valueLevel;
        }

        return 0;
    }
}
