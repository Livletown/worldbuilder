// MapLook.cs
//
// WHAT: how the names of regions and the borders look on the map: whether
// names are shown, their font, colours, size and curve, which map modes
// show them, and which borders are drawn (every province border, or only
// the borders between different values). Example: the default look writes
// names in dark capitals with a light outline, along curves.
//
// WHY IN THE MODEL, AND SAVED IN THE MAP FILE: the project owner's choice
// (decision card, 6 December 2026): the look is part of the map, so it
// travels with the file to friends and into exported pictures, like the
// border styles. The screen (3.1) reads it and draws accordingly.
//
// WHY ONE RECORD: a record is never changed; a new look is made with
// "with" (for example look with { Bold = false }). Saving, undo-free
// switching and comparing two looks are then simple.
//
// THE STATE PANEL (format 1.22, 0.39.0): whether the card about the
// selected province's state is shown in the map's top-right corner, and
// which state and character attributes it lists. The project owner's
// choice (decision card, 7 December 2026): ticked in the panel, saved in
// the map, like the rest of the look.
//
// SUBSTATES (format 1.28, 0.50.0): whether the names of lower states are
// written over the colour of the state above them (SubstateLook.cs).
//
// SHORT AND LONG NAMES OF STATES (format 1.34, 0.79.0): which one is
// written on the map (StateNameStyle, StateNames.cs in subset 1.3).
//
// Fields written by a newer app version are kept unchanged (Extras), so
// a friend's newer settings survive a save with this version.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>How a name follows its region.</summary>
public enum LabelShape
{
    /// <summary>Along a gentle curve that follows the region (the default, as on Paradox maps).</summary>
    Curved,

    /// <summary>Along a straight line in the region's long direction.</summary>
    Straight,

    /// <summary>Always level, like ordinary text.</summary>
    Level,
}

/// <summary>Which borders are drawn.</summary>
public enum BorderDisplay
{
    /// <summary>Every province border, all alike (as before format 1.10).</summary>
    AllProvinces,

    /// <summary>Faint province borders, and strong borders between different values.</summary>
    FaintProvinces,

    /// <summary>Only the borders between different values (and coasts): provinces of one value look like one area.</summary>
    ValuesOnly,
}

/// <summary>How names and borders look (see the file header).</summary>
public sealed record MapLook
{
    /// <summary>The mode key of the "Provinces" map mode (each province its own colour) in <see cref="HiddenModes"/>.</summary>
    public const string ProvincesModeKey = "provinces";

    /// <summary>The look of a new map, and of a map saved before format 1.10.</summary>
    public static readonly MapLook Default = new MapLook();

    /// <summary>True to write the regions' names on the map (View menu).</summary>
    public bool ShowNames { get; init; }

    /// <summary>The font's name, for example "Georgia". A font missing on a computer is replaced by the usual one there.</summary>
    public string FontFamily { get; init; } = "Georgia";

    /// <summary>True for bold letters.</summary>
    public bool Bold { get; init; } = true;

    /// <summary>True for slanted (italic) letters.</summary>
    public bool Italic { get; init; }

    /// <summary>True to write names in capital letters ("CATHOLIC").</summary>
    public bool Capitals { get; init; } = true;

    /// <summary>Extra space between letters, as a share of the font size (0 = none, 0.15 = the default, up to 1).</summary>
    public double LetterSpacing { get; init; } = 0.15;

    /// <summary>How names follow their region.</summary>
    public LabelShape Shape { get; init; } = LabelShape.Curved;

    /// <summary>Size of names compared with the largest that fits (0.3 to 2; 1 = fits the region, the default 0.9 leaves a margin).</summary>
    public double SizeFactor { get; init; } = 0.9;

    /// <summary>Names smaller than this on screen, in pixels, are hidden (zoom in to see them). 4 to 40.</summary>
    public double SmallestPixels { get; init; } = 9;

    /// <summary>The letters' colour.</summary>
    public MapColour TextColour { get; init; } = new MapColour(0x2B, 0x26, 0x22);

