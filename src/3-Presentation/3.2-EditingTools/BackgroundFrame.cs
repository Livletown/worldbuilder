// BackgroundFrame.cs
//
// WHAT: the frame of a background image that may be turned (0.42.0): its
// box before the turn ("Area", as in BackgroundImage) and its angle round
// the box's centre. It answers the Move image tool's questions: where are
// the corners and side middles on the map, is a position inside the
// picture, and what frame does a drag give (moved, resized, stretched,
// turned).
//
// HOW A TURNED PICTURE IS RESIZED: a position is first brought into the
// picture's OWN directions ("local": turned back round the centre), where
// the picture is an ordinary upright box and resizing is the same sum as
// for an unturned one. The new upright box is then turned back. Its centre
// moved, and the turn is always round the centre, so the new box is placed
// where its centre lands once turned: the corner (or side) opposite the
// dragged one then stays exactly where it was on the map.
//
// WHY PLAIN ARITHMETIC: the frame ends in the map file, so the sine and
// cosine come from PlainMath (CLAUDE.md rule 7), as in ShapeTransform.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>
/// An image's box and turn (see the file header). Example:
/// <c>new BackgroundFrame(new BoundingBox(0, 0, 200, 100), 90).Corners()</c> gives the corners turned a
/// quarter clockwise round (100, 50): (150, -50), (150, 150), (50, 150), (50, -50).
/// </summary>
public sealed class BackgroundFrame
{
    private readonly double cosine;
    private readonly double sine;

    /// <summary>Creates a frame.</summary>
    /// <param name="area">The box before the turn, in map units.</param>
    /// <param name="angleDegrees">The turn round the box's centre, clockwise on screen.</param>
    public BackgroundFrame(BoundingBox area, double angleDegrees)
    {
        Area = area;
        AngleDegrees = angleDegrees;
        Centre = new Position((area.MinX + area.MaxX) / 2, (area.MinY + area.MaxY) / 2);
        double radians = angleDegrees * Math.PI / 180.0;
        cosine = angleDegrees == 0 ? 1 : PlainMath.Cosine(radians);
        sine = angleDegrees == 0 ? 0 : PlainMath.Sine(radians);
    }

    /// <summary>The box before the turn.</summary>
    public BoundingBox Area { get; }

    /// <summary>The turn, in degrees.</summary>
    public double AngleDegrees { get; }

    /// <summary>The centre of the box (the turn leaves it in place).</summary>
    public Position Centre { get; }

    /// <summary>A position of the upright picture, turned to where it is on the map.</summary>
    /// <param name="local">A position in the picture's own directions.</param>
    /// <returns>The map position.</returns>
    public Position ToMap(Position local)
    {
        double dx = local.X - Centre.X;
        double dy = local.Y - Centre.Y;
        return new Position(Centre.X + (dx * cosine) - (dy * sine), Centre.Y + (dx * sine) + (dy * cosine));
    }

    /// <summary>A map position, turned back into the picture's own directions (the opposite of ToMap).</summary>
    /// <param name="map">A map position.</param>
    /// <returns>The position in the upright picture.</returns>
    public Position ToLocal(Position map)
    {
        double dx = map.X - Centre.X;
        double dy = map.Y - Centre.Y;
        return new Position(Centre.X + (dx * cosine) + (dy * sine), Centre.Y - (dx * sine) + (dy * cosine));
    }

    /// <summary>The four corners on the map: top-left, top-right, bottom-right, bottom-left of the upright picture.</summary>
    /// <returns>The corners (corner i + 2 is always opposite corner i).</returns>
    public List<Position> Corners()
    {
        return new List<Position>
        {
            ToMap(new Position(Area.MinX, Area.MinY)),
            ToMap(new Position(Area.MaxX, Area.MinY)),
            ToMap(new Position(Area.MaxX, Area.MaxY)),
            ToMap(new Position(Area.MinX, Area.MaxY)),
        };
    }

    /// <summary>The middles of the four sides on the map: top, right, bottom, left of the upright picture.</summary>
    /// <returns>The side middles (side i + 2 is always opposite side i).</returns>
    public List<Position> SideMiddles()
    {
        return new List<Position>
        {
            ToMap(new Position(Centre.X, Area.MinY)),
            ToMap(new Position(Area.MaxX, Centre.Y)),
            ToMap(new Position(Centre.X, Area.MaxY)),
            ToMap(new Position(Area.MinX, Centre.Y)),
        };
    }

    /// <summary>Says whether a map position is on the picture.</summary>
    /// <param name="map">The map position.</param>
    /// <returns>True inside the (turned) picture.</returns>
    public bool Contains(Position map)
    {
        return Area.Contains(ToLocal(map));
    }

