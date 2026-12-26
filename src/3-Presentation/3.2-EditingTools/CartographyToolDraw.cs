// CartographyToolDraw.cs
//
// WHAT: the part of the Cartography tool that adds drawings: one symbol, a
// brush stroke, a filled province, a line, a text.
//
// LAND STAYS ON LAND: a brush stroke that begins on land puts nothing in the
// sea, and one that begins at sea puts nothing on land. So trees can be
// painted along a coast without care, and waves too.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The part of the tool that adds drawings.</summary>
public sealed partial class CartographyTool
{
    // The symbol shown under the cursor, so that a click gives exactly that one.
    private DrawnSymbol? nextStamp;

    // The brush stroke in progress.
    private SymbolScatter? scatter;
    private bool strokeOnLand;
    private Position lastDab;

    // The line in progress.
    private readonly List<Position> stroke = new List<Position>();
    private bool shiftHeld;

    private DrawnSymbol StampAt(Position where)
    {
        if (nextStamp == null)
        {
            SymbolKind kind = Options.Kinds[random.Next(Options.Kinds.Count)];
            nextStamp = new DrawnSymbol(StableIds.NewDrawingId(), kind.Id, where, kind.Size * Options.Size * Unit, random.Next(1000), false, ExtraFields.None);
        }

        // An ornament has its centre under the cursor; a symbol, its middle.
        double drop = nextStamp.IsCentred ? 0 : nextStamp.Size * 0.3;
        return nextStamp with { Place = new Position(where.X, where.Y + drop) };
    }

    private void StartBrush(Position where)
    {
        scatter = NewScatter();
        strokeOnLand = IsLand(where);
        Dab(where);
    }

    private void ContinueBrush(Position where)
    {
        // A dab every third of the brush: closer ones would add nothing.
        double radius = Options.BrushPixels / view.Viewport.Scale;
        double distance = SegmentMath.Distance(lastDab, where);
        int dabs = (int)(distance / (radius / 3));
        Position from = lastDab;
        for (int i = 1; i <= dabs; i++)
        {
            double t = (double)i / dabs;
            Dab(new Position(from.X + ((where.X - from.X) * t), from.Y + ((where.Y - from.Y) * t)));
        }
    }

    private void Dab(Position where)
    {
        lastDab = where;
        scatter!.Brush(where, Options.BrushPixels / view.Viewport.Scale, place => IsLand(place) == strokeOnLand);
        unfinished.Clear();
        unfinished.AddRange(scatter.Placed);

        // Nearer ones cover those behind, as they will once drawn.
        unfinished.Sort((first, second) => ((DrawnSymbol)first).Place.Y.CompareTo(((DrawnSymbol)second).Place.Y));
    }

    private SymbolScatter NewScatter()
    {
        return new SymbolScatter(Options.Kinds, Unit * Options.Size, Options.Density, editor.Cartography.Drawings, random.Next());
    }

    private bool IsLand(Position place)
    {
        string? province = view.ProvinceAt(place);
        return province != null && !view.IsWater(province);
    }

    // The clicked province or, with Shift, every province with the same value in the map mode shown.
    private void FillAt(Position where, bool sameValue)
    {
        string? clicked = view.ProvinceAt(where);
        if (clicked == null)
        {
            StatusMessage?.Invoke(this, "Click a province to fill it.");
            return;
        }

        HashSet<string> chosen = new HashSet<string>(StringComparer.Ordinal) { clicked };
        if (sameValue && view.Painter.Colouring is IRegionNaming naming && naming.RegionKeyOf(clicked) is string key)
        {
            foreach (Province province in editor.Map.Provinces)
            {
                if (naming.RegionKeyOf(province.Id) == key)
                {
                    chosen.Add(province.Id);
                }
            }
        }

        SymbolScatter filled = NewScatter();
        foreach (string provinceId in chosen)
        {
            if (view.Shapes != null && view.Shapes.Has(provinceId))
            {
                filled.Fill(view.Shapes.BoxOf(provinceId), place => view.ProvinceAt(place) == provinceId);
            }
        }

        if (filled.Placed.Count == 0)
        {
            StatusMessage?.Invoke(this, "No room left for another symbol here.");
            return;
        }

        string full = filled.Placed.Count >= SymbolScatter.MostSymbols ? " (the most in one go)" : "";
        Change("Fill with " + Options.Kinds[0].Name.ToLowerInvariant(), filled.Placed, null, filled.Placed.Count + " symbols drawn" + full + ".");
    }

    private void FinishDrawing(string name)
    {
        if (unfinished.Count > 0)
        {
            Change(name, unfinished, null, unfinished.Count == 1 ? "Drawn." : unfinished.Count + " symbols drawn.");
        }
    }

    private void AddToStroke(Position where)
    {
        if (stroke.Count == 0 || SegmentMath.Distance(stroke[^1], where) * view.Viewport.Scale >= ToolSettings.StrokeStepPixels)
        {
            stroke.Add(where);
        }
    }

    private void FinishLine()
    {
        if (stroke.Count < 2)
        {
            StatusMessage?.Invoke(this, "Drag to draw a line.");
            return;
        }

        // Fewer points: the drawing rounds the line again anyway.
        List<Position> points = LineSimplifier.Simplify(stroke, 1.5 / view.Viewport.Scale);
        stroke.Clear();
        DrawnLine line = new DrawnLine(StableIds.NewDrawingId(), Options.LineKindId, points, Unit * Options.Size, ExtraFields.None);
        Change("Draw " + (LineKind.Find(Options.LineKindId)?.Name ?? "line").ToLowerInvariant(), new Drawing[] { line }, null, "Drawn.");
    }

    private DrawnText TextAt(Position where)
    {
        string words = Options.Text.Trim().Length == 0 ? "Name" : Options.Text.Trim();
        return new DrawnText(StableIds.NewDrawingId(), words, Options.Style, where, Options.TextSize * Unit, Options.Angle, Options.Bend, Options.Spacing, ExtraFields.None);
    }

    private void PlaceText(Position where)
    {
        DrawnText text = TextAt(where);
        Change("Write " + text.Text, new Drawing[] { text }, null, "Written.");
    }
}