    /// <summary>How opaque the names are (0.1 to 1).</summary>
    public double TextOpacity { get; init; } = 0.85;

    /// <summary>The colour of the thin outline round each letter, which keeps names readable on any colour.</summary>
    public MapColour OutlineColour { get; init; } = new MapColour(0xF4, 0xF0, 0xE6);

    /// <summary>The outline's width, as a share of the font size (0 = no outline, up to 0.3).</summary>
    public double OutlineWidth { get; init; } = 0.06;

    /// <summary>The map modes where names are NOT shown, by mode key (<see cref="ModeKey"/>). Empty: every mode shows names.</summary>
    public IReadOnlyList<string> HiddenModes { get; init; } = new List<string>();

    /// <summary>Which borders are drawn.</summary>
    public BorderDisplay Borders { get; init; } = BorderDisplay.AllProvinces;

    /// <summary>The colour of borders between different values (FaintProvinces and ValuesOnly).</summary>
    public MapColour ValueBorderColour { get; init; } = new MapColour(0x3C, 0x3C, 0x44);

    /// <summary>The width of borders between different values, in screen pixels (0.5 to 8).</summary>
    public double ValueBorderPixels { get; init; } = 1.6;

    /// <summary>
    /// True: in the map mode of a group level, the borders of the larger
    /// groups around it are drawn thicker, one step per level up (for
    /// example, with counties shown, duchy borders twice and kingdom
    /// borders three times as wide as county borders), as in Paradox games
    /// (the project owner's request, 6 December 2026).
    /// </summary>
    public bool LargerGroupBorders { get; init; }

    /// <summary>
    /// The user's own order of the map modes (format 1.21, the project
    /// owner's request of 7 December 2026), by mode key (<see cref="ModeKey"/>).
    /// Modes named here come first, in this order; the others follow in the
    /// usual order. Empty (the default): the usual order. A key of a mode
    /// that no longer exists is simply skipped.
    /// </summary>
    public IReadOnlyList<string> ModeOrder { get; init; } = new List<string>();

    /// <summary>True when the state panel is shown in the map's top-right corner (format 1.22; on by default).</summary>
    public bool ShowStatePanel { get; init; } = true;

    /// <summary>
    /// The IDs of the state attributes and character attributes the state
    /// panel lists (format 1.22), in no particular order: the panel follows
    /// the order of the attributes themselves. Empty: none.
    /// </summary>
    public IReadOnlyList<string> StatePanelAttributes { get; init; } = new List<string>();

    /// <summary>How the names of substates are written over the state shown (format 1.28; not written by default).</summary>
    public SubstateLook Substates { get; init; } = SubstateLook.Default;

    /// <summary>Whether states are written with their short or long names (format 1.34; short by default).</summary>
    public StateNameStyle StateNames { get; init; } = StateNameStyle.Default;

