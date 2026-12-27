// StateColours.cs
//
// WHAT: the colours and the name of a state on the map modes of states,
// following the kind of its link to its upper state (LinkKind.cs, format
// 1.33). Example, on "top states", with Burgundy a vassal of a blue France:
//   - own colour with stripes: Burgundy's red, striped with France's blue;
//   - shade: a slightly lighter blue;
//   - named with its upper state: "Burgundy", and "(France)" under it, in italic.
//
// WHERE THE COLOURS APPLY: only where the state is shown INSTEAD of a state
// above it, that is, when it lies deeper than the level of the map mode. On
// the map mode of its own level ("1 level down" for Burgundy) it has its
// plain colour, as substates always had [inferred: a map mode must remain
// where each state's own colour is seen]. The name is written the same way
// on every level, since it says something true everywhere.
//
// WHICH SHADE: six shades, lighter and darker in turn, given out by the
// state's place in the list of all states. Two vassals made one right after
// the other thus differ, and a shade stays the same through history, when
// vassals come and go. Known limits: two vassals of one overlord may get the
// same shade (some always do when there are seven or more); borders and
// names still tell them apart. Removing a state from the list gives the
// states made after it the next shade. A very light colour only gets darker, a very dark one only
// lighter: white cannot get any lighter.

using System;

namespace Worldbuilder.Model.Attributes;

/// <summary>Colours and names of states that lie under others (see the file header).</summary>
public static class StateColours
{
    /// <summary>How many different shades there are.</summary>
    public const int ShadeCount = 6;

    // How far each shade goes from the upper state's colour, towards white
    // (Lighter) or black (Darker): from 14 % to 46 %, so it stays "the same
    // colour, slightly different". The usual shades take both in turn; a
    // very light or very dark colour has six steps of one kind.
    private static readonly double[] UsualLighter = { 0.22, 0.34, 0.46 };
    private static readonly double[] UsualDarker = { 0.16, 0.27, 0.38 };
    private static readonly double[] SixSteps = { 0.14, 0.20, 0.26, 0.32, 0.38, 0.44 };

    // Below and above these brightnesses (0 black to 255 white), a colour is
    // "very dark" or "very light".
    private const double VeryDark = 50;
    private const double VeryLight = 205;

    private static readonly MapColour White = new MapColour(255, 255, 255);
    private static readonly MapColour Black = new MapColour(0, 0, 0);

    /// <summary>The main colour of a state shown on a level's map mode.</summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="shown">The state shown there (<see cref="AttributeDefinition.StateShownOnLevel"/>).</param>
    /// <param name="level">The level of the map mode, 0 for the top states.</param>
    /// <returns>Its own colour, or a shade of its upper state's.</returns>
    public static MapColour ColourOf(AttributeDefinition states, PoliticalState shown, int level)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(shown);
        return ColouringOf(states, shown, level) == LinkColouring.UpperShade
            ? Shade(UpperColour(states, shown, level), states.StatePosition(shown.Id))
            : shown.Colour;
    }

    /// <summary>The colour of the stripes over a state shown on a level's map mode.</summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="shown">The state shown there.</param>
    /// <param name="level">The level of the map mode.</param>
    /// <returns>Its upper state's colour as that map mode shows it, or null for no stripes.</returns>
    public static MapColour? StripeOf(AttributeDefinition states, PoliticalState shown, int level)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(shown);
        return ColouringOf(states, shown, level) == LinkColouring.OwnColourStriped ? UpperColour(states, shown, level) : null;
    }

    /// <summary>
    /// A colour a little lighter or darker than another. Example: shade 0 of
    /// a blue is a lighter blue, shade 1 a darker blue.
    /// </summary>
    /// <param name="colour">The colour to start from.</param>
    /// <param name="number">Which shade; 6 is the same as 0, and so on.</param>
    /// <returns>The shade.</returns>
    public static MapColour Shade(MapColour colour, int number)
    {
        int index = Math.Abs(number % ShadeCount);

        // The usual weights of red, green and blue in how bright a colour
        // looks (ITU-R recommendation BT.601).
        double brightness = (0.299 * colour.Red) + (0.587 * colour.Green) + (0.114 * colour.Blue);
        if (brightness > VeryLight)
        {
            return MapColour.Blend(colour, Black, SixSteps[index]);
        }

        if (brightness < VeryDark)
        {
            return MapColour.Blend(colour, White, SixSteps[index]);
        }

        return index % 2 == 0
            ? MapColour.Blend(colour, White, UsualLighter[index / 2])
            : MapColour.Blend(colour, Black, UsualDarker[index / 2]);
    }

    /// <summary>True when a state's name is written in italic with its upper state in brackets.</summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="state">The state.</param>
    /// <returns>True when it lies under a state by a kind of link that asks for it.</returns>
    public static bool IsNamedWithUpper(AttributeDefinition states, PoliticalState state)
    {
        return KindOf(states, state)?.NamedWithUpper == true;
    }

    /// <summary>
    /// The name of a state as written on the map: "Burgundy", or
    /// "Burgundy" with "(France)" on a second line when its kind of link asks
    /// for its upper state (subset 1.8, LabelLines.cs, writes that line small).
    /// The upper state is the one directly above, not the top one.
    /// </summary>
    /// <param name="states">The States attribute (as it is at the date shown).</param>
    /// <param name="state">The state.</param>
    /// <param name="style">Short or long names, for the state and for the one in brackets.</param>
    /// <returns>The name, of one line or of two separated by "\n"; "" for a state without a name, whatever is above it.</returns>
    public static string MapNameOf(AttributeDefinition states, PoliticalState state, StateNameStyle style)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(style);
        string name = OnOneLine(state.NameIn(style.Own));
        string upperName = IsNamedWithUpper(states, state) ? OnOneLine(states.FindState(state.UpperId!)!.NameIn(style.Overlord)).Trim() : "";
        return name.Trim().Length == 0 || upperName.Length == 0 ? name : name + "\n(" + upperName + ")";
    }

    // A line break typed inside a name would make a line of its own: it becomes a space.
    private static string OnOneLine(string name)
    {
        return name.Replace('\r', ' ').Replace('\n', ' ');
    }

    // How the state is coloured on this level: as its kind says when it lies
    // deeper than the level, plainly otherwise (see the file header).
    private static LinkColouring ColouringOf(AttributeDefinition states, PoliticalState shown, int level)
    {
        LinkKind? kind = KindOf(states, shown);
        return kind == null || states.StateLevel(shown.Id) <= level ? LinkColouring.OwnColour : kind.Colouring;
    }

    // The colour the same map mode gives the upper state, which may itself
    // be a shade, or hidden in the colour of the state above it. This climbs
    // one link at a time, and links never go round in a circle, so it ends.
    private static MapColour UpperColour(AttributeDefinition states, PoliticalState shown, int level)
    {
        return ColourOf(states, states.StateShownOnLevel(shown.UpperId!, level)!, level);
    }

    // The kind of a state's link to its upper state, or null when it has none.
    private static LinkKind? KindOf(AttributeDefinition states, PoliticalState state)
    {
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(state);
        return state.UpperId == null || state.KindId == null ? null : states.FindLinkKind(state.KindId);
    }
}
