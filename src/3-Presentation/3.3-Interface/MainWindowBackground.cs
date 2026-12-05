// MainWindowBackground.cs (subset 3.3 Interface)
//
// WHAT: the third part of the MainWindow class: the background image to
// trace over ("Background image..." and "Remove image" buttons).
//
// HOW IT IS KEPT: the map editor holds the image's NAME and PLACE
// (MapEditor.Background, saved in the map file); this window holds the
// image file's BYTES (saved beside the map file by the storage set, the project owner's
// choice of 5 December 2026) and the picture made from them for the screen.
// On loading, the image is placed over the part of the map in view,
// keeping its proportions.
//
// SHOW OR HIDE (after 0.15.0, the project owner's request): the "Show the
// image" box (and View > Show the background image) hides the image for
// now without removing it. Whether it is hidden is not saved in the map
// file (that would change the file format): a map always opens with its
// image shown.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Background image handling of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The background image file's bytes, kept for saving (null: no image,
    // or its file was not found when the map was opened).
    private byte[]? backgroundBytes;

    /// <summary>
    /// Shows an image file as the background to trace over, placed over the part
    /// of the map in view. It becomes part of the map (saved with it).
    /// </summary>
    /// <param name="fileName">The image file's name, for example "europe.png" (its extension is kept when saving).</param>
    /// <param name="bytes">The image file's content.</param>
    /// <returns>True when shown; false (with a message) when the image cannot be read or placed.</returns>
    public bool SetBackgroundImage(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (session == null)
        {
            return false;
        }

        Bitmap? picture = MakePicture(bytes);
        if (picture == null)
        {
            return false;
        }

        BoundingBox visible = MapArea.Viewport.VisibleMapBox(MapArea.Bounds.Width, MapArea.Bounds.Height);
        double width = visible.MaxX - visible.MinX;
        double height = visible.MaxY - visible.MinY;
        if (!(width > 0) || !(height > 0) || !(picture.Size.Width > 0) || !(picture.Size.Height > 0))
        {
            picture.Dispose();
            MessageText.Text = "The image could not be placed (empty image or map view).";
            return false;
        }

        // Fit inside the visible box, keeping the image's proportions.
        double scale = Math.Min(width / picture.Size.Width, height / picture.Size.Height);
        BoundingBox area = new BoundingBox(visible.MinX, visible.MinY,
            visible.MinX + (picture.Size.Width * scale), visible.MinY + (picture.Size.Height * scale));
        // A name the map file cannot hold (an unusual ending, a device name)
        // is replaced: the picture itself was already read above.
        string safeName = BackgroundImage.IsPlainFileName(fileName) ? fileName : "background.png";
        BackgroundImage background = new BackgroundImage(safeName, area);

        backgroundBytes = bytes;
        ShowImage(true);  // a newly chosen image is always shown
        session.BackgroundMover.ForgetMoves();  // the old image's moves mean nothing for the new one
        ShowPicture(background, picture);
        session.Editor.SetBackground(background);
        if (OpacitySlider.Value > 0.6)
        {
            // Make the map see-through at once, or the image stays hidden.
            OpacitySlider.Value = 0.5;
        }

        MessageText.Text = "Background image shown. It is saved beside the map file.";
        return true;
    }

    // Turns an image file's bytes into a picture for the screen, or says why
    // it cannot (a damaged or unsupported image must not close the app).
    private Bitmap? MakePicture(byte[]? bytes)
    {
        if (bytes == null)
        {
            return null;
        }

        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }
        catch (Exception problem)
        {
            MessageText.Text = "The image could not be opened: " + problem.Message;
            return null;
        }
    }

    // Moves the picture on screen to the background's place (after the
    // Move image tool changed it). Nothing to do without a picture.
    private void PlacePicture(BackgroundImage? background)
    {
        if (background == null || MapArea.Painter.BackgroundImage == null)
        {
            return;
        }

        BoundingBox area = background.Area;
        Rect place = new Rect(area.MinX, area.MinY, area.MaxX - area.MinX, area.MaxY - area.MinY);
        if (MapArea.Painter.BackgroundImageArea != place)
        {
            MapArea.Painter.BackgroundImageArea = place;
            MapArea.RedrawMap();
        }
    }

    private void OnMoveImageClick(object? sender, RoutedEventArgs e)
    {
        PickTool(ToolChoice.Background);
    }

    // Puts a picture on screen at the background's place (or removes it).
    // The old picture's memory is freed (a bitmap holds memory outside
    // .NET's automatic clean-up until it is disposed).
    private void ShowPicture(BackgroundImage? background, Bitmap? picture)
    {
        IImage? old = MapArea.Painter.BackgroundImage;
        if (background != null && picture != null)
        {
            BoundingBox area = background.Area;
            MapArea.Painter.BackgroundImage = picture;
            MapArea.Painter.BackgroundImageArea = new Rect(area.MinX, area.MinY, area.MaxX - area.MinX, area.MaxY - area.MinY);
        }
        else
        {
            MapArea.Painter.BackgroundImage = null;
        }

        if (old is IDisposable disposable && !ReferenceEquals(old, picture))
        {
            disposable.Dispose();
        }

        MapArea.RedrawMap();
        UpdateButtons();
    }

    private async void OnImageClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await PickBackgroundImageAsync();
        }
        catch (Exception problem)
        {
            // A file that cannot be read must not close the app.
            MessageText.Text = "The image could not be opened: " + problem.Message;
        }
    }

    private async Task PickBackgroundImageAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Background image to trace over",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { FilePickerFileTypes.ImageAll },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        if (picked.Count == 0)
        {
            return;  // the user cancelled
        }

        byte[] bytes;
        await using (Stream stream = await picked[0].OpenReadAsync())
        {
            using MemoryStream copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            bytes = copy.ToArray();
        }

        SetBackgroundImage(picked[0].Name, bytes);
    }

    private void OnRemoveImageClick(object? sender, RoutedEventArgs e)
    {
        backgroundBytes = null;
        ShowPicture(null, null);
        session?.BackgroundMover.ForgetMoves();
        session?.Editor.SetBackground(null);
        MessageText.Text = "Background image removed.";
    }

    /// <summary>True when the background image is shown (it may also be hidden for now: View menu, Background tab).</summary>
    public bool BackgroundImageShown
    {
        get { return MapArea.Painter.ShowBackgroundImage; }
    }

    // Shows or hides the background image, keeping the box and the menu tick the same.
    private void ShowImage(bool shown)
    {
        ShowImageCheck.IsChecked = shown;
        ShowImageMenuCheck.IsChecked = shown;
        if (MapArea.Painter.ShowBackgroundImage != shown)
        {
            MapArea.Painter.ShowBackgroundImage = shown;
            MapArea.RedrawMap();
        }
    }

    private void OnShowImageMenuClick(object? sender, RoutedEventArgs e)
    {
        ShowImage(!MapArea.Painter.ShowBackgroundImage);
    }

    // Listens to the "Show the image" box (once, when the window opens).
    private void ListenToShowImageBox()
    {
        ShowImageCheck.IsCheckedChanged += (sender, e) => ShowImage(ShowImageCheck.IsChecked == true);
    }
}