    /// <summary>True when the state panel lists an attribute.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>True when its ID is in <see cref="StatePanelAttributes"/>.</returns>
    public bool ShowsInStatePanel(string attributeId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        foreach (string id in StatePanelAttributes)
        {
            if (string.Equals(id, attributeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The same look with an attribute added to, or taken out of, the state
    /// panel's list. Example: <c>look.WithStatePanelAttribute("at-faith", true)</c>.
    /// </summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="shown">True to list it, false to take it out.</param>
    /// <returns>The new look (this one when nothing changes).</returns>
    public MapLook WithStatePanelAttribute(string attributeId, bool shown)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        if (ShowsInStatePanel(attributeId) == shown)
        {
            return this;
        }

        List<string> ids = new List<string>(StatePanelAttributes);
        if (shown)
        {
            ids.Add(attributeId);
        }
        else
        {
            ids.RemoveAll(id => string.Equals(id, attributeId, StringComparison.Ordinal));
        }

        return this with { StatePanelAttributes = ids };
    }

    /// <summary>Fields of the look written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>
    /// The key of a map mode in <see cref="HiddenModes"/> and <see cref="ModeOrder"/>:
    /// "provinces", the attribute's ID, or for a mode with a level key
    /// (a group level, a States level, "rulers"...) "attribute ID/level key".
    /// </summary>
    /// <param name="attributeId">The attribute's ID, or null for the Provinces mode.</param>
    /// <param name="levelId">For a group family: the level's ID; otherwise null.</param>
    /// <returns>The key.</returns>
    public static string ModeKey(string? attributeId, string? levelId)
    {
        if (attributeId == null)
        {
            return ProvincesModeKey;
        }

        return levelId == null ? attributeId : attributeId + "/" + levelId;
    }

    /// <summary>True when names are shown in a map mode (ShowNames on, and the mode not hidden).</summary>
    /// <param name="modeKey">The mode's key (<see cref="ModeKey"/>).</param>
    /// <returns>True to show names.</returns>
    public bool ShowsNamesIn(string modeKey)
    {
        ArgumentNullException.ThrowIfNull(modeKey);
        if (!ShowNames)
        {
            return false;
        }

        foreach (string hidden in HiddenModes)
        {
            if (string.Equals(hidden, modeKey, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The same look with every number brought within its allowed range and
    /// an empty font name replaced (used after reading a file or a window).
    /// </summary>
    /// <returns>A safe look.</returns>
    public MapLook Checked()
    {
        return this with
        {
            FontFamily = string.IsNullOrWhiteSpace(FontFamily) ? Default.FontFamily : FontFamily.Trim(),
            LetterSpacing = Within(LetterSpacing, 0, 1, Default.LetterSpacing),
            SizeFactor = Within(SizeFactor, 0.3, 2, Default.SizeFactor),
            SmallestPixels = Within(SmallestPixels, 4, 40, Default.SmallestPixels),
            TextOpacity = Within(TextOpacity, 0.1, 1, Default.TextOpacity),
            OutlineWidth = Within(OutlineWidth, 0, 0.3, Default.OutlineWidth),
            ValueBorderPixels = Within(ValueBorderPixels, 0.5, 8, Default.ValueBorderPixels),
        };
    }

    /// <summary>True when two looks are the same in every setting (the hidden modes and the mode order compared one by one).</summary>
    /// <param name="other">The other look.</param>
    /// <returns>True when equal.</returns>
    public bool SameAs(MapLook other)
    {
        ArgumentNullException.ThrowIfNull(other);
        // Lists are compared one by one below: a record's own comparison
        // would only check that they are the same list object.
        MapLook sameLists = this with
        {
            HiddenModes = other.HiddenModes,
            ModeOrder = other.ModeOrder,
            StatePanelAttributes = other.StatePanelAttributes,
            Substates = other.Substates,
            Extras = other.Extras,
        };
        if (!sameLists.Equals(other))
        {
            return false;
        }

        if (!SameTexts(HiddenModes, other.HiddenModes) || !SameTexts(ModeOrder, other.ModeOrder)
            || !SameTexts(StatePanelAttributes, other.StatePanelAttributes) || !Substates.SameAs(other.Substates)
            || Extras.Count != other.Extras.Count)
        {
            return false;
        }

        IReadOnlyList<KeyValuePair<string, string>> mine = Extras.All;
        IReadOnlyList<KeyValuePair<string, string>> theirs = other.Extras.All;
        for (int i = 0; i < mine.Count; i++)
        {
            if (mine[i].Key != theirs[i].Key || mine[i].Value != theirs[i].Value)
            {
                return false;
            }
        }

        return true;
    }

    // True when two lists hold the same texts in the same order.
    private static bool SameTexts(IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (!string.Equals(first[i], second[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    // A number within [low, high]; not a number at all gives the default.
    private static double Within(double value, double low, double high, double fallback)
    {
        if (double.IsNaN(value))
        {
            return fallback;
        }

        return Math.Clamp(value, low, high);
    }
}
