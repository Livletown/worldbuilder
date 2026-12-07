// NameLabelFlags.cs
//
// WHAT: another part of the NameLabels class ("partial class"): the FLAG of
// a state drawn on the map next to its name (format 1.20, the project
// owner's characters-and-states spec 2.6: "shown ... on the map next to the
// state's name"). In a map mode of states, with names shown, each state's
// name gets its flag (the one in use at the date shown) just before its
// first letter, upright, about as high as the name's letters.
//
// WHY THE SCREEN ASKS THROUGH A FUNCTION (FlagOfState): which flag a state
// has depends on the date shown and on the pictures the session keeps
// (EditingSession, subset 3.3); this subset only draws. Without the
// function (an export, a test) no flag is drawn, as the spec asks: flags
// are "not in exported pictures for now".
//
// KNOWN LIMIT: the flag is not part of the name's box (DrawnName.Box), which
// is used to skip names off screen and to keep names apart. So a flag can be
// cut at the screen's edge for a name just off screen, and can overlap a
// neighbouring name or stick out of a small region.
//
// WHY UPRIGHT, EVEN ALONG A CURVED NAME: a flag turned with the letters
// would look like a falling flag; upright, it reads like a Paradox map's
// coat of arms beside a name [inferred: the owner's model maps].

using System;
using Avalonia;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The flags beside the names of states (see the file header).</summary>
public sealed partial class NameLabels
{
    /// <summary>The flag's height, as a share of the name's font size.</summary>
    public const double FlagHeightPerSize = 0.8;

    /// <summary>
    /// Gives the flag picture of a state at the date shown (by state ID), or
    /// null for none; null (the default) draws no flag at all.
    /// </summary>
    public Func<string, IImage?>? FlagOfState { get; set; }

    /// <summary>How many flags the last picture drew (for tests).</summary>
    public int LastFlagCount { get; private set; }

    // Draws the flag of the name's state, if it has one, just before the
    // name's first letter (the context is already in map units).
    private void DrawFlag(DrawingContext context, DrawnName name, IRegionNaming naming)
    {
        if (FlagOfState == null)
        {
            return;
        }

        string? stateId = naming.StateIdOfRegion(name.Key);
        IImage? picture = stateId == null ? null : FlagOfState(stateId);
        if (picture == null)
        {
            return;
        }

        Size size = FlagPictures.SizeAtHeight(picture, name.Size * FlagHeightPerSize);

        // The flag's centre: back from the name's start, along its direction,
        // by a small gap and half the flag's width.
        double back = (name.Size * 0.25) + (size.Width / 2);
        double centreX = name.Start.X - (name.StartDirection.X * back);
        double centreY = name.Start.Y - (name.StartDirection.Y * back);

        // The picture is drawn at its own size, scaled and moved by a
        // transform: Avalonia's vector pictures (DrawingImage) are placed
        // wrongly when asked to fill a far-away, resized rectangle directly
        // (their move is scaled too, and their clip then hides them).
        Size own = picture.Size;
        if (!(own.Width > 0) || !(own.Height > 0))
        {
            return;
        }

        Matrix place = Matrix.CreateScale(size.Width / own.Width, size.Height / own.Height)
            * Matrix.CreateTranslation(centreX - (size.Width / 2), centreY - (size.Height / 2));
        using (context.PushTransform(place))
        {
            context.DrawImage(picture, new Rect(own));
        }

        LastFlagCount++;
    }
}
