// BackgroundImage.cs
//
// WHAT: where a map's background image (a picture to trace over) is kept and
// where it lies on the map. The picture itself is NOT here: only its file
// name and its place.
//
// WHY ONLY A NAME: Alban chose (5 December 2026) to save the image as a copy
// BESIDE the map file, not inside it. The map file then stays small, plain
// text. The storage set (2.2) copies the picture next to the map and writes
// this name into the map file.
//
// WHY "A PLAIN IMAGE FILE NAME" ONLY: a map file can come from a friend. A
// name such as "../../secret.txt" would make the app read a file outside the
// map's folder, and "passwords.txt" a private file inside it (which the next
// save would copy beside the map). So only plain names (no folders) with an
// image ending are accepted, and never a Windows device name such as "CON"
// (IsPlainFileName).

using System;
using System.IO;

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

    // Names Windows keeps for devices (CON = the console, COM1 = a serial port...).
    private static readonly string[] WindowsDeviceNames =
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>Creates the description of a background image.</summary>
    /// <param name="fileName">A plain image file name (see IsPlainFileName), for example "europe.background.png".</param>
    /// <param name="area">Where the image lies, in map units; width and height above 0.</param>
    /// <exception cref="ArgumentException">The name has folder parts, or the area is empty or not finite.</exception>
    public BackgroundImage(string fileName, BoundingBox area)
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

        FileName = fileName;
        Area = area;
    }

    /// <summary>The image's file name, in the same folder as the map file.</summary>
    public string FileName { get; }

    /// <summary>Where the image lies on the map (its corners, in map units).</summary>
    public BoundingBox Area { get; }

    /// <summary>
    /// Says whether a name is a plain image file name: not empty, no folder
    /// separators, not "." or "..", no characters Windows forbids in names, an
    /// image ending, and not a Windows device name.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True for names like "map.background.png"; false for "../x.png", "C:\x.png", "notes.txt" or "CON.png".</returns>
    public static bool IsPlainFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name == "." || name == "..")
        {
            return false;
        }

        // Both separators are refused on every system, so a file made on
        // Windows behaves the same on a Mac and the other way round.
        if (name.Contains('/') || name.Contains('\\') || name.Contains(':'))
        {
            return false;
        }

        // The characters Windows does not allow in file names (the list of
        // .NET on Windows; on macOS this list is shorter, so it is spelled
        // out here to give the same answer everywhere).
        foreach (char letter in name)
        {
            if (letter < 32 || letter == '<' || letter == '>' || letter == '"' || letter == '|' || letter == '?' || letter == '*')
            {
                return false;
            }
        }

        if (name != Path.GetFileName(name) || !HasImageEnding(name))
        {
            return false;
        }

        // Windows treats these names as devices, even with an ending
        // ("CON.png") on older versions [established, Microsoft's "Naming
        // Files" page]; refused everywhere so files behave the same on a Mac.
        string baseName = name.Substring(0, name.IndexOf('.')).Trim().ToUpperInvariant();
        return Array.IndexOf(WindowsDeviceNames, baseName) < 0;
    }

    /// <summary>Says whether a name ends like an image file (.png, .jpg, .jpeg, .bmp, .gif or .webp, any letter case).</summary>
    /// <param name="name">A file name.</param>
    /// <returns>True for "map.PNG"; false for "notes.txt".</returns>
    public static bool HasImageEnding(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string ending = Path.GetExtension(name).ToLowerInvariant();
        return Array.IndexOf(ImageEndings, ending) >= 0;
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
