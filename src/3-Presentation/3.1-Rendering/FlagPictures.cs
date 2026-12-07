// FlagPictures.cs
//
// WHAT: the flag pictures of the open map (format 1.20, spec 2.6), kept for
// the whole editing session: for each flag file name ("flag-3f9a0c1d2e4b.svg"),
// the file's bytes (to save them beside the map) and the picture made from
// them (to draw it on the map, in the legend and in the windows).
//
// WHY THE BYTES ARE KEPT EVEN WHEN NO FLAG USES THEM ANY MORE: the map only
// stores the file NAME of each flag (StateFlag.cs, subset 1.9). Undo can
// bring back a removed flag, and then its picture must still be known. So
// pictures are only ever added during a session; saving writes only those
// the map still names (MapWithImage keeps only those).
//
// WHY A PICTURE IS CHECKED BEFORE IT IS KEPT: a map file can come from a
// friend and name any file in its folder; keeping bytes that are not a
// picture would copy that file beside the map at the next save (the same
// rule as for background images). Only bytes that really read as an SVG
// (SvgFlagReader.cs), a PNG or a JPEG are kept. One exception: bytes the app
// itself named (their name is the one their content gives, StateFlag.NameFor)
// are kept to be saved even when they cannot be drawn, so no picture is lost.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>The flag pictures of a session, by file name (see the file header).</summary>
public sealed class FlagPictures
{
    private readonly Dictionary<string, byte[]> bytesByName = new Dictionary<string, byte[]>(StringComparer.Ordinal);
    private readonly Dictionary<string, IImage> picturesByName = new Dictionary<string, IImage>(StringComparer.Ordinal);

    /// <summary>Every kept picture's bytes, by flag file name.</summary>
    public IReadOnlyDictionary<string, byte[]> Bytes
    {
        get { return bytesByName; }
    }

    /// <summary>
    /// Keeps a picture under a flag file name, when its bytes really are a
    /// picture of the kind its name says (.svg: an SVG; .png, .jpg, .jpeg: a
    /// picture Avalonia reads).
    /// </summary>
    /// <param name="fileName">The flag file name, for example "flag-3f9a0c1d2e4b.svg".</param>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>True when kept (or already kept); false when the bytes are not such a picture.</returns>
    public bool TryAdd(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (picturesByName.ContainsKey(fileName))
        {
            return true;
        }

        IImage? picture = bytes.Length > StateFlag.MostBytes ? null : Decode(fileName, bytes);
        if (picture == null)
        {
            return false;
        }

        bytesByName[fileName] = bytes;
        picturesByName[fileName] = picture;
        return true;
    }

    /// <summary>Keeps every picture of a list (those that are not pictures are left out).</summary>
    /// <param name="pictures">Flag file name to bytes, for example from an opened map.</param>
    /// <returns>The names that cannot be shown (not pictures, or pictures this app cannot draw), sorted.</returns>
    public List<string> AddAll(IReadOnlyDictionary<string, byte[]> pictures)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        List<string> refused = new List<string>();
        foreach (KeyValuePair<string, byte[]> picture in pictures)
        {
            if (TryAdd(picture.Key, picture.Value))
            {
                continue;
            }

            refused.Add(picture.Key);

            // A picture this app cannot draw (an SVG using features the small
            // reader lacks) but that the app itself named, from these very
            // bytes, is still kept to be saved, so "Save as" elsewhere does
            // not lose it; it is simply not shown.
            if (NamedAfterContent(picture.Key, picture.Value))
            {
                bytesByName[picture.Key] = picture.Value;
            }
        }

        refused.Sort(StringComparer.Ordinal);
        return refused;
    }

    /// <summary>The picture kept under a flag file name.</summary>
    /// <param name="fileName">The flag file name, or null.</param>
    /// <returns>The picture, or null when none is known (its file was not found, or null was given).</returns>
    public IImage? Find(string? fileName)
    {
        if (fileName == null)
        {
            return null;
        }

        return picturesByName.TryGetValue(fileName, out IImage? picture) ? picture : null;
    }

    /// <summary>
    /// The size a picture gets when drawn at a height, keeping its shape
    /// (width / height). Example: a 3:2 flag at height 20 is 30 wide.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <param name="height">The height wanted.</param>
    /// <returns>The size; a picture with no size counts as 3:2.</returns>
    public static Size SizeAtHeight(IImage picture, double height)
    {
        ArgumentNullException.ThrowIfNull(picture);
        Size own = picture.Size;
        double ratio = own.Width > 0 && own.Height > 0 ? own.Width / own.Height : 1.5;

        // A strange file (a 1-pixel-high strip) must not draw a flag across the whole map.
        ratio = Math.Clamp(ratio, 0.25, 4);
        return new Size(height * ratio, height);
    }

    // True when the name is the one StateFlag.NameFor gives these bytes.
    private static bool NamedAfterContent(string fileName, byte[] bytes)
    {
        string ending = Path.GetExtension(fileName);
        return StateFlag.IsFlagFileName(fileName) && StateFlag.NameFor(bytes, ending) == fileName;
    }

    // The picture made from the bytes, or null when they are not one.
    private static IImage? Decode(string fileName, byte[] bytes)
    {
        string ending = Path.GetExtension(fileName).ToLowerInvariant();
        if (ending == ".svg")
        {
            return SvgFlagReader.Read(bytes);
        }

        if (ending != ".png" && ending != ".jpg" && ending != ".jpeg")
        {
            return null;
        }

        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }
        catch (Exception)
        {
            // Every kind of error means "not a picture": the picture reader
            // (Skia, inside Avalonia) does not say which errors it may give.
            return null;
        }
    }
}
