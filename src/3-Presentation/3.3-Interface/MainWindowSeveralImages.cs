// MainWindowSeveralImages.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class: SEVERAL background images
// (format 1.8, the project owner's choice of 5 December 2026: "several
// saved, one shown"). The map keeps a list of images; one is shown at a
// time. In the bar of the Background image tool:
//   - "Add another..." adds a picture and shows it; the one shown before is
//     kept, first in the list of the others;
//   - "Show next" shows the next kept image (the shown one goes to the
//     end of the list, so pressing it again and again goes round them all);
//   - "Remove" removes the shown image and shows the next kept one.
//
// HOW IT IS KEPT: as for one image (MainWindowBackground.cs): the editor
// holds the names and places (MapEditor.Background and OtherBackgrounds),
// this window holds the files' bytes: backgroundBytes for the shown image,
// otherBytes for the others, in the same order as the editor's list (an
// entry is null when that file was not found beside the map file). Both
// are worked out again by OnBackgroundChanged after every change, undo
// and redo included: each button below only tells the editor the new list,
// as one undo step.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Several background images, one shown at a time (see the file header).</summary>
public sealed partial class MainWindow
{
    // The other images' bytes, one entry per MapEditor.OtherBackgrounds.
    private List<byte[]?> otherBytes = new List<byte[]?>();

    /// <summary>How many background images the map has (the shown one and the kept ones).</summary>
    public int BackgroundImageCount
    {
        get
        {
            MapEditor? editor = session?.Editor;
            return editor?.Background == null ? 0 : 1 + editor.OtherBackgrounds.Count;
        }
    }

    /// <summary>
    /// Adds an image file and shows it, keeping the image shown before (format 1.8).
    /// With no image yet, it is the same as <see cref="SetBackgroundImage"/>.
    /// </summary>
    /// <param name="fileName">The image file's name, for example "relief.png".</param>
    /// <param name="bytes">The image file's content.</param>
    /// <returns>True when shown; false (with a message) when the image cannot be read or placed.</returns>
    public bool AddBackgroundImage(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (InViewMode)
        {
            MessageText.Text = "Image not added: " + MapEditor.ViewModeRefusal;
            return false;
        }

        MapEditor? editor = session?.Editor;
        if (editor?.Background == null)
        {
            return SetBackgroundImage(fileName, bytes);
        }

        (BackgroundImage Image, Bitmap Picture)? placed = PlaceNewImage(fileName, bytes);
        if (placed == null)
        {
            return false;
        }

        // The image shown until now goes first in the list of kept images;
        // the editor is told once, with the whole new list.
        List<BackgroundImage> others = new List<BackgroundImage>(editor.OtherBackgrounds);
        others.Insert(0, editor.Background);
        ShowNewImage(placed.Value.Image, placed.Value.Picture, bytes);
        editor.SetBackgrounds(placed.Value.Image, others, "Add image");
        MessageText.Text = "Image added and shown; the map now has " + CountWords.Of(BackgroundImageCount, "image") + " (Show next switches).";
        return true;
    }

    /// <summary>Shows the next kept background image; the shown one goes to the end of the list.</summary>
    /// <returns>False when there is no other image.</returns>
    public bool ShowNextBackgroundImage()
    {
        MapEditor? editor = session?.Editor;
        if (editor?.Background == null || editor.OtherBackgrounds.Count == 0)
        {
            return false;
        }

        List<BackgroundImage> others = new List<BackgroundImage>(editor.OtherBackgrounds);
        BackgroundImage next = others[0];
        others.RemoveAt(0);
        others.Add(editor.Background);
        editor.SetBackgrounds(next, others, "Next image");
        MessageText.Text = "Showing " + next.FileName + " (" + CountWords.Of(BackgroundImageCount, "image") + ").";
        return true;
    }

    /// <summary>Removes the shown image, as one undo step; the first kept one (if any) is shown instead.</summary>
    public void RemoveBackgroundImage()
    {
        MapEditor? editor = session?.Editor;
        if (editor == null)
        {
            return;
        }

        if (editor.OtherBackgrounds.Count == 0)
        {
            editor.SetBackground(null, "Remove image");
            MessageText.Text = "Background image removed (Ctrl+Z brings it back).";
            return;
        }

        List<BackgroundImage> others = new List<BackgroundImage>(editor.OtherBackgrounds);
        BackgroundImage next = others[0];
        others.RemoveAt(0);
        editor.SetBackgrounds(next, others, "Remove image");
        MessageText.Text = "Image removed; showing " + next.FileName + " (Ctrl+Z brings it back).";
    }

    // Keeps the bytes of the images of a map just opened, one per image
    // (the shown one's bytes are already in backgroundBytes). As for the
    // shown image, bytes that are not a picture are not kept
    // (MainWindowToolbar.StartSession says why).
    private void KeepOtherImages(MapEditor editor, IReadOnlyList<byte[]?>? bytes)
    {
        imageBytes = new Dictionary<BackgroundImage, byte[]?>(ReferenceEqualityComparer.Instance);
        if (editor.Background != null)
        {
            imageBytes[editor.Background] = backgroundBytes;
        }

        otherBytes = new List<byte[]?>();
        for (int i = 0; i < editor.OtherBackgrounds.Count; i++)
        {
            byte[]? one = bytes != null && i < bytes.Count ? bytes[i] : null;
            using (Bitmap? check = MakePicture(one))
            {
                otherBytes.Add(check == null ? null : one);
                imageBytes[editor.OtherBackgrounds[i]] = check == null ? null : one;
            }
        }
    }

    // The bar's line about the images, and its Next button.
    private void UpdateImageList()
    {
        int count = BackgroundImageCount;
        NextImageButton.IsEnabled = count > 1;
        ImagesText.Text = count <= 1 ? "" : CountWords.Of(count, "image") + ", now " + session!.Editor.Background!.FileName;
    }

    private void OnNextImageClick(object? sender, RoutedEventArgs e)
    {
        ShowNextBackgroundImage();
    }

    private async void OnAddImageClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            (string Name, byte[] Bytes)? picked = await PickImageFileAsync();
            if (picked != null && !AddBackgroundImage(picked.Value.Name, picked.Value.Bytes))
            {
                MessageText.Text = "The image was not added. " + MessageText.Text;
            }
        }
        catch (Exception problem)
        {
            // A file that cannot be read must not close the app.
            MessageText.Text = "The image could not be opened: " + problem.Message;
        }
    }

    // Asks for an image file; null when the user cancels.
    private async Task<(string Name, byte[] Bytes)?> PickImageFileAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Background image to trace over",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { FilePickerFileTypes.ImageAll },
        };
        IReadOnlyList<IStorageFile> picked = await WhileFileWindowAsync(StorageProvider.OpenFilePickerAsync(options));
        if (picked.Count == 0)
        {
            return null;
        }

        await using Stream stream = await picked[0].OpenReadAsync();
        using MemoryStream copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return (picked[0].Name, copy.ToArray());
    }
}
