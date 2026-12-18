// MainWindowBackground.cs (subset 3.3 Interface)
//
// WHAT: the third part of the MainWindow class: the background image to
// trace over ("Choose image..." and "Remove" buttons). Several images,
// one shown at a time, are in MainWindowSeveralImages.cs.
//
// HOW IT IS KEPT: the map editor holds the image's NAME and PLACE
// (MapEditor.Background, saved in the map file); this window holds the
// image file's BYTES (saved beside the map file by the storage set, the project owner's
// choice of 5 December 2026) and the picture made from them for the screen.
// On loading, the image is placed over the part of the map in view,
// keeping its proportions.
//
// UNDO (after 0.18.0, the project owner's request): adding, removing,
// switching and moving images are steps of the map's undo history
// (MapEditorBackground.cs). The editor's steps hold only names and places,
// so this window remembers the bytes of every image it has seen
// ("imageBytes", one entry per image object), and whenever the editor
// says the images changed (OnBackgroundChanged), it shows the picture of
// the image that is now shown. An image the window has never seen can only
// be the shown image moved by the Move image tool: it keeps the bytes of
// the image shown just before.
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
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Background image handling of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The background image file's bytes, kept for saving (null: no image,
    // or its file was not found when the map was opened). Always the bytes
    // of the editor's shown image (OnBackgroundChanged keeps it so).
    private byte[]? backgroundBytes;

    // The bytes of every image seen in this session. The key is the image
    // OBJECT itself (ReferenceEqualityComparer), not its name and place: the
    // same file chosen again from the same view, after it was changed in a
    // drawing program, is a new picture (review finding). Undo puts back
    // the very objects the editor kept, so they are found here. Null: file not found.
    private Dictionary<BackgroundImage, byte[]?> imageBytes = new Dictionary<BackgroundImage, byte[]?>(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Shows an image file as the background to trace over, placed over the part
    /// of the map in view, in place of the image shown before (kept images stay).
    /// It becomes part of the map (saved with it).
    /// </summary>
    /// <param name="fileName">The image file's name, for example "europe.png" (its extension is kept when saving).</param>
    /// <param name="bytes">The image file's content.</param>
    /// <returns>True when shown; false (with a message) when the image cannot be read or placed.</returns>
    public bool SetBackgroundImage(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (InViewMode)
        {
            MessageText.Text = "Image not changed: " + MapEditor.ViewModeRefusal;
            return false;
        }

        MapEditor? editor = session?.Editor;
        (BackgroundImage Image, Bitmap Picture)? placed = editor == null ? null : PlaceNewImage(fileName, bytes);
        if (placed == null)
        {
            return false;
        }

        ShowNewImage(placed.Value.Image, placed.Value.Picture, bytes);
        // SetBackgrounds always records a step, even when the name and place
        // are the same as the image shown (a changed file chosen again).
        editor!.SetBackgrounds(placed.Value.Image, editor.OtherBackgrounds, "Choose image");
        MessageText.Text = "Background image shown. It is saved beside the map file (Ctrl+Z takes it away).";
        return true;
    }

    // Reads a picture and places it over the part of the map in view,
    // keeping its proportions; null (with a message) when it cannot.
    private (BackgroundImage Image, Bitmap Picture)? PlaceNewImage(string fileName, byte[] bytes)
    {
        Bitmap? picture = MakePicture(bytes);
        if (picture == null)
        {
            return null;
        }

        BoundingBox visible = MapArea.Viewport.VisibleMapBox(MapArea.Bounds.Width, MapArea.Bounds.Height);
        double width = visible.MaxX - visible.MinX;
        double height = visible.MaxY - visible.MinY;
        if (!(width > 0) || !(height > 0) || !(picture.Size.Width > 0) || !(picture.Size.Height > 0))
        {
            picture.Dispose();
            MessageText.Text = "The image could not be placed (empty image or map view).";
            return null;
        }

        // Fit inside the visible box, keeping the image's proportions.
        double scale = Math.Min(width / picture.Size.Width, height / picture.Size.Height);
        BoundingBox area = new BoundingBox(visible.MinX, visible.MinY,
            visible.MinX + (picture.Size.Width * scale), visible.MinY + (picture.Size.Height * scale));
        // A name the map file cannot hold (an unusual ending, a device name)
        // is replaced: the picture itself was already read above.
        string safeName = BackgroundImage.IsPlainFileName(fileName) ? fileName : "background.png";
        return (new BackgroundImage(safeName, area), picture);
    }

    // Gets a newly chosen picture ready (the caller then tells the editor,
    // and OnBackgroundChanged puts it on screen). The picture was only
    // needed to know the image's size.
    private void ShowNewImage(BackgroundImage image, Bitmap picture, byte[] bytes)
    {
        imageBytes[image] = bytes;
        picture.Dispose();
        ShowImage(true);  // a newly chosen image is always shown
        if (OpacitySlider.Value > 0.6)
        {
            // Make the map see-through at once, or the image stays hidden.
            OpacitySlider.Value = 0.5;
        }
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

    // The editor's images changed (a new step, undo or redo): shows the
    // picture of the image now shown, and keeps the bytes to save in the
    // editor's order (see "UNDO" in the file header).
    private void OnBackgroundChanged(MapEditor editor)
    {
        BackgroundImage? shown = editor.Background;
        if (shown != null && !imageBytes.ContainsKey(shown))
        {
            imageBytes[shown] = backgroundBytes;  // never seen: the shown image moved
        }

        byte[]? bytes = shown == null ? null : imageBytes[shown];
        bool otherPicture = shown == null || !ReferenceEquals(bytes, backgroundBytes)
            || (bytes != null && MapArea.Painter.BackgroundImage == null);
        backgroundBytes = bytes;
        otherBytes = new List<byte[]?>();
        foreach (BackgroundImage kept in editor.OtherBackgrounds)
        {
            otherBytes.Add(imageBytes.TryGetValue(kept, out byte[]? keptBytes) ? keptBytes : null);
        }

        if (otherPicture)
        {
            ShowPicture(shown, MakePicture(bytes));
        }
        else
        {
            PlacePicture(shown);
        }

        UpdateButtons();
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
        if (MapArea.Painter.BackgroundImageArea != place || MapArea.Painter.BackgroundImageAngle != background.AngleDegrees)
        {
            MapArea.Painter.BackgroundImageArea = place;
            MapArea.Painter.BackgroundImageAngle = background.AngleDegrees;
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
            MapArea.Painter.BackgroundImageAngle = background.AngleDegrees;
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
        (string Name, byte[] Bytes)? picked = await PickImageFileAsync();
        if (picked != null)
        {
            SetBackgroundImage(picked.Value.Name, picked.Value.Bytes);
        }
    }

    private void OnRemoveImageClick(object? sender, RoutedEventArgs e)
    {
        RemoveBackgroundImage();  // MainWindowSeveralImages.cs: the next kept image is shown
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
