// SymbolTile.cs
//
// WHAT: a small button showing one symbol of the Cartography layer, or one
// kind of line, as it will be drawn.
//
// WHY THE REAL DRAWING: the painter of the layer draws the tiles too, so
// they cannot differ from the map, and there is no picture to keep up to date.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A button showing one symbol or one kind of line (see the file header).</summary>
public sealed class SymbolTile : ToggleButton
{
    /// <summary>The side of a tile, in pixels.</summary>
    public const double Side = 50;

    /// <summary>Creates the button of a symbol.</summary>
    /// <param name="kind">The symbol.</param>
    /// <param name="ink">The painter, shared by all tiles.</param>
    public SymbolTile(SymbolKind kind, InkPainter ink)
    {
        ArgumentNullException.ThrowIfNull(kind);
        KindId = kind.Id;
        SetUp(kind.Name, new Picture(context =>
        {
            bool centred = kind.Group == SymbolGroup.Ornaments;
            ink.PaintSymbol(context, kind.Id, 1, new Point(Side / 2, centred ? Side / 2 : Side * 0.84), Side * 0.74, false, 0.45);
        }));
    }

    /// <summary>Creates the button of a kind of line.</summary>
    /// <param name="kind">The kind of line.</param>
    /// <param name="ink">The painter, shared by all tiles.</param>
    public SymbolTile(LineKind kind, InkPainter ink)
    {
        ArgumentNullException.ThrowIfNull(kind);
        KindId = kind.Id;
        List<Position> points = new List<Position> { new Position(5, 36), new Position(18, 20), new Position(30, 31), new Position(45, 14) };
        IReadOnlyList<PreparedInk> strokes = InkPainter.Prepare(LineDrawings.For(new DrawnLine("", kind.Id, points, 60, ExtraFields.None)));
        SetUp(kind.Name, new Picture(context => ink.Paint(context, strokes, 0.6)));
    }

    /// <summary>The ID of the symbol or line shown.</summary>
    public string KindId { get; }

    /// <summary>It looks like any other toggle button.</summary>
    protected override Type StyleKeyOverride => typeof(ToggleButton);

    private void SetUp(string name, Control picture)
    {
        Width = Side + 4;
        Height = Side + 4;
        Padding = new Thickness(2);
        Margin = new Thickness(1);
        Content = new Avalonia.Controls.Border { Background = PaperTile, CornerRadius = new CornerRadius(2), Child = picture, ClipToBounds = true };
        ToolTip.SetTip(this, name);
        Avalonia.Automation.AutomationProperties.SetName(this, name);
    }

    // The same paper as on the map, whatever the window's theme.
    private static readonly IBrush PaperTile = new SolidColorBrush(new InkPalette(CartographyLook.Default).Paper).ToImmutable();

    // A small sheet that only knows how to draw itself.
    private sealed class Picture : Control
    {
        private readonly Action<DrawingContext> paint;

        public Picture(Action<DrawingContext> paint)
        {
            this.paint = paint;
            Width = Side;
            Height = Side;
            IsHitTestVisible = false;
        }

        public override void Render(DrawingContext context)
        {
            paint(context);
        }
    }
}
