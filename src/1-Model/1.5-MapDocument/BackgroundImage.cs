// BackgroundImage.cs
//
// WHAT: where a map's background image (a picture to trace over) is kept and
// where it lies on the map. The picture itself is NOT here: only its file
// name and its place.
//
// WHY ONLY A NAME: the project owner chose (5 December 2026) to save the image as a copy
// apart from the map's text: inside the same .worldmap file since 0.65.0
// (MapPackage.cs, 2.2), or BESIDE a text map. The text then stays small. The storage set (2.2) copies the picture next to the map and writes
// this name into the map file.
//
// WHY "A PLAIN IMAGE FILE NAME" ONLY: a map file can come from a friend. A
// name such as "../../secret.txt" would make the app read a file outside the
// map's folder, and "passwords.txt" a private file inside it (which the next
// save would copy beside the map). So only plain names (no folders) with an
// image ending are accepted, and never a Windows device name such as "CON"
// (IsPlainFileName; the check itself is PlainFileName.cs in subset 1.1,
// shared with the flags of states).
//
// THE TURN (0.43.0, format 1.23, the project owner's request "rotate the
// background image"): AngleDegrees turns the picture round the centre of
// Area, clockwise on screen for a positive angle. Area stays the picture's
// box BEFORE the turn: the turn itself never changes its width and height
// (only a stretch does), and an angle of 0 is the picture as before 0.43.0.

using System;

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A background image's file name and its place on the map.
/// Example: <c>new BackgroundImage("europe.background.png", new BoundingBox(0, 0, 1600, 1000))</c>.
/// </summary>
public sealed record BackgroundImage
{
    // The image kinds the app can show (those Avalonia's pictures read).
    private static readonly string[] ImageEndings = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" };

    /// <summary>Creates the description of a background image.</summary>
    /// <param name="fileName">A plain image file name (see IsPlainFileName), for example "europe.background.png".</param>
    /// <param name="area">Where the image lies, in map units; width and height above 0.</param>
    /// <exception cref="ArgumentException">The name has folder parts, or the area is empty or not finite.</exception>
    public BackgroundImage(string fileName, BoundingBox area)
        : this(fileName, area, 0)
    {
    }

    /// <summary>
    /// Creates the description of a turned background image (0.43.0). Example:
    /// <c>new BackgroundImage("europe.png", new BoundingBox(0, 0, 1600, 1000), 15)</c> turns it 15 degrees
    /// clockwise round (800, 500).
    /// </summary>
    /// <param name="fileName">A plain image file name (see IsPlainFileName).</param>
    /// <param name="area">Where the image lies BEFORE the turn, in map units; width and height above 0.</param>
    /// <param name="angleDegrees">The turn round the area's centre, in degrees; brought into -180 to 180 (370 becomes 10).</param>
    /// <exception cref="ArgumentException">The name has folder parts, the area is empty, or a number is not finite.</exception>
    public BackgroundImage(string fileName, BoundingBox area, double angleDegrees)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (!IsPlainFileName(fileName))
        {
            throw new ArgumentException("A background image name must be a plain file name: '" + fileName + "'.", nameof(fileName));
        }

        if (!IsValidArea(area))
        {
            throw new ArgumentException("A background image needs a finite area with a width and height above 0.", nameof(area));
        }

        if (!double.IsFinite(angleDegrees))
        {
            throw new ArgumentException("A background image's angle must be an ordinary number.", nameof(angleDegrees));
        }

        FileName = fileName;
        Area = area;
        AngleDegrees = NormalAngle(angleDegrees);
    }

    /// <summary>The image's file name, in the same folder as the map file.</summary>
    public string FileName { get; }

    /// <summary>Where the image lies on the map before its turn (its corners, in map units).</summary>
    public BoundingBox Area { get; }

    /// <summary>The turn round the centre of <see cref="Area"/>, in degrees, from -180 (excluded) to 180; 0 for none.</summary>
    public double AngleDegrees { get; }

    /// <summary>
    /// Brings an angle into the range above -180 and up to 180 degrees, so
    /// one turn is always written the same way. Example: 270 gives -90, -180 gives 180.
    /// </summary>
    /// <param name="degrees">Any finite angle.</param>
    /// <returns>The same turn, between -180 (excluded) and 180.</returns>
    public static double NormalAngle(double degrees)
    {
        // The remainder keeps the sign of "degrees" (C# "%"), so it is in
        // -360 to 360; at most one more full turn brings it into range.
        double angle = degrees % 360.0;
        if (angle > 180)
        {
            angle -= 360;
        }
        else if (angle <= -180)
        {
            angle += 360;
        }

        return angle == 0 ? 0 : angle;  // never "-0" in a file
    }

    /// <summary>
    /// Says whether a name is a plain image file name (PlainFileName, subset
    /// 1.1): no folders, no device name, an image ending.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True for names like "map.background.png"; false for "../x.png", "C:\x.png", "notes.txt" or "CON.png".</returns>
    public static bool IsPlainFileName(string name)
    {
        return PlainFileName.IsPlain(name, ImageEndings);
    }

    /// <summary>Says whether a name ends like an image file (.png, .jpg, .jpeg, .bmp, .gif or .webp, any letter case).</summary>
    /// <param name="name">A file name.</param>
    /// <returns>True for "map.PNG"; false for "notes.txt".</returns>
    public static bool HasImageEnding(string name)
    {
        return PlainFileName.HasEnding(name, ImageEndings);
    }

    /// <summary>Says whether an area can hold an image: finite corners, width and height above 0.</summary>
    /// <param name="area">The area.</param>
    /// <returns>True when the image can be drawn there.</returns>
    public static bool IsValidArea(BoundingBox area)
    {
        bool finite = double.IsFinite(area.MinX) && double.IsFinite(area.MinY)
            && double.IsFinite(area.MaxX) && double.IsFinite(area.MaxY);
        return finite && area.MaxX > area.MinX && area.MaxY > area.MinY;
    }
}
