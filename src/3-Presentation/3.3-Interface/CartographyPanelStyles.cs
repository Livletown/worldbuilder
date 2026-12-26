// CartographyPanelStyles.cs
//
// WHAT: the symbols of the Cartography panel: a choice of style (medieval maps,
// printed maps of the 1600s, the user's own pictures) and the symbols of
// that style.
//
// WHICH OWN PICTURES ARE LISTED: those the map already uses, and those added
// since the map was opened. A picture that was added but never drawn is not
// saved: nobody would know why the file is large.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Cartography;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The styles of symbols, and the user's own pictures.</summary>
public sealed partial class CartographyPanel
{
    private readonly Dictionary<SymbolStyle, RadioButton> styleButtons = new Dictionary<SymbolStyle, RadioButton>();
    private readonly List<SymbolKind> ownKinds = new List<SymbolKind>();
    private readonly StackPanel tileHost = new StackPanel { Spacing = 4 };
    private readonly StackPanel ownPart = new StackPanel { Spacing = 4, IsVisible = false };
    private readonly TextBlock ownProblem = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private SymbolStyle shownStyle = SymbolStyle.Medieval;

    /// <summary>Chooses a style of symbols (also used by tests).</summary>
    /// <param name="style">The style.</param>
    internal void PickStyle(SymbolStyle style)
    {
        styleButtons[style].IsChecked = true;
    }

    /// <summary>Adds the user's own picture to the symbols and picks it (the button's work after the file window; also used by tests).</summary>
    /// <param name="fileName">The chosen file's name.</param>
    /// <param name="bytes">Its content.</param>
    /// <returns>True when added; the panel says why when not.</returns>
    internal bool AddOwnPicture(string fileName, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(bytes);
        if (session == null)
        {
            return false;
        }

        if (bytes.Length > OwnPicture.MostBytes)
        {
            TellOwnProblem("'" + fileName + "' is larger than 10 MB: choose a smaller picture.");
            return false;
        }

        string? kept = session.ImportOwnPicture(bytes, Path.GetExtension(fileName));
        if (kept == null)
        {
            TellOwnProblem("'" + fileName + "' could not be read: choose a PNG or JPEG picture (at most 50 million pixels).");
            return false;
        }

        TellOwnProblem("");
        if (!ownKinds.Exists(kind => kind.PictureFile == kept))
        {
            PixelSize size = session.OwnPictures.Find(kept)!.PixelSize;  // ImportOwnPicture has read it
            ownKinds.Add(SymbolKind.OfPicture(kept, Path.GetFileNameWithoutExtension(fileName), (double)size.Height / size.Width));
        }

        ShowStyle(SymbolStyle.Own);
        Check(symbolTiles, new HashSet<string> { kept });
        GiveOptions();
        return true;
    }

    private void AddSymbolPart()
    {
        symbolPart.Children.Add(InfoButton.Beside(Title("Symbols"), "Ctrl+click (Cmd+click on a Mac) takes several symbols: the brush and Fill then mix them, for example trees and firs."));
        UniformGrid row = new UniformGrid { Columns = 3 };
        (SymbolStyle Style, string Name, string Tip)[] styles =
        {
            (SymbolStyle.Medieval, "Medieval", "As on maps of about 1300 to 1500"),
            (SymbolStyle.Engraved, "1600s", "As on printed maps of that time"),
            (SymbolStyle.Own, "My own", "Your pictures"),
        };
        foreach ((SymbolStyle style, string name, string tip) in styles)
        {
            RadioButton button = PressedButton(name, "CartographyStyles", tip, style == SymbolStyle.Medieval);
            button.IsCheckedChanged += (sender, e) =>
            {
                if (button.IsChecked == true)
                {
                    ShowStyle(style);
                    GiveOptions();
                }
            };
            styleButtons.Add(style, button);
            row.Children.Add(button);
        }

        Button add = new Button { Content = "Add a picture..." };
        add.Click += async (sender, e) =>
        {
            PickedPicture? picked = TopLevel.GetTopLevel(this) is TopLevel window
                ? await PickedPicture.AskAsync(window.StorageProvider, "Symbol", TellOwnProblem)
                : null;
            if (picked != null)
            {
                AddOwnPicture(picked.Name, picked.Bytes);
            }
        };
        ownPart.Children.Add(InfoButton.Beside(add,
            "PNG or JPEG, at most 10 MB. A PNG with a transparent background looks best: a JPEG shows its white rectangle. The pictures you draw are saved with the map."));
        ownPart.Children.Add(ownProblem);
        symbolPart.Children.Add(row);
        symbolPart.Children.Add(ownPart);
        symbolPart.Children.Add(tileHost);
    }

