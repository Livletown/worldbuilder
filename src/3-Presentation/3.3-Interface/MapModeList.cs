// MapModeList.cs (subset 3.3 Interface)
//
// WHAT: the list of map modes of a map, in the order they are shown and
// numbered (step 8):
//   1  Provinces (each its own colour)
//   2  Culture
//   3  Geography: Region      (a group family: one mode per level,
//   4  Geography: Area        largest level first)
//   5  States: top states     (states, format 1.12: one mode per level,
//   6  States: 1 level down    top states first)
//   7  States: rulers         (format 1.15, when the states have functions:
//   8  States: rulers' lineages  FunctionMapModes.cs, subset 1.9)
//   9  States: holders of Chancellor
//  10  States: rulers' Religion  (format 1.16: one per character attribute, last
//                                 so older maps keep their keys)
//  11  States: Political system (top states)  (format 1.18: one per state
//  12  States: Political system (1 level down)  attribute and level, after
//                                 all of these, for the same reason)
//  13  States: relations (click a state)  (format 1.19: once the map has a
//                                 relation or a league; the window adds the
//                                 chosen state, MainWindowRelations.cs)
//   ...
// Key 1 shows mode 1, key 2 mode 2, ... key 9 mode 9, and key 0 mode 10.
// Modes after the tenth have no key; they are still in the "Map mode" list.
//
// HIDDEN AND TAGS (format 1.11): hidden attributes are left out unless
// "Show hidden" is ticked (View menu), and the "Tag" list next to the map
// modes keeps only the attributes with one tag. A "Rulers' <attribute>"
// mode (format 1.16) is kept when its States attribute OR its character
// attribute has the tag; a state attribute's mode (format 1.18) likewise.
//
// WHY A SEPARATE CLASS: the window's "Map mode" list, the keys and the tests all
// need the same list in the same order. Building it here, from the
// attribute book alone, keeps that order in one place and makes it
// testable without a window.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One map mode: what it shows, its name and its key.</summary>
/// <param name="AttributeId">The attribute shown, or null for plain provinces.</param>
/// <param name="LevelId">For a group family: the level shown; for States: a level key (StateLevels.cs); otherwise null.</param>
/// <param name="Name">Its name, for example "Geography: Region" (the list shows "3  Geography: Region").</param>
/// <param name="KeyLabel">The key that shows it ("1" to "9", "0"), or "" when it has none.</param>
public sealed record MapModeEntry(string? AttributeId, string? LevelId, string Name, string KeyLabel);

/// <summary>Builds the numbered list of map modes of a map (see the file header).</summary>
public static class MapModeList
{
    /// <summary>How many modes have a key (1 to 9, then 0 for the tenth).</summary>
    public const int ModesWithKeys = 10;

    /// <summary>The map modes of a map, in order: plain provinces first, then each attribute.</summary>
    /// <param name="book">The map's attribute book.</param>
    /// <param name="showHidden">True to list hidden attributes too (format 1.11).</param>
    /// <param name="tag">Only the attributes with this tag (format 1.11), or null for all.</param>
    /// <param name="deepestStateLevel">
    /// For a States attribute (by ID): the deepest level it reaches at any
    /// date (TimedAttributes.DeepestStateLevelEver); null to use the levels
    /// of the book given.
    /// </param>
    /// <param name="characters">The characters and functions (format 1.15), for the rulers' and holders' modes; null for none.</param>
    /// <returns>The modes. Attributes made by a newer app are left out (they cannot be shown).</returns>
    public static List<MapModeEntry> Build(AttributeBook book, bool showHidden = true, string? tag = null, Func<string, int>? deepestStateLevel = null,
        CharacterBook? characters = null)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<MapModeEntry> modes = new List<MapModeEntry>();
        modes.Add(new MapModeEntry(null, null, "Provinces", KeyLabelFor(0)));
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            // Hidden ones and other tags are left out: the keys 1 to 9 then
            // reach the modes the user is working with.
            if (attribute.Hidden && !showHidden)
            {
                continue;
            }

            if (tag != null && !HasTag(attribute, tag))
            {
                int deepestTagged = attribute.Kind != AttributeKind.States ? 0
                    : deepestStateLevel == null ? attribute.DeepestStateLevel() : deepestStateLevel(attribute.Id);
                AddTaggedRulerValueModes(modes, attribute, characters, showHidden, tag, deepestTagged);
                continue;
            }

