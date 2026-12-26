// CartographyPanelDraw.cs
//
// WHAT: the part of the Cartography panel for drawing symbols and lines: the
// kinds of lines, the pen, and the size, density and brush. The symbols
// themselves are laid out in CartographyPanelStyles.cs.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The symbols and lines of the panel.</summary>
public sealed partial class CartographyPanel
{
    private readonly List<SymbolTile> symbolTiles = new List<SymbolTile>();
    private readonly List<SymbolTile> lineTiles = new List<SymbolTile>();
    private readonly StackPanel symbolPart = new StackPanel { Spacing = 4 };
    private readonly StackPanel linePart = new StackPanel { Spacing = 4 };
    private readonly SliderRow sizeRow = new SliderRow("Size", 0.3, 3, 0.1, AsPercent) { Value = 1 };
    private readonly SliderRow densityRow = new SliderRow("Density", 0.4, 2, 0.1, AsPercent) { Value = 1 };
    private readonly SliderRow brushRow = new SliderRow("Brush", 10, 200, 5, pixels => pixels.ToString("0"));
    private readonly List<SymbolTile> colourTiles = new List<SymbolTile>();
    private readonly StackPanel penPart = new StackPanel { Spacing = 4 };
    private readonly CheckBox penFilled = new CheckBox { Content = "Filled" };
    private Control fillInfo = null!;

    /// <summary>The buttons of the symbols (for tests).</summary>
    internal IReadOnlyList<SymbolTile> SymbolTiles
    {
        get { return symbolTiles; }
    }

    /// <summary>The colours of the pen (for tests).</summary>
    internal IReadOnlyList<SymbolTile> PenColours
    {
        get { return colourTiles; }
    }

    /// <summary>The pen's "Filled" box (for tests).</summary>
    internal CheckBox PenFilled
    {
        get { return penFilled; }
    }

    private Control MakeDrawPart()
    {
        brushRow.Value = 45;
        sizeRow.Changed += (sender, e) => GiveOptions();
        densityRow.Changed += (sender, e) => GiveOptions();
        brushRow.Changed += (sender, e) => GiveOptions();

        AddSymbolPart();
        ShowStyle(SymbolStyle.Medieval);
        AddLineTiles();
        AddPenPart();
        fillInfo = InfoButton.Line("Shift+click: all alike",
            "Shift+click fills every province with the same value in the map mode shown. Example: show your terrain map mode, pick the trees, and Shift+click one forest: all the forests are filled.", 0.75);
        StackPanel part = new StackPanel { Spacing = 6 };
        part.Children.Add(sizeRow);
        part.Children.Add(densityRow);
        part.Children.Add(brushRow);
        part.Children.Add(fillInfo);
        part.Children.Add(symbolPart);
        part.Children.Add(linePart);
        part.Children.Add(penPart);
        return part;
    }

    private void AddPenPart()
    {
        penPart.Children.Add(Title("Colour"));
        WrapPanel colours = new WrapPanel();
        foreach (PenColour colour in PenColour.All)
        {
            SymbolTile tile = new SymbolTile(colour, ink) { IsChecked = colour == PenColour.All[0] };
            tile.Click += (sender, e) =>
            {
                Check(colourTiles, new HashSet<string> { tile.KindId });
                GiveOptions();
            };
            colourTiles.Add(tile);
            colours.Children.Add(tile);
        }

        penPart.Children.Add(colours);
        penFilled.Click += (sender, e) => GiveOptions();
        penPart.Children.Add(InfoButton.Beside(penFilled, "Closes what you draw and fills it with the colour. With Ink, it is filled with paper and hides the map under it. Symbols and texts always stay on top."));
    }

    private void AddLineTiles()
    {
        linePart.Children.Add(Title("Lines"));
        WrapPanel lines = new WrapPanel();
        foreach (LineKind kind in LineKind.All)
        {
            SymbolTile tile = new SymbolTile(kind, ink) { IsChecked = kind.Id == "road" };
            tile.Click += (sender, e) =>
            {
                Check(lineTiles, new HashSet<string> { tile.KindId });
                GiveOptions();
            };
            lineTiles.Add(tile);
            lines.Children.Add(tile);
        }

        linePart.Children.Add(lines);
    }

    private void ShowDrawPart(CartographyAction action)
    {
        bool spreads = action == CartographyAction.Brush || action == CartographyAction.Fill;
        symbolPart.IsVisible = spreads || action == CartographyAction.Stamp;
        linePart.IsVisible = action == CartographyAction.Line;
        penPart.IsVisible = action == CartographyAction.Pen;
        sizeRow.IsVisible = symbolPart.IsVisible || linePart.IsVisible || penPart.IsVisible;
        densityRow.IsVisible = spreads;
        brushRow.IsVisible = action == CartographyAction.Brush || action == CartographyAction.Erase;
        fillInfo.IsVisible = action == CartographyAction.Fill;
    }

    private void GiveDrawOptions(CartographyOptions options)
    {
        List<SymbolKind> kinds = new List<SymbolKind>();
        foreach (SymbolTile tile in symbolTiles)
        {
            if (tile.IsChecked == true)
            {
                kinds.Add(tile.Kind!);
            }
        }

        options.Kinds = kinds;
        options.Symbols = shownStyle;
        options.PenColourId = colourTiles.Find(tile => tile.IsChecked == true)?.KindId ?? options.PenColourId;
        options.PenFilled = penFilled.IsChecked == true;

        SymbolTile? line = lineTiles.Find(tile => tile.IsChecked == true);
        options.LineKindId = line?.KindId ?? options.LineKindId;
        options.Size = sizeRow.Value;
        options.Density = densityRow.Value;
        options.BrushPixels = brushRow.Value;
    }

    // A click event does not say which keys were held; the press before it does.
    private bool mixing;

    private void OnSymbolPressed(object? sender, PointerPressedEventArgs e)
    {
        mixing = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
    }

    private void OnSymbolClick(SymbolTile tile)
    {
        KeepPicked(tile.KindId, mixing);
        mixing = false;
        GiveOptions();
    }

    // One symbol alone, or one more or fewer in the mix. At least one stays picked.
    private void KeepPicked(string kindId, bool mix)
    {
        HashSet<string> picked = new HashSet<string>();
        foreach (SymbolTile tile in symbolTiles)
        {
            // The clicked tile has already been switched by the click.
            if (mix && tile.IsChecked == true)
            {
                picked.Add(tile.KindId);
            }
        }

        if (picked.Count == 0)
        {
            picked.Add(kindId);
        }

        Check(symbolTiles, picked);
    }

    private static void Check(List<SymbolTile> tiles, HashSet<string> picked)
    {
        foreach (SymbolTile tile in tiles)
        {
            tile.IsChecked = picked.Contains(tile.KindId);
        }
    }
}
