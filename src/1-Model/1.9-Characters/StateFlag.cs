// StateFlag.cs
//
// WHAT: one dated flag of a STATE (format 1.20, the project owner's
// characters-and-states spec 2.6): "from 1205 on, Runios flies this flag".
// The book keeps a list of them (CharacterBook.Flags):
//   - StateId: the state (a PoliticalState of a States attribute, subset
//     1.3), named by its ID only, like a state value names its state;
//   - From: the number from which the flag is used (on the same scale as
//     births and the history dates' order numbers), or null for "from the
//     start" (the flag the state has before any dated change);
//   - FileName: the picture's file name, a plain name inside the .worldmap
//     file, or in the folder of a text map, such as "flag-3f9a0c1d2e4b.svg".
// A flag holds until the next flag of the same state takes over.
//
// WHY ONLY A FILE NAME: the spec (decision 8c) keeps pictures apart from the
// map's text, like background images, so the text stays small and each flag
// stays an ordinary picture anyone can open. The storage set (2.2) writes
// and reads them, in the same file (MapPackage.cs) or beside a text map
// (PictureFiles.cs); the model never looks
// inside a picture.
//
// WHY THE NAME COMES FROM THE PICTURE'S CONTENT (NameFor): the same picture
// always gets the same name ("flag-" and 12 letters of its SHA-256
// fingerprint), so a flag can be named the moment it is imported, before
// the map has a file, and two maps in one folder can never write different
// pictures under one name. Two different pictures practically never share
// a fingerprint (SHA-256 is a standard fingerprint; 12 letters still give
// 281 million million possible names).
//
// WHY ONLY SVG, PNG AND JPEG: the spec names these three kinds.
//
// It is a "record": two entries with the same content count as equal.

using System;
using System.Security.Cryptography;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One dated flag of a state (see the file header).
/// Example: <c>new StateFlag("st-runios", 1205, "flag-3f9a0c1d2e4b.svg")</c>.
/// </summary>
public sealed record StateFlag
{
    /// <summary>The endings a flag picture may have: ".svg", ".png", ".jpg" and ".jpeg".</summary>
    public static readonly string[] Endings = { ".svg", ".png", ".jpg", ".jpeg" };

    /// <summary>The largest flag picture file the app reads: 10 MB (a flag is a small picture; a larger file is refused).</summary>
    public const long MostBytes = 10L * 1024 * 1024;

    /// <summary>Creates a flag entry.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="from">The number from which the flag is used, or null for "from the start".</param>
    /// <param name="fileName">The picture's plain file name (see IsFlagFileName).</param>
    /// <exception cref="ArgumentException">When the ID is empty, the number is not finite, or the name is not a plain flag file name.</exception>
    public StateFlag(string stateId, double? from, string fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        ArgumentNullException.ThrowIfNull(fileName);
        if (from != null && !double.IsFinite(from.Value))
        {
            throw new ArgumentException("A flag's number must be a finite number.", nameof(from));
        }

        if (!IsFlagFileName(fileName))
        {
            throw new ArgumentException("A flag must be a plain .svg, .png or .jpg file name: '" + fileName + "'.", nameof(fileName));
        }

        StateId = stateId;

        // -0 and 0 are the same start (adding 0.0 turns -0 into 0), so the
        // rule "one flag per start" (StateFlagRules) sees them as one.
        From = from == null ? null : from.Value + 0.0;
        FileName = fileName;
    }

    /// <summary>The state's ID.</summary>
    public string StateId { get; }

    /// <summary>The number from which the flag is used, or null for "from the start".</summary>
    public double? From { get; }

    /// <summary>The picture's file name, in the map file's own folder.</summary>
    public string FileName { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The start in words. Example: "from the start", "from 1205".</summary>
    public string FromInWords
    {
        get { return From == null ? "from the start" : "from " + AttributeColours.FormatNumber(From.Value); }
    }

    /// <summary>True when this entry is about this state and starts at this point (both null counts as the same).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="from">The start, or null.</param>
    /// <returns>True when both match.</returns>
    public bool Matches(string stateId, double? from)
    {
        bool sameStart = From == null ? from == null : from != null && From.Value.Equals(from.Value);
        return StateId == stateId && sameStart;
    }

    /// <summary>True when the flag is in use at a number: always for "from the start", else when its number is at or before it.</summary>
    /// <param name="at">The number looked at.</param>
    /// <returns>True when it has begun.</returns>
    public bool HasBegunAt(double at)
    {
        return From == null || From.Value <= at;
    }

    /// <summary>
    /// Says whether a name can name a flag picture: a plain file name
    /// (PlainFileName, subset 1.1: no folders, no device name) ending in
    /// .svg, .png, .jpg or .jpeg.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True for "flag-3f9a0c1d2e4b.svg"; false for "../flag.png" or "flag.gif".</returns>
    public static bool IsFlagFileName(string name)
    {
        return PlainFileName.IsPlain(name, Endings);
    }

    /// <summary>
    /// The file name a picture gets when it is imported as a flag: "flag-",
    /// 12 letters of its SHA-256 fingerprint, and its ending in lowercase
    /// (see the file header).
    /// Example: <c>NameFor(bytes, ".SVG")</c> gives "flag-3f9a0c1d2e4b.svg".
    /// </summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot (.svg, .png, .jpg or .jpeg, any letter case).</param>
    /// <returns>The name.</returns>
    /// <exception cref="ArgumentException">When the ending is not one of the four.</exception>
    public static string NameFor(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        string lower = ending.ToLowerInvariant();
        if (Array.IndexOf(Endings, lower) < 0)
        {
            throw new ArgumentException("A flag must be an .svg, .png, .jpg or .jpeg picture.", nameof(ending));
        }

        byte[] hash = SHA256.HashData(bytes);
        return "flag-" + Convert.ToHexString(hash, 0, 6).ToLowerInvariant() + lower;
    }
}
