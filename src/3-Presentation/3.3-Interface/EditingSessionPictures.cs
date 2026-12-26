// EditingSessionPictures.cs (subset 3.3 Interface)
//
// WHAT: another part of the EditingSession class ("partial class"): the
// characters' portraits (format 1.29), and all the pictures of the open map
// together (flags, portraits, own symbols), as the files need them:
//   - PortraitOf: the portrait of a character, for the Characters window,
//     the family tree and the state panel;
//   - ImportPortrait, ImportOwnPicture: keep a picture the user chose;
//   - PictureBytes and KeepPictures: every picture's bytes, to save a map
//     and after opening one.
//
// WHY HERE: like the flags (EditingSessionFlags.cs), the pictures belong to
// one open map; a new map gets a new session and so no pictures.

using System;
using System.Collections.Generic;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The portraits and files part of the session (see the file header).</summary>
public sealed partial class EditingSession
{
    /// <summary>The portraits known in this session, by file name.</summary>
    public PortraitPictures Portraits { get; } = new PortraitPictures();

    /// <summary>The user's own pictures for the Cartography layer known in this session, by file name (format 1.32).</summary>
    public PortraitPictures OwnPictures { get; } = new PortraitPictures(CartographyPainter.LargestOwnPicture);

    /// <summary>The portrait of a character.</summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>The picture, or null when they have none, or its file was not found.</returns>
    public Bitmap? PortraitOf(string characterId)
    {
        ArgumentNullException.ThrowIfNull(characterId);
        return Portraits.Find(Editor.Characters.Find(characterId)?.PortraitFileName);
    }

    /// <summary>
    /// Keeps a picture chosen by the user as a portrait, under the name made
    /// from its content (CharacterPortrait.NameFor).
    /// </summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot, such as ".png" (any letter case).</param>
    /// <returns>The portrait's file name, or null when it is not a PNG or JPEG picture this app can show.</returns>
    public string? ImportPortrait(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        if (!CharacterPortrait.IsPortraitFileName("portrait" + ending))
        {
            return null;
        }

        string name = CharacterPortrait.NameFor(bytes, ending);

        // Find really reads the picture, so a damaged file is refused now, not after the map was saved.
        return Portraits.TryAdd(name, bytes) && Portraits.Find(name) != null ? name : null;
    }

    /// <summary>Keeps a picture chosen by the user as a symbol, under the name made from its content (OwnPicture.NameFor).</summary>
    /// <param name="bytes">The picture file's bytes.</param>
    /// <param name="ending">Its ending with the dot, such as ".png" (any letter case).</param>
    /// <returns>The picture's file name, or null when it is not a PNG or JPEG picture this app can show.</returns>
    public string? ImportOwnPicture(byte[] bytes, string ending)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(ending);
        if (!OwnPicture.IsFileName("symbol" + ending))
        {
            return null;
        }

        string name = OwnPicture.NameFor(bytes, ending);
        return OwnPictures.TryAdd(name, bytes) && OwnPictures.Find(name) != null ? name : null;
    }

    /// <summary>The bytes of every picture known in this session (flags, portraits, own symbols), by file name, for a save.</summary>
    /// <returns>A new dictionary.</returns>
    public Dictionary<string, byte[]> PictureBytes()
    {
        Dictionary<string, byte[]> all = new Dictionary<string, byte[]>(Flags.Bytes, StringComparer.Ordinal);
        foreach (KeyValuePair<string, byte[]> portrait in Portraits.Bytes)
        {
            all[portrait.Key] = portrait.Value;
        }

        foreach (KeyValuePair<string, byte[]> own in OwnPictures.Bytes)
        {
            all[own.Key] = own.Value;
        }

        return all;
    }

    /// <summary>Keeps the pictures read from a file, each as what the file uses it for (a flag, a portrait, a symbol).</summary>
    /// <param name="map">The map read with the pictures.</param>
    /// <param name="pictures">File name to bytes.</param>
    public void KeepPictures(MapDocument map, IReadOnlyDictionary<string, byte[]> pictures)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(pictures);
        CharacterBook book = map.Characters;
        Dictionary<string, byte[]> flagPictures = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (string name in book.FlagFileNames())
        {
            if (pictures.TryGetValue(name, out byte[]? bytes))
            {
                flagPictures[name] = bytes;
            }
        }

        Flags.AddAll(flagPictures);
        foreach (string name in book.PortraitFileNames())
        {
            if (pictures.TryGetValue(name, out byte[]? bytes))
            {
                Portraits.TryAdd(name, bytes);
            }
        }

        foreach (string name in map.Cartography.PictureFileNames())
        {
            if (pictures.TryGetValue(name, out byte[]? bytes))
            {
                OwnPictures.TryAdd(name, bytes);
            }
        }

        // The layer and its panel were shown before the pictures were known.
        if (OwnPictures.Bytes.Count > 0)
        {
            RefreshCartography();
        }
    }

    /// <summary>How many different pictures the map names that this session does not know (file missing, or not a picture). A portrait damaged further on is not counted: that shows only when it is drawn.</summary>
    /// <returns>The count.</returns>
    public int CountMissingPictures()
    {
        CharacterBook book = Editor.Characters;
        return book.FlagFileNames().FindAll(name => Flags.Find(name) == null).Count
            + book.PortraitFileNames().FindAll(name => !Portraits.Bytes.ContainsKey(name)).Count
            + Editor.Cartography.PictureFileNames().FindAll(name => !OwnPictures.Bytes.ContainsKey(name)).Count;
    }
}