    // Shows the symbols of a style, the first one picked.
    private void ShowStyle(SymbolStyle style)
    {
        shownStyle = style;
        ownPart.IsVisible = style == SymbolStyle.Own;
        symbolTiles.Clear();
        tileHost.Children.Clear();
        if (style == SymbolStyle.Own)
        {
            FindOwnPictures();
            AddTiles(ownKinds);
        }
        else
        {
            AddGroups(style);
        }

        if (symbolTiles.Count > 0)
        {
            symbolTiles[0].IsChecked = true;
        }
    }

    private void AddGroups(SymbolStyle style)
    {
        (SymbolGroup Group, string Name)[] groups =
        {
            (SymbolGroup.Relief, "Relief"), (SymbolGroup.Plants, "Plants"), (SymbolGroup.Places, "Places"),
            (SymbolGroup.Beasts, style == SymbolStyle.Medieval ? "Peoples" : "Beasts"), (SymbolGroup.Sea, "Sea"), (SymbolGroup.Ornaments, "Ornaments"),
        };
        foreach ((SymbolGroup group, string name) in groups)
        {
            tileHost.Children.Add(new TextBlock { Text = name, Opacity = 0.75 });
            AddTiles(SymbolKind.Of(group, style));
        }
    }

    private void AddTiles(IReadOnlyList<SymbolKind> kinds)
    {
        WrapPanel tiles = new WrapPanel();
        foreach (SymbolKind kind in kinds)
        {
            Bitmap? picture = session?.OwnPictures.Find(kind.PictureFile);
            SymbolTile tile = new SymbolTile(kind, ink, picture);
            tile.AddHandler(PointerPressedEvent, OnSymbolPressed, Avalonia.Interactivity.RoutingStrategies.Tunnel);
            tile.Click += (sender, e) => OnSymbolClick(tile);
            symbolTiles.Add(tile);
            tiles.Children.Add(tile);
        }

        tileHost.Children.Add(tiles);
    }

    // Lists the pictures the map's drawings show and the panel does not know yet.
    private bool FindOwnPictures()
    {
        int before = ownKinds.Count;
        foreach (Drawing drawing in session?.Editor.Cartography.Drawings ?? Array.Empty<Drawing>())
        {
            if (drawing is DrawnSymbol { PictureFile: string file } symbol && !ownKinds.Exists(kind => kind.PictureFile == file)
                && session!.OwnPictures.Bytes.ContainsKey(file))
            {
                ownKinds.Add(SymbolKind.OfPicture(file, "Picture " + (ownKinds.Count + 1), symbol.PictureHeight));
            }
        }

        return ownKinds.Count > before;
    }

    // After the map changed: a picture may be used that was not listed yet (a map just opened).
    private void RefreshOwnTiles()
    {
        if (shownStyle == SymbolStyle.Own && FindOwnPictures())
        {
            ShowStyle(SymbolStyle.Own);
            GiveOptions();
        }
    }

    // Another map was opened: its pictures are not those of the last one.
    private void ForgetOwnPictures()
    {
        ownKinds.Clear();
        TellOwnProblem("");
        if (shownStyle == SymbolStyle.Own)
        {
            ShowStyle(SymbolStyle.Own);
        }
    }

    private void TellOwnProblem(string problem)
    {
        ownProblem.Text = problem;
        ownProblem.IsVisible = problem.Length > 0;
    }
}
