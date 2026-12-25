// CharacterPortrait.cs
//
// WHAT: the rules of a character's PORTRAIT (format 1.29, the project
// owner's request): a PNG or JPEG picture. A character only stores the
// picture's file NAME (Character.PortraitFileName), a plain name in the map
// file's own folder, such as "portrait-3f9a0c1d2e4b.png". This file says
// which names are allowed and how a chosen picture gets its name.
//
// WHY ONLY A FILE NAME: as for the flags of states (StateFlag.cs), pictures
// stay BESIDE the map file, so the map file stays small plain text and each
// portrait stays an ordinary picture anyone can open. The storage set (2.2,
// PictureFiles.cs) writes and reads the files; the model never looks inside
// a picture.
//
// WHY THE NAME COMES FROM THE PICTURE'S CONTENT (NameFor): for the reasons
// given in StateFlag.cs: the same picture always has the same name, and a
// save never writes one picture over another.
//
// WHY PNG AND JPEG ONLY: the project owner asked for these two. SVG is for
// drawings such as flags.

using System;
using System.Security.Cryptography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of characters' portraits (see the file header).</summary>
public static class CharacterPortrait
{
    /// <summary>The largest portrait file the app reads: 10 MB, the same as a flag.</summary>
    public const long MostBytes = StateFlag.MostBytes;

    // The endings a portrait may have.
    private static readonly string[] Endings = { ".png", ".jpg", ".jpeg" };

    /// <summary>
    /// Says whether a name can name a portrait: a plain file name
    /// (PlainFileName, subset 1.1: no folders, no device name) ending in
    /// .png, .jpg or .jpeg.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True for "portrait-3f9a0c1d2e4b.png"; false for "../face.png" or "face.gif".</returns>
    public static bool IsPortraitFileName(string name)
    {
        return PlainFileName.IsPlain(name, Endings);
    }

    /// <summary>
    /// The file name a picture gets when it is chosen as a portrait:
    /// "portrait-", 12 letters of its SHA-256 fingerprint, and its ending in
    /// lowercase (see the file header).
    /// Example: <c>NameFor(bytes, ".PNG")</c> gives "portrait-3f9a0c1d2e4b.png".
    /// </summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot (.png, .jpg or .jpeg, any letter case).</param>
    /// <returns>The name.</returns>
    /// <exception cref="ArgumentException">When the ending is not one of the three.</exception>
    public static string NameFor(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        string lower = ending.ToLowerInvariant();
        if (Array.IndexOf(Endings, lower) < 0)
        {
            throw new ArgumentException("A portrait must be a .png, .jpg or .jpeg picture.", nameof(ending));
        }

        byte[] hash = SHA256.HashData(bytes);
        return "portrait-" + Convert.ToHexString(hash, 0, 6).ToLowerInvariant() + lower;
    }
}
