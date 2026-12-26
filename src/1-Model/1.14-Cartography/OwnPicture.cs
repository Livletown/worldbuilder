// OwnPicture.cs
//
// WHAT: the rules of the user's own pictures used as symbols (format 1.32):
// PNG or JPEG files. A symbol only stores the picture's file NAME, such as
// "symbol-3f9a0c1d2e4b.png"; the picture is kept like a portrait
// (CharacterPortrait.cs, 1.9): inside a .worldmap file, or beside a text map.
//
// WHY THE NAME COMES FROM THE CONTENT: the same picture always has the same
// name, and a save never writes one picture over another.

using System;
using System.Security.Cryptography;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Cartography;

/// <summary>The rules of the user's own symbol pictures (see the file header).</summary>
public static class OwnPicture
{
    /// <summary>The kind ID of a symbol that shows the user's own picture.</summary>
    public const string KindId = "picture";

    /// <summary>The largest picture file: 10 MB, as for portraits.</summary>
    public const long MostBytes = 10 * 1024 * 1024;

    private static readonly string[] Endings = { ".png", ".jpg", ".jpeg" };

    /// <summary>Says whether a name can name such a picture: a plain file name (no folder) ending in .png, .jpg or .jpeg.</summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True for "symbol-3f9a0c1d2e4b.png"; false for "../a.png" or "a.gif".</returns>
    public static bool IsFileName(string name)
    {
        return PlainFileName.IsPlain(name, Endings);
    }

    /// <summary>The file name a chosen picture gets. Example: "symbol-3f9a0c1d2e4b.png".</summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot, in any letter case.</param>
    /// <returns>The name: "symbol-", 12 letters of its SHA-256 fingerprint, and the ending in lowercase.</returns>
    /// <exception cref="ArgumentException">When the ending is not .png, .jpg or .jpeg.</exception>
    public static string NameFor(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        string lower = ending.ToLowerInvariant();
        if (Array.IndexOf(Endings, lower) < 0)
        {
            throw new ArgumentException("A symbol must be a .png, .jpg or .jpeg picture.", nameof(ending));
        }

        return "symbol-" + Convert.ToHexString(SHA256.HashData(bytes), 0, 6).ToLowerInvariant() + lower;
    }
}
