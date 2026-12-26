// StatesWindowFlags.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the
// selected state's FLAGS (format 1.20, spec 2.6: "a state can have a new
// flag from a date on"):
//   - one line per flag: the picture, "from the start" or "from 1205",
//     "(at the date shown)" for the one in use, and "Remove";
//   - an "Add a flag" row: the start (empty = from the start) and
//     "Choose picture...", which opens a file window for an SVG, PNG or
//     JPEG picture; a flag set at a start that already has one replaces it.
// Each button is one undo step (SetStateFlagCommand, subset 1.5).
//
// WHERE THE PICTURE GOES: the session keeps its bytes (EditingSessionFlags.cs)
// under a name made from its content; the next save writes it as a file
// beside the map file (subset 2.2, PictureFiles.cs). The map itself only
// stores that name.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The flags part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    /// <summary>The height of a flag in the States window's list, in pixels.</summary>
    public const double FlagLineHeight = 36;

    // The file window's choice: SVG, PNG and JPEG pictures (the kinds the spec names).
    private static readonly FilePickerFileType FlagType = new FilePickerFileType("Flag picture (SVG, PNG, JPEG)")
    {
        Patterns = new[] { "*.svg", "*.png", "*.jpg", "*.jpeg" },
    };

    // The flags, and the row to add one.
    private Control MakeFlagsArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(InfoButton.Beside(new TextBlock { Text = "Flags:", FontWeight = FontWeight.SemiBold }, "A flag fills the state's provinces on the map, and is shown in the legend and in the Selection tab."));
        CharacterBook book = session.Editor.Characters;
        List<StateFlag> flags = book.FlagsOf(state.Id);
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        StateFlag? inUse = book.FlagAt(state.Id, at);
        foreach (StateFlag flag in flags)
        {
            area.Children.Add(MakeFlagLine(flag, ReferenceEquals(flag, inUse)));
        }

        if (flags.Count == 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = "No flag yet.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75,
            });
        }

        area.Children.Add(MakeAddFlagRow(state));
        return area;
    }

    // "[picture] from 1205 (at the date shown)  [Remove]".
    private Control MakeFlagLine(StateFlag flag, bool marked)
    {
        DockPanel line = new DockPanel();
        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1), VerticalAlignment = VerticalAlignment.Center };
        remove.Click += (sender, e) => Run(new SetStateFlagCommand(flag.StateId, flag.From, null));
        DockPanel.SetDock(remove, Dock.Right);
        line.Children.Add(remove);

        IImage? picture = session.Flags.Find(flag.FileName);
        Control shown;
        if (picture != null)
        {
            Size size = FlagPictures.SizeAtHeight(picture, FlagLineHeight);
            shown = new Image { Source = picture, Width = size.Width, Height = size.Height };
        }
        else
        {
            // Its file was not found beside the map file when it was opened.
            shown = new TextBlock { Text = "(picture not found: " + flag.FileName + ")", Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center };
        }

        shown.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(shown, Dock.Left);
        line.Children.Add(shown);
        string text = FirstUpper(flag.FromInWords) + (marked ? " (at the date shown)" : "");
        line.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    // [from (empty: start)] [Choose picture...]
    private Control MakeAddFlagRow(PoliticalState state)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        TextBox fromBox = new TextBox { PlaceholderText = "flag from (empty: start)", Width = 150, Margin = new Thickness(0, 0, 6, 4) };
        ToolTip.SetTip(fromBox, "The number from which the flag is used, on the history's scale (1205). Empty: the flag the state has from the start.");
        Button choose = new Button { Content = "Choose picture...", Margin = new Thickness(0, 0, 0, 4) };
        ToolTip.SetTip(choose, "An SVG, PNG or JPEG picture. It is saved as a file beside the map file: send it along when you share the map.");
        choose.Click += async (sender, e) =>
        {
            (string Name, byte[] Bytes)? picked = await PickFlagFileAsync();
            if (picked != null)
            {
                AddFlag(state.Id, fromBox.Text, picked.Value.Name, picked.Value.Bytes);
            }
        };
        row.Children.Add(fromBox);
        row.Children.Add(choose);
        return row;
    }

    /// <summary>
    /// Gives a state a flag from a picture file's bytes (the "Choose
    /// picture..." button, after the file window): checks the start and the
    /// picture, keeps the picture in the session and runs the command.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="fromText">The start as typed ("" or null: from the start).</param>
    /// <param name="pickedName">The chosen file's name (only its ending is used).</param>
    /// <param name="bytes">The chosen file's bytes.</param>
    internal void AddFlag(string stateId, string? fromText, string pickedName, byte[] bytes)
    {
        // The state may be gone (undone in the main window while this window was open).
        if (Current()?.FindState(stateId) == null)
        {
            ShowProblem("This state no longer exists.");
            return;
        }

        double? from = null;
        string trimmed = (fromText ?? "").Trim();
        if (trimmed.Length > 0)
        {
            if (!AttributeColours.TryReadNumber(trimmed, out double number))
            {
                ShowProblem("'" + trimmed + "' is not a number: write for example 1205 or -250, or leave it empty for \"from the start\".");
                return;
            }

            from = number;
        }

        string? fileName = session.ImportFlag(bytes, Path.GetExtension(pickedName));
        if (fileName == null)
        {
            ShowProblem("'" + pickedName + "' could not be read as a flag: choose an SVG, PNG or JPEG picture.");
            return;
        }

        Run(new SetStateFlagCommand(stateId, from, fileName));
    }

    // The file window; null when nothing was chosen.
    private async Task<(string Name, byte[] Bytes)?> PickFlagFileAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Flag picture",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { FlagType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        if (picked.Count == 0)
        {
            return null;
        }

        await using Stream stream = await picked[0].OpenReadAsync();
        using MemoryStream copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        if (copy.Length > StateFlag.MostBytes)
        {
            ShowProblem("'" + picked[0].Name + "' is larger than 10 MB: a flag must be a small picture.");
            return null;
        }

        return (picked[0].Name, copy.ToArray());
    }

    // "from 1205" -> "From 1205".
    private static string FirstUpper(string text)
    {
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