            if (attribute.Kind == AttributeKind.Groups)
            {
                // One mode per level, largest (last in the list) first.
                for (int i = attribute.Levels.Count - 1; i >= 0; i--)
                {
                    string levelId = attribute.Levels[i].Id;
                    modes.Add(new MapModeEntry(attribute.Id, levelId, MapLegend.TitleOf(attribute, levelId), KeyLabelFor(modes.Count)));
                }
            }
            else if (attribute.Kind == AttributeKind.States)
            {
                // One mode per level, the top states first (format 1.12).
                int deepest = deepestStateLevel == null ? attribute.DeepestStateLevel() : deepestStateLevel(attribute.Id);
                for (int level = 0; level <= deepest; level++)
                {
                    string key = StateLevels.KeyOf(level);
                    modes.Add(new MapModeEntry(attribute.Id, key, MapLegend.TitleOf(attribute, key), KeyLabelFor(modes.Count)));
                }

                // Rulers and holders of functions (format 1.15), only when the states have functions.
                CharacterBook people = characters ?? CharacterBook.Empty;
                foreach (string key in FunctionMapModes.KeysOf(attribute, people, showHidden, deepest))
                {
                    modes.Add(new MapModeEntry(attribute.Id, key, FunctionMapModes.TitleOf(attribute, key, people), KeyLabelFor(modes.Count)));
                }
            }
            else if (attribute.Kind != AttributeKind.FromNewerApp)
            {
                modes.Add(new MapModeEntry(attribute.Id, null, MapLegend.TitleOf(attribute, null), KeyLabelFor(modes.Count)));
            }
        }

        return modes;
    }

    // With a tag chosen, a States attribute without the tag still lists the
    // "Rulers' <attribute>" modes of character attributes WITH the tag
    // (format 1.16): the tag "religion" then shows "States: rulers' Religion".
    // The same for the modes of state attributes with the tag (format 1.18).
    private static void AddTaggedRulerValueModes(List<MapModeEntry> modes, AttributeDefinition attribute, CharacterBook? characters, bool showHidden,
        string tag, int deepest)
    {
        if (attribute.Kind != AttributeKind.States || characters == null)
        {
            return;
        }

        foreach (string key in FunctionMapModes.KeysOf(attribute, characters, showHidden, deepest))
        {
            AttributeDefinition? shown = FunctionMapModes.CharacterAttributeOf(key, characters) ?? FunctionMapModes.StateAttributeOf(key, characters);
            if (shown != null && TagList.Has(shown.Tags, tag))
            {
                modes.Add(new MapModeEntry(attribute.Id, key, FunctionMapModes.TitleOf(attribute, key, characters), KeyLabelFor(modes.Count)));
            }
        }
    }

    // True when the attribute carries the tag, or (a group family) when
    // one of its groups does: tagging a few groups "north" then keeps
    // their family's map modes in the "north" filter too.
    private static bool HasTag(AttributeDefinition attribute, string tag)
    {
        if (TagList.Has(attribute.Tags, tag))
        {
            return true;
        }

        foreach (ProvinceGroup group in attribute.Groups)
        {
            if (TagList.Has(group.Tags, tag))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The position in the list of the mode a key shows: D1 (or NumPad1)
    /// gives 0, D2 gives 1, ... D9 gives 8, D0 gives 9.
    /// </summary>
    /// <param name="key">The key pressed.</param>
    /// <returns>The position, or -1 for any other key.</returns>
    public static int PositionOfKey(Key key)
    {
        if (key >= Key.D1 && key <= Key.D9)
        {
            return key - Key.D1;
        }

        if (key >= Key.NumPad1 && key <= Key.NumPad9)
        {
            return key - Key.NumPad1;
        }

        if (key == Key.D0 || key == Key.NumPad0)
        {
            return 9;
        }

        return -1;
    }

    /// <summary>
    /// The position of a mode in the list. When a group family's level is
    /// not found (it was deleted), the family's first mode (its largest
    /// level) is used; a state attribute's level that is gone (the states
    /// became shallower) falls back to that state attribute's top-level
    /// mode; when the attribute is not found, plain provinces (0).
    /// </summary>
    /// <param name="modes">The list from Build.</param>
    /// <param name="attributeId">The attribute, or null for plain provinces.</param>
    /// <param name="levelId">The level, or null.</param>
    /// <returns>The position, from 0.</returns>
    public static int PositionOf(IReadOnlyList<MapModeEntry> modes, string? attributeId, string? levelId)
    {
        ArgumentNullException.ThrowIfNull(modes);
        if (levelId != null && FunctionMapModes.TryReadStateValueKey(levelId, out string stateAttributeId, out int level) && level > 0)
        {
            int found = PositionOf(modes, attributeId, levelId, exactOnly: true);
            return found >= 0 ? found : PositionOf(modes, attributeId, FunctionMapModes.StateValueKeyOf(stateAttributeId, 0));
        }

        return PositionOf(modes, attributeId, levelId, exactOnly: false);
    }

    // The position of a mode; when not found, the attribute's first mode
    // (or plain provinces, 0), or -1 when only an exact match is wanted.
    private static int PositionOf(IReadOnlyList<MapModeEntry> modes, string? attributeId, string? levelId, bool exactOnly)
    {
        int familyFirst = -1;
        for (int i = 0; i < modes.Count; i++)
        {
            if (modes[i].AttributeId != attributeId)
            {
                continue;
            }

            if (modes[i].LevelId == levelId)
            {
                return i;
            }

            if (familyFirst < 0)
            {
                familyFirst = i;
            }
        }

        if (exactOnly)
        {
            return -1;
        }

        return familyFirst >= 0 ? familyFirst : 0;
    }

    // "1" for position 0, ... "9" for position 8, "0" for position 9, "" after.
    internal static string KeyLabelFor(int position)
    {
        if (position < 9)
        {
            return (position + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return position == 9 ? "0" : "";
    }
}