    /// <summary>The box round the turned picture, on the map (for fitting the view on it).</summary>
    /// <returns>The smallest upright box holding the four turned corners.</returns>
    public BoundingBox Bounds()
    {
        return BoundingBox.Around(Corners());
    }

    /// <summary>The frame moved by a shift.</summary>
    /// <param name="dx">The shift across, in map units.</param>
    /// <param name="dy">The shift down.</param>
    /// <returns>The moved frame, same size and turn.</returns>
    public BackgroundFrame MovedBy(double dx, double dy)
    {
        return new BackgroundFrame(new BoundingBox(Area.MinX + dx, Area.MinY + dy, Area.MaxX + dx, Area.MaxY + dy), AngleDegrees);
    }

    /// <summary>The frame with another turn, round the same centre.</summary>
    /// <param name="angleDegrees">The new turn.</param>
    /// <returns>The turned frame.</returns>
    public BackgroundFrame TurnedTo(double angleDegrees)
    {
        return new BackgroundFrame(Area, angleDegrees);
    }

    /// <summary>The frame resized so that one corner follows the mouse and the opposite one stays still.</summary>
    /// <param name="corner">The corner dragged (0 top-left, then clockwise).</param>
    /// <param name="map">Where the mouse is, on the map.</param>
    /// <param name="keepProportions">True: the same factor across and down (the larger, so the corner never lags).</param>
    /// <param name="smallest">The smallest width or height allowed, in map units.</param>
    /// <returns>The new frame, same turn.</returns>
    public BackgroundFrame CornerDraggedTo(int corner, Position map, bool keepProportions, double smallest)
    {
        Position mouse = ToLocal(map);
        Position fixedCorner = ToLocal(Corners()[(corner + 2) % 4]);
        double width = Area.MaxX - Area.MinX;
        double height = Area.MaxY - Area.MinY;
        double newWidth = Math.Abs(mouse.X - fixedCorner.X);
        double newHeight = Math.Abs(mouse.Y - fixedCorner.Y);
        if (keepProportions)
        {
            double scale = Math.Max(newWidth / width, newHeight / height);
            scale = Math.Max(scale, smallest / Math.Min(width, height));
            newWidth = width * scale;
            newHeight = height * scale;
        }

        newWidth = Math.Max(newWidth, smallest);
        newHeight = Math.Max(newHeight, smallest);
        // The new box lies on the side of the fixed corner where the mouse is.
        double minX = mouse.X >= fixedCorner.X ? fixedCorner.X : fixedCorner.X - newWidth;
        double minY = mouse.Y >= fixedCorner.Y ? fixedCorner.Y : fixedCorner.Y - newHeight;
        return FromUpright(new BoundingBox(minX, minY, minX + newWidth, minY + newHeight));
    }

    /// <summary>The frame stretched one way so that one side follows the mouse and the opposite side stays still.</summary>
    /// <param name="side">The side dragged (0 top, 1 right, 2 bottom, 3 left).</param>
    /// <param name="map">Where the mouse is, on the map.</param>
    /// <param name="smallest">The smallest width or height allowed, in map units.</param>
    /// <returns>The new frame, same turn; the other direction keeps its size.</returns>
    public BackgroundFrame SideDraggedTo(int side, Position map, double smallest)
    {
        Position mouse = ToLocal(map);
        BoundingBox box = Area;
        if (side == 1 || side == 3)
        {
            double fixedX = side == 1 ? Area.MinX : Area.MaxX;
            double newWidth = Math.Max(Math.Abs(mouse.X - fixedX), smallest);
            double minX = mouse.X >= fixedX ? fixedX : fixedX - newWidth;
            box = new BoundingBox(minX, Area.MinY, minX + newWidth, Area.MaxY);
        }
        else
        {
            double fixedY = side == 2 ? Area.MinY : Area.MaxY;
            double newHeight = Math.Max(Math.Abs(mouse.Y - fixedY), smallest);
            double minY = mouse.Y >= fixedY ? fixedY : fixedY - newHeight;
            box = new BoundingBox(Area.MinX, minY, Area.MaxX, minY + newHeight);
        }

        return FromUpright(box);
    }

    // A new upright box (in this frame's own directions) placed on the map:
    // its centre goes where this frame's turn takes it (see the file header).
    private BackgroundFrame FromUpright(BoundingBox upright)
    {
        Position centre = ToMap(new Position((upright.MinX + upright.MaxX) / 2, (upright.MinY + upright.MaxY) / 2));
        double halfWidth = (upright.MaxX - upright.MinX) / 2;
        double halfHeight = (upright.MaxY - upright.MinY) / 2;
        BoundingBox area = new BoundingBox(centre.X - halfWidth, centre.Y - halfHeight, centre.X + halfWidth, centre.Y + halfHeight);
        return new BackgroundFrame(area, AngleDegrees);
    }
}
