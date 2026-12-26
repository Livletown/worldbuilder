// RiverEffects.cs
//
// WHAT: what a river does to the provinces around it (step 7b). Three
// separate on/off choices, all the user's (the project owner, 5 December 2026: "the user
// could toggle the three"), plus the width of the water channel:
//   - Magnet: lines drawn with the pen near the river snap onto it and
//     follow its course, so a border can run along the river exactly;
//   - Split: the river is also a border: it cuts the provinces it crosses;
//   - Channel: the river carves a strip of water (like a fjord): the land
//     inside the strip is removed, and the coasts on both sides follow it.
// With Channel on, Split adds nothing: the river runs through water, so
// there is no land left to cut along it.
//
// WHY A RECORD: a "record" is a small class whose instances are equal when
// all their values are equal, so "did the effects change?" is simply
// "old != new".

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// The effects of a river on the provinces (see the file header).
/// Example: <c>new RiverEffects(Magnet: false, Split: false, Channel: true, ChannelWidth: 8)</c>.
/// </summary>
/// <param name="Magnet">Pen lines near the river snap onto it.</param>
/// <param name="Split">The river cuts the provinces it crosses (no effect while Channel is on).</param>
/// <param name="Channel">The river carves a strip of water.</param>
/// <param name="ChannelWidth">The water channel's full width, in map units, above 0 (kept even while Channel is off).</param>
public sealed record RiverEffects(bool Magnet, bool Split, bool Channel, double ChannelWidth)
{
    /// <summary>No effect at all: the river is only drawn on top. Channel width 10.</summary>
    public static readonly RiverEffects None = new RiverEffects(false, false, false, 10);

    /// <summary>True when the width is a usable number (above 0, not infinite).</summary>
    public bool HasValidWidth
    {
        get { return ChannelWidth > 0 && !double.IsInfinity(ChannelWidth); }
    }

    /// <summary>
    /// How the river changes the shapes of provinces: a channel, a cut, or
    /// nothing. (The magnet changes no shape: it only helps the pen.)
    /// </summary>
    public RiverShaping Shaping
    {
        get
        {
            if (Channel)
            {
                return RiverShaping.Channel;
            }

            return Split ? RiverShaping.Split : RiverShaping.None;
        }
    }

    /// <summary>Throws when the width is not usable.</summary>
    /// <exception cref="ArgumentException">When the width is not above 0 or is infinite.</exception>
    public void CheckWidth()
    {
        if (!HasValidWidth)
        {
            throw new ArgumentException("The channel width must be a number above 0.");
        }
    }
}

/// <summary>How a river changes province shapes (worked out from its <see cref="RiverEffects"/>).</summary>
public enum RiverShaping
{
    /// <summary>Not at all.</summary>
    None,

    /// <summary>It is a border cutting the provinces it crosses.</summary>
    Split,

    /// <summary>It carves a strip of water.</summary>
    Channel,
}
