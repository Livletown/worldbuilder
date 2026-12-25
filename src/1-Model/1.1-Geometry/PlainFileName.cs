// PlainFileName.cs
//
// WHAT: says whether a name written in a map file is a PLAIN picture file
// name: one file in the map's own folder, such as "Europe.background.png"
// or "flag-3f9a0c1d2e4b.svg", and nothing else.
//
// WHY: a map file can come from a friend. A name such as "../../secret.txt"
// would make the app read a file outside the map's folder, and
// "passwords.txt" a private file inside it (which the next save would copy
// beside the map). So only plain names (no folders) with an allowed ending
// are accepted, and never a Windows device name such as "CON". Background
// images (subset 1.5, BackgroundImage.cs) flags of states and portraits (subset 1.9,
// StateFlag.cs, format 1.20) both use this check, each with its own endings.
//
// WHY IN GEOMETRY: like ExtraFields and StableIds, it is a small helper that
// several subsets need, and Geometry is the one subset all of them may use.
// It only looks at the text of a name: it never touches the disk, so this
// subset still knows nothing about files.

using System;
using System.Collections.Generic;
using System.IO;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// Checks plain file names (see the file header).
/// Example: <c>PlainFileName.IsPlain("map.png", new[] { ".png" })</c> is true; <c>"../map.png"</c> is not.
/// </summary>
public static class PlainFileName
{
    // Names Windows keeps for devices (CON = the console, COM1 = a serial port...).
    private static readonly string[] WindowsDeviceNames =
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Says whether a name is a plain file name with one of the given endings:
    /// not empty, no folder separators, not "." or "..", no characters Windows
    /// forbids in names, an allowed ending, and not a Windows device name.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <param name="endings">The allowed endings, lowercase with their dot, for example ".png".</param>
    /// <returns>True for "map.background.png" with ".png" allowed; false for "../x.png", "C:\x.png", "notes.txt" or "CON.png".</returns>
    public static bool IsPlain(string name, IReadOnlyCollection<string> endings)
    {
        ArgumentNullException.ThrowIfNull(endings);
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

        if (name != Path.GetFileName(name) || !HasEnding(name, endings))
        {
            return false;
        }

        // Windows treats these names as devices, even with an ending
        // ("CON.png") on older versions [established, Microsoft's "Naming
        // Files" page]; refused everywhere so files behave the same on a Mac.
        string baseName = name.Substring(0, name.IndexOf('.')).Trim().ToUpperInvariant();
        return Array.IndexOf(WindowsDeviceNames, baseName) < 0;
    }

    /// <summary>Says whether a name ends with one of the given endings (any letter case).</summary>
    /// <param name="name">A file name.</param>
    /// <param name="endings">The allowed endings, lowercase with their dot.</param>
    /// <returns>True for "map.PNG" with ".png" allowed; false for "notes.txt".</returns>
    public static bool HasEnding(string name, IReadOnlyCollection<string> endings)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(endings);
        string ending = Path.GetExtension(name).ToLowerInvariant();
        foreach (string allowed in endings)
        {
            if (ending == allowed)
            {
                return true;
            }
        }

        return false;
    }
}
