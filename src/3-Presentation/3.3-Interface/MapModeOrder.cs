// MapModeOrder.cs (subset 3.3 Interface)
//
// WHAT: the user's own order of the map modes (format 1.21, saved in the
// map file as MapLook.ModeOrder):
//   - Apply: puts the modes of the usual list (MapModeList.Build) in the
//     user's order: the modes named in the order first, in that order,
//     then every other mode in the usual order (a new attribute's modes
//     therefore appear at the end). Keys 1 to 9 and 0 follow the new order;
//   - Moved: the order after moving one mode up or down, as the "Order of
//     map modes" window does (modes not shown keep their places).
// A mode is named by its key (MapLook.ModeKey): "provinces", an attribute's
// ID, or "attribute ID/level key".
//
// WHY: the project owner's request (7 December 2026): Ctrl+click shows the
// next map mode in the list, and the user can rearrange that list. He chose
// to keep the order in the map file, any mode anywhere, so friends get the
// same order. A key of a mode that no longer exists is skipped, not
// removed: undoing the removal of an attribute brings its place back.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The user's order of the map modes (see the file header).</summary>
public static class MapModeOrder
{
    /// <summary>
    /// The modes in the user's order, with their keys renumbered. Example:
    /// the usual list [Provinces, Culture, Religion] and the order
    /// ["at-religion"] give [Religion (key 1), Provinces (2), Culture (3)].
    /// </summary>
    /// <param name="modes">The usual list (MapModeList.Build).</param>
    /// <param name="order">Mode keys (MapLook.ModeOrder); empty for the usual order.</param>
    /// <returns>A new list.</returns>
    public static List<MapModeEntry> Apply(IReadOnlyList<MapModeEntry> modes, IReadOnlyList<string> order)
    {
        ArgumentNullException.ThrowIfNull(modes);
        ArgumentNullException.ThrowIfNull(order);
        List<MapModeEntry> placed = new List<MapModeEntry>();
        HashSet<int> used = new HashSet<int>();

        // First the modes the order names, in its order.
        foreach (string key in order)
        {
            for (int i = 0; i < modes.Count; i++)
            {
                if (!used.Contains(i) && KeyOf(modes[i]) == key)
                {
                    placed.Add(modes[i]);
                    used.Add(i);
                    break;
                }
            }
        }

        // Then the others, in the usual order.
        for (int i = 0; i < modes.Count; i++)
        {
            if (!used.Contains(i))
            {
                placed.Add(modes[i]);
            }
        }

        // Keys 1 to 9 and 0 go to the first ten modes of the new order.
        List<MapModeEntry> numbered = new List<MapModeEntry>();
        for (int i = 0; i < placed.Count; i++)
        {
            numbered.Add(placed[i] with { KeyLabel = MapModeList.KeyLabelFor(i) });
        }

        return numbered;
    }

    /// <summary>
    /// The order to save after moving one mode of the list shown one place
    /// up or down. The list shown may leave modes out (the tag filter, hidden
    /// attributes); they keep their places: the moved mode only jumps over
    /// its neighbour IN THE LIST SHOWN. Keys of modes that no longer exist
    /// keep their places too.
    /// Example: order [A, X, B] with X not shown, list shown [A, B]: moving
    /// B up gives [B, A, X].
    /// </summary>
    /// <param name="shown">The list as shown (after Apply).</param>
    /// <param name="position">The position in it of the mode to move.</param>
    /// <param name="up">True to move it one place up (earlier), false down.</param>
    /// <param name="all">Every mode of the map, even those not shown (MapModeList.Build with no filter).</param>
    /// <param name="oldOrder">The order saved so far.</param>
    /// <returns>The new order, or null when the mode cannot move (already first or last).</returns>
    public static List<string>? Moved(IReadOnlyList<MapModeEntry> shown, int position, bool up, IReadOnlyList<MapModeEntry> all,
        IReadOnlyList<string> oldOrder)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(oldOrder);
        int other = up ? position - 1 : position + 1;
        if (position < 0 || position >= shown.Count || other < 0 || other >= shown.Count)
        {
            return null;
        }

        // The full order: the saved keys (even of modes not shown or gone),
        // then every other mode of the map in the usual order. The list shown
        // follows this order, so its two neighbours are in it in the same order.
        List<string> keys = new List<string>();
        HashSet<string> named = new HashSet<string>(StringComparer.Ordinal);
        foreach (string key in oldOrder)
        {
            if (named.Add(key))
            {
                keys.Add(key);
            }
        }

        foreach (MapModeEntry mode in all)
        {
            if (named.Add(KeyOf(mode)))
            {
                keys.Add(KeyOf(mode));
            }
        }

        foreach (MapModeEntry mode in shown)
        {
            if (named.Add(KeyOf(mode)))
            {
                keys.Add(KeyOf(mode));  // should not happen: a shown mode is one of all
            }
        }

        // Take the moving key out, then put it just before (up) or just after (down) its neighbour.
        string moving = KeyOf(shown[position]);
        keys.Remove(moving);
        int neighbour = keys.IndexOf(KeyOf(shown[other]));
        keys.Insert(up ? neighbour : neighbour + 1, moving);
        return keys;
    }

    /// <summary>The key of a mode, as saved in the order. Example: "at-states/depth-1".</summary>
    /// <param name="mode">The mode.</param>
    /// <returns>Its key (MapLook.ModeKey).</returns>
    public static string KeyOf(MapModeEntry mode)
    {
        ArgumentNullException.ThrowIfNull(mode);
        return MapLook.ModeKey(mode.AttributeId, mode.LevelId);
    }
}
