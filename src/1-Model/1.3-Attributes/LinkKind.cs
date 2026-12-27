// LinkKind.cs
//
// WHAT: a kind of link between two states (format 1.12, StateFamily.cs),
// such as "substate" or "vassal", and how a state linked that way looks on
// the map modes of the levels above it: its colours (LinkColouring), and
// whether its name says whose it is.
//
// WHY FOUR WAYS TO COLOUR (format 1.33): the project owner's request of
// 27 December 2026. Before, a vassal either vanished into its overlord's
// colour or looked independent. Two ways in between were added: its own
// colour with stripes of its overlord's, or a shade of its overlord's
// colour. The name in italic with the overlord in brackets is a separate
// choice, since it goes with any colour (a state in its overlord's colour
// is named by View > Substate names, or on the map of its own level).
//
// WHY ON THE KIND OF LINK, not one choice for the whole map [inferred]:
// "vassal" and "tributary" can then look different, and the first two ways
// were already chosen there. How the colours are worked out: StateColours.cs.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>How a state linked to an upper state is coloured on the map modes above it.</summary>
public enum LinkColouring
{
    /// <summary>In its upper state's colour: it is not told apart (a substate).</summary>
    UpperColour,

    /// <summary>In its own colour, as if it were independent.</summary>
    OwnColour,

    /// <summary>In its own colour, with stripes of its upper state's colour (format 1.33).</summary>
    OwnColourStriped,

    /// <summary>In a slightly lighter or darker shade of its upper state's colour (format 1.33).</summary>
    UpperShade,
}

/// <summary>
/// A kind of link between two states, created by the user (see the file header).
/// Example: <c>new LinkKind("lk-1", "Vassal", LinkColouring.UpperShade, true)</c>:
/// under a blue France, Burgundy is light blue and named "Burgundy", with "(France)" under it.
/// </summary>
public sealed class LinkKind
{
    /// <summary>Creates a kind of link with one of the two oldest ways to colour.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewLinkKindId"/>.</param>
    /// <param name="name">The name shown to the user, such as "Substate".</param>
    /// <param name="drawnInUpperColour">True for <see cref="LinkColouring.UpperColour"/>, false for <see cref="LinkColouring.OwnColour"/>.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public LinkKind(string id, string name, bool drawnInUpperColour, ExtraFields? extras = null)
        : this(id, name, drawnInUpperColour ? LinkColouring.UpperColour : LinkColouring.OwnColour, false, extras)
    {
    }

    /// <summary>Creates a kind of link.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewLinkKindId"/>.</param>
    /// <param name="name">The name shown to the user, such as "Vassal".</param>
    /// <param name="colouring">How a state linked this way is coloured.</param>
    /// <param name="namedWithUpper">True to write its name in italic with its upper state in brackets.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public LinkKind(string id, string name, LinkColouring colouring, bool namedWithUpper, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Colouring = colouring;
        NamedWithUpper = namedWithUpper;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The kind's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>How a state linked this way is coloured on the map modes above it.</summary>
    public LinkColouring Colouring { get; }

    /// <summary>
    /// True when the name of a state linked this way is written on the map
    /// in italic, with its upper state in brackets under it: "Burgundy", then "(France)".
    /// </summary>
    public bool NamedWithUpper { get; }

    /// <summary>
    /// True when a state linked this way is not told apart from its upper
    /// state on the map modes above it (a substate); false when it is shown
    /// as a state of its own, in one of the three other ways.
    /// </summary>
    public bool DrawnInUpperColour
    {
        get { return Colouring == LinkColouring.UpperColour; }
    }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when two kinds say exactly the same thing.</summary>
    /// <param name="other">The other kind.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(LinkKind other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id && Name == other.Name && Colouring == other.Colouring && NamedWithUpper == other.NamedWithUpper
            && ReferenceEquals(Extras, other.Extras);
    }
}
