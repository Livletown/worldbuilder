// WikiFiles.cs (subset 3.8 Wiki)
//
// WHAT: takes the pages and pictures of the wiki out of the app, where the
// build put them (Worldbuilder.Presentation.csproj, "Assets/Wiki").
//
// WHY ONE PLACE: only this file knows the addresses.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Worldbuilder.Presentation.Wiki;

/// <summary>The wiki's files inside the app (see the file header).</summary>
public static class WikiFiles
{
    private const string Folder = "avares://Worldbuilder.Presentation/Assets/Wiki/";

    /// <summary>Reads every page (about 40 short texts, a few milliseconds).</summary>
    /// <returns>The wiki.</returns>
    public static WikiLibrary ReadAll()
    {
        Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Uri file in AssetLoader.GetAssets(new Uri(Folder), null))
        {
            string address = file.ToString();
            if (address.StartsWith(Folder, StringComparison.Ordinal) && address.EndsWith(".md", StringComparison.Ordinal))
            {
                using StreamReader reader = new StreamReader(AssetLoader.Open(file));
                texts[address.Substring(Folder.Length)] = reader.ReadToEnd();
            }
        }

        return new WikiLibrary(texts);
    }

    /// <summary>Opens a picture. Close it (Dispose) when it is no longer shown.</summary>
    /// <param name="path">Its path inside docs/wiki. Example: "pictures/window.jpg".</param>
    /// <returns>The picture, or null when it is not there.</returns>
    public static Bitmap? OpenPicture(string path)
    {
        Uri address = new Uri(Folder + path);
        if (!AssetLoader.Exists(address))
        {
            return null;
        }

        using Stream stream = AssetLoader.Open(address);
        return new Bitmap(stream);
    }
}
