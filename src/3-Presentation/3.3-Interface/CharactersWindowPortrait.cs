// CharactersWindowPortrait.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// selected character's PORTRAIT (format 1.29, the project owner's request),
// at the top of the details: the picture, "Choose portrait..." (or
// "Change..."), which opens a file window for a PNG or JPEG picture, and
// "Remove". Each button is one undo step (ChangeCharacterCommand).
//
// WHERE THE PICTURE GOES: the session keeps its bytes
// (EditingSessionPictures.cs) under a name made from its content; the next
// save writes it as a file beside the map file (subset 2.2,
// PictureFiles.cs). The character only stores that name.

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The portrait part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    /// <summary>The largest width and height of the portrait in the details, in pixels.</summary>
    public const double PortraitSize = 140;

    // The file window's choice: the kinds of picture the project owner asked for.
    private static readonly FilePickerFileType PortraitType = new FilePickerFileType("Portrait (PNG, JPEG)")
    {
        Patterns = new[] { "*.png", "*.jpg", "*.jpeg" },
    };

    // The picture (when there is one), with its buttons beside it.
    private Control MakePortraitArea(Character person)
    {
        StackPanel area = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        IImage? picture = session.PortraitOf(person.Id);
        if (picture != null)
        {
            // Uniform: the whole picture is shown, whatever its shape; a small one is not enlarged.
            area.Children.Add(new Image
            {
                Source = picture,
                MaxWidth = PortraitSize,
                MaxHeight = PortraitSize,
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
            });
        }

        bool has = person.PortraitFileName != null;
        StackPanel side = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        if (has && picture == null)
        {
            // Its file was not found beside the map file when it was opened.
            side.Children.Add(new TextBlock { Text = "(picture not found: " + person.PortraitFileName + ")", TextWrapping = TextWrapping.Wrap, MaxWidth = 340, Opacity = 0.75 });
        }

        Button choose = new Button { Content = has ? "Change portrait..." : "Choose portrait..." };
        ToolTip.SetTip(choose, "A PNG or JPEG picture. It is saved as a file beside the map file: send it along when you share the map.");
        choose.Click += async (sender, e) =>
        {
            (string Name, byte[] Bytes)? picked = await PickPortraitFileAsync();
            if (picked != null)
            {
                SetPortrait(person.Id, picked.Value.Name, picked.Value.Bytes);
            }
        };
        side.Children.Add(choose);
        if (has)
        {
            Button remove = new Button { Content = "Remove portrait" };
            remove.Click += (sender, e) => RunOnCurrent(person.Id, now => new ChangeCharacterCommand(now with { PortraitFileName = null }, "Remove portrait"));
            side.Children.Add(remove);
        }

        area.Children.Add(side);
        return area;
    }

    /// <summary>
    /// Gives a character a portrait from a picture file's bytes (the "Choose
    /// portrait..." button, after the file window): checks the picture,
    /// keeps it in the session and runs the command.
    /// </summary>
    /// <param name="characterId">The character's ID.</param>
    /// <param name="pickedName">The chosen file's name (only its ending is used).</param>
    /// <param name="bytes">The chosen file's bytes.</param>
    internal void SetPortrait(string characterId, string pickedName, byte[] bytes)
    {
        // The person may be gone (undone in the main window while the file window was open).
        if (session.Editor.Characters.Find(characterId) == null)
        {
            problemText.Text = "This character no longer exists.";
            return;
        }

        if (bytes.Length > CharacterPortrait.MostBytes)
        {
            problemText.Text = "'" + pickedName + "' is larger than 10 MB: choose a smaller picture.";
            return;
        }

        string? fileName = session.ImportPortrait(bytes, Path.GetExtension(pickedName));
        if (fileName == null)
        {
            problemText.Text = "'" + pickedName + "' could not be read as a portrait: choose a PNG or JPEG picture.";
            return;
        }

        RunOnCurrent(characterId, now => new ChangeCharacterCommand(now with { PortraitFileName = fileName }, "Set portrait"));
    }

    // The file window; null when nothing was chosen or the file could not be read.
    private async Task<(string Name, byte[] Bytes)?> PickPortraitFileAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Portrait",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PortraitType },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        if (picked.Count == 0)
        {
            return null;
        }

        try
        {
            await using Stream stream = await picked[0].OpenReadAsync();
            using MemoryStream copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            return (picked[0].Name, copy.ToArray());
        }
        catch (IOException problem)
        {
            problemText.Text = "'" + picked[0].Name + "' could not be opened. " + problem.Message;
            return null;
        }
        catch (System.UnauthorizedAccessException problem)
        {
            problemText.Text = "'" + picked[0].Name + "' could not be opened. " + problem.Message;
            return null;
        }
    }
}
