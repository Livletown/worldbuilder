// PickedPicture.cs
//
// WHAT: asks the user for a PNG or JPEG picture and reads it: a portrait,
// or a symbol for the Cartography layer.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A picture file the user chose (see the file header).</summary>
/// <param name="Name">Its file name, for example "Arthur.png".</param>
/// <param name="Bytes">Its content.</param>
internal sealed record PickedPicture(string Name, byte[] Bytes)
{
    private static readonly FilePickerFileType PictureType = new FilePickerFileType("Picture (PNG, JPEG)")
    {
        Patterns = new[] { "*.png", "*.jpg", "*.jpeg" },
    };

    /// <summary>Opens the file window.</summary>
    /// <param name="storage">The window's file service.</param>
    /// <param name="title">The file window's title.</param>
    /// <param name="tellProblem">Says why a file could not be read.</param>
    /// <returns>The picture; null when nothing was chosen or the file could not be read.</returns>
    public static async Task<PickedPicture?> AskAsync(IStorageProvider storage, string title, Action<string> tellProblem)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PictureType },
        };
        IReadOnlyList<IStorageFile> picked = await storage.OpenFilePickerAsync(options);
        if (picked.Count == 0)
        {
            return null;
        }

        try
        {
            await using Stream stream = await picked[0].OpenReadAsync();
            using MemoryStream copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            return new PickedPicture(picked[0].Name, copy.ToArray());
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            tellProblem("'" + picked[0].Name + "' could not be opened. " + problem.Message);
            return null;
        }
    }
}
