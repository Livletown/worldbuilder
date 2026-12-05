// Viewport.cs
//
// WHAT: which part of the map is on screen, and how big: the link between
// map positions (the units borders are stored in) and screen pixels.
//
//     screen = map * Scale + Offset        map = (screen - Offset) / Scale
//
// WHY: panning and zooming only change these three numbers (Scale, OffsetX,
// OffsetY); the map itself never moves. Keeping this arithmetic in one
// small class, with no screen code, lets tests check it exactly.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Pan and zoom state: map position to screen pixel and back (see the file header).</summary>
public sealed class Viewport
{
    /// <summary>The smallest allowed scale (pixels per map unit): very far out.</summary>
    public const double MinScale = 1e-4;

    /// <summary>
    /// The largest allowed scale: very far in. Not more, because the graphics
    /// library works with single-precision numbers (about 7 digits): on a map
    /// 10,000 units wide, a larger scale would put screen positions so far
    /// out that borders are drawn a pixel or two away from where clicks land
    /// (measured by the step 3 review at scale 10,000).
    /// </summary>
    public const double MaxScale = 1e3;

    /// <summary>Creates a viewport showing map position (0, 0) at the top-left corner, 1 pixel per map unit.</summary>
    public Viewport()
    {
        Scale = 1;
    }

    /// <summary>How many screen pixels one map unit covers (larger = zoomed in).</summary>
    public double Scale { get; private set; }

    /// <summary>Where map position (0, 0) is on screen, horizontally, in pixels.</summary>
    public double OffsetX { get; private set; }

    /// <summary>Where map position (0, 0) is on screen, vertically, in pixels.</summary>
    public double OffsetY { get; private set; }

    /// <summary>Turns a map position into a screen position.</summary>
    /// <param name="map">A map position.</param>
    /// <returns>The screen position in pixels. Example: scale 2, offset (10, 0): map (5, 5) gives screen (20, 10).</returns>
    public Position ToScreen(Position map)
    {
        return new Position((map.X * Scale) + OffsetX, (map.Y * Scale) + OffsetY);
    }

    /// <summary>Turns a screen position into a map position (the reverse of <see cref="ToScreen"/>).</summary>
    /// <param name="screen">A screen position in pixels.</param>
    /// <returns>The map position.</returns>
    public Position ToMap(Position screen)
    {
        return new Position((screen.X - OffsetX) / Scale, (screen.Y - OffsetY) / Scale);
    }

    /// <summary>Moves the map on screen, as when it is dragged.</summary>
    /// <param name="dx">Pixels to the right.</param>
    /// <param name="dy">Pixels down.</param>
    public void Pan(double dx, double dy)
    {
        OffsetX += dx;
        OffsetY += dy;
    }

    /// <summary>
    /// Zooms in or out while keeping the map position under
    /// <paramref name="screenAnchor"/> (normally the cursor) in place, as
    /// map apps do. The scale stays between <see cref="MinScale"/> and <see cref="MaxScale"/>.
    /// </summary>
    /// <param name="screenAnchor">The screen position that must not move.</param>
    /// <param name="factor">Greater than 1 zooms in, between 0 and 1 zooms out. Example: 2 doubles the size.</param>
    /// <exception cref="ArgumentException">When the factor is not greater than 0.</exception>
    public void ZoomAt(Position screenAnchor, double factor)
    {
        if (!(factor > 0) || double.IsInfinity(factor))
        {
            throw new ArgumentException("The zoom factor must be greater than 0.", nameof(factor));
        }

        Position anchorOnMap = ToMap(screenAnchor);
        Scale = Math.Clamp(Scale * factor, MinScale, MaxScale);

        // Choose the offset so that anchorOnMap lands on screenAnchor again.
        OffsetX = screenAnchor.X - (anchorOnMap.X * Scale);
        OffsetY = screenAnchor.Y - (anchorOnMap.Y * Scale);
    }

    /// <summary>Zooms and pans so that a map box fills the screen, centred, with a margin.</summary>
    /// <param name="box">The part of the map to show.</param>
    /// <param name="screenWidth">The screen area's width in pixels, greater than 0.</param>
    /// <param name="screenHeight">The screen area's height in pixels, greater than 0.</param>
    /// <param name="marginPixels">Empty space kept on each side, in pixels.</param>
    public void FitTo(BoundingBox box, double screenWidth, double screenHeight, double marginPixels)
    {
        double usableWidth = Math.Max(1, screenWidth - (2 * marginPixels));
        double usableHeight = Math.Max(1, screenHeight - (2 * marginPixels));
        double boxWidth = Math.Max(box.MaxX - box.MinX, 1e-9);
        double boxHeight = Math.Max(box.MaxY - box.MinY, 1e-9);

        // The smaller of the two scales, so the whole box fits both ways.
        Scale = Math.Clamp(Math.Min(usableWidth / boxWidth, usableHeight / boxHeight), MinScale, MaxScale);
        double centreX = (box.MinX + box.MaxX) / 2;
        double centreY = (box.MinY + box.MaxY) / 2;
        OffsetX = (screenWidth / 2) - (centreX * Scale);
        OffsetY = (screenHeight / 2) - (centreY * Scale);
    }

    /// <summary>The part of the map visible in a screen area of the given size.</summary>
    /// <param name="screenWidth">The screen area's width in pixels.</param>
    /// <param name="screenHeight">The screen area's height in pixels.</param>
    /// <returns>The visible map box.</returns>
    public BoundingBox VisibleMapBox(double screenWidth, double screenHeight)
    {
        Position topLeft = ToMap(new Position(0, 0));
        Position bottomRight = ToMap(new Position(screenWidth, screenHeight));
        return new BoundingBox(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
    }
}
