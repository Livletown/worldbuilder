// CartographerPicture.cs (subset 3.4 Export)
//
// WHAT: prepares a picture in the CARTOGRAPHER STYLE (the project owner's
// request, 27 December 2026: export the map with the look of the Cartographer
// theme): parchment with browned edges, a frame of leaves, coasts, rivers and
// towns in ink, old letters, a title in an ornate frame, a compass rose and
// ships. The map mode's colours stay, a little paler.
//
// HOW: nothing new is drawn here. The Cartography layer already knows how to
// draw old maps in both formats, so this makes a COPY of the scene in which
// that layer is on, with a suitable look and a few more drawings. The map
// itself and its file are never changed.
//
// WHEN THE LAYER IS ALREADY ON, the user's own drawings and choices are kept;
// only the parchment and a frame are certain. When it is hidden, its drawings
// stay hidden: the user put them away.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.Export;

/// <summary>Prepares pictures in the cartographer style (see the file header).</summary>
internal static class CartographerPicture
{
    /// <summary>How strongly the map mode's colours show, in percent, unless the user's own layer says otherwise.</summary>
    public const double MapStrength = 62;

    // Everything below is compared with an "ornament": a fortieth of the picture's longer side.
    private const double SeaRound = 3;
    private const double UsualTitle = 10;
    private const double WidestTitle = 13;

    // The title frame's drawing, compared with its size (OrnamentDrawings.TitleFrame).
    private const double TitleTop = 0.38;
    private const double TitleBottom = 0.31;
    private const double TitleTextWidth = 0.66;
    private const double TitleTextHeight = 0.17;

    // The same number always gives the same ships.
    private const int SeaSeed = 7;

    // The old letters, inside the app.
    private static readonly string NameFont = CartographyLetters.TypefaceOf(LetterStyle.Roman).FontFamily.ToString();

    /// <summary>The scene to draw for some settings.</summary>
    /// <param name="scene">What the picture is made from. Not changed.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="dateId">The date shown, or null for the starting values.</param>
    /// <returns>A copy in the cartographer style, or the same scene when the settings do not ask for it.</returns>
    public static ExportScene Prepare(ExportScene scene, ExportSettings settings, string? dateId)
    {
        if (!settings.CartographerStyle)
        {
            return scene;
        }

        bool ownLayer = scene.Cartography.Look.Shown;
        List<Drawing> drawings = ownLayer ? new List<Drawing>(scene.Cartography.Drawings) : new List<Drawing>();
        BoundingBox map = ExportLayout.WholeMap(scene, settings);
        BoundingBox content = settings.Area ?? WithDrawings(map, drawings);
        double ornament = CartographyLook.UnitSizeFor(content);
        CartographyLook look = LookOf(scene.Cartography.Look, ornament);

        // Sea round the whole map; a chosen part of it is framed exactly as asked.
        BoundingBox inner = settings.Area ?? ExportLayout.Join(map.Grow(SeaRound * ornament), content.Grow(0.5 * ornament));
        bool hasOwnSea = HasSeaDrawings(drawings);
        string title = settings.Title.Trim();
        if (title.Length > 0)
        {
            inner = AddTitle(drawings, title, content, inner, ornament, settings.Area != null);
        }

        SheetPlan plan = new SheetPlan(inner, ornament);
        ExportScene prepared = Copy(scene, look, drawings, plan);
        if (settings.SeaDecorations && !hasOwnSea)
        {
            drawings.AddRange(SeaDrawings(prepared, settings, dateId, drawings));
            prepared = Copy(scene, look, drawings, plan);
        }

        return prepared;
    }

    /// <summary>The font names an SVG file asks for.</summary>
    /// <param name="look">The look of the names of regions.</param>
    /// <returns>The look's font; for the old letters, the names of the font written inside the file.</returns>
    public static string SvgFamiliesOf(MapLook look)
    {
        return look.FontFamily == NameFont ? "'IM FELL English', 'IM Fell English'" : look.FontFamily;
    }

    private static ExportScene Copy(ExportScene scene, CartographyLook look, List<Drawing> drawings, SheetPlan plan)
    {
        InkPalette palette = new InkPalette(look);
        MapColour ink = ToMapColour(palette.Ink);
        return new ExportScene(scene.Map, scene.Shapes, scene.Features, scene.Timed, scene.AttributeId, scene.LevelId)
        {
            Characters = scene.Characters,
            OwnPictures = scene.OwnPictures,
            Cartography = new CartographyBook(look, drawings),
            Plan = plan,
            NoValueColour = palette.Paper,

            // The names keep their size and place; the old font has no bold letters.
            Look = scene.Look with
            {
                FontFamily = NameFont,
                Bold = false,
                TextColour = ink,
                OutlineColour = ToMapColour(palette.Paper),
                ValueBorderColour = ink,
            },
        };
    }

    private static CartographyLook LookOf(CartographyLook own, double ornament)
    {
        if (own.Shown)
        {
            return own with { Paper = PaperChoice.Parchment, Frame = own.Frame == FrameChoice.None ? FrameChoice.Ornate : own.Frame };
        }

        // Which provinces are water is a fact about the map, not a matter of look: it is kept.
        return CartographyLook.Default with
        {
            Shown = true,
            Frame = FrameChoice.Ornate,
            MapStrength = MapStrength,
            UnitSize = ornament,
            WaterAttributeId = own.WaterAttributeId,
            WaterValueId = own.WaterValueId,
        };
    }

    // The box round the map and its drawings.
    private static BoundingBox WithDrawings(BoundingBox map, List<Drawing> drawings)
    {
        CartographyPainter painter = new CartographyPainter();  // knows the real size of a text
        BoundingBox box = map;
        foreach (Drawing drawing in drawings)
        {
            box = ExportLayout.Join(box, drawing is DrawnText text ? painter.BoxOf(text) : drawing.Box);
        }

        return box;
    }

    // Puts the title above the map (or at the top of a chosen part) and returns the sheet, higher if needed.
    private static BoundingBox AddTitle(List<Drawing> drawings, string title, BoundingBox content, BoundingBox inner, double ornament, bool partOnly)
    {
        double length = Math.Max(new CartographyLetters().Lay(title, LetterStyle.Gothic, 0, 0).Length, 0.1);

        // A long title gets a wider frame, up to a limit; then its letters get smaller.
        double wished = Math.Clamp(length * ornament * 1.1 / TitleTextWidth, UsualTitle * ornament, WidestTitle * ornament);
        double size = Math.Min(wished, (inner.MaxX - inner.MinX) * 0.6);
        double letters = Math.Min(size * TitleTextHeight, size * TitleTextWidth / length);
        double x = (inner.MinX + inner.MaxX) / 2;
        double gap = ornament * 0.4;
        double y = partOnly ? inner.MinY + gap + (size * TitleTop) : content.MinY - gap - (size * TitleBottom);
        drawings.Add(new DrawnSymbol(StableIds.NewDrawingId(), "title", new Position(x, y), size, 0, false, ExtraFields.None));

        // The panel's middle is a little above the drawing's.
        drawings.Add(new DrawnText(StableIds.NewDrawingId(), title, LetterStyle.Gothic, new Position(x, y - (size * 0.015)), letters, 0, 0, 0, ExtraFields.None));
        double top = Math.Min(inner.MinY, y - (size * TitleTop) - gap);
        return new BoundingBox(inner.MinX, top, inner.MaxX, inner.MaxY);
    }

    // A compass rose, ships and monsters where the sea is free: not on the land, the towns, the title or the legend.
    private static IReadOnlyList<DrawnSymbol> SeaDrawings(ExportScene scene, ExportSettings settings, string? dateId, List<Drawing> drawings)
    {
        CartographyLook look = scene.Cartography.Look;
        SheetPlan plan = scene.Plan!;
        bool medieval = FeatureDrawings.AreMedieval(drawings);
        List<Drawing> taken = new List<Drawing>(drawings);
        if (settings.ShowCities)
        {
            foreach (City city in scene.Features.Cities)
            {
                taken.Add(FeatureDrawings.TownOf(city, plan.OrnamentSize, medieval));
            }
        }

        if (settings.ShowLegend)
        {
            ExportLayout layout = ExportLayout.Around(plan.Outer(look.Frame), settings.Width);
            LegendLayout legend = scene.LegendIn(layout, look, plan.Inner, dateId);

            // Only its box counts: a line from corner to corner has the same one.
            taken.Add(new DrawnLine("", "road", new List<Position>
            {
                layout.Viewport.ToMap(new Position(legend.BoxX, legend.BoxY)),
                layout.Viewport.ToMap(new Position(legend.BoxX + legend.BoxWidth, legend.BoxY + legend.BoxHeight)),
            }, 1, ExtraFields.None));
        }

        HashSet<string>? water = CartographyWater.Of(scene.BookAt(dateId), look, scene.Map);
        ProvincePicker picker = new ProvincePicker(scene.Shapes);
        bool IsLand(Position place)
        {
            string? province = picker.FindAt(place);
            return province != null && (water == null || !water.Contains(province));
        }

        return MapDecorator.Sea(plan.Inner, IsLand, plan.OrnamentSize, taken, SeaSeed, medieval ? SymbolStyle.Medieval : SymbolStyle.Engraved);
    }

    // True when the user drew the sea already: nothing is added to it.
    private static bool HasSeaDrawings(List<Drawing> drawings)
    {
        foreach (Drawing drawing in drawings)
        {
            if (drawing is DrawnSymbol symbol && SymbolKind.Find(symbol.Kind)?.Group == SymbolGroup.Sea)
            {
                return true;
            }
        }

        return false;
    }

    private static MapColour ToMapColour(Color colour)
    {
        return new MapColour(colour.R, colour.G, colour.B);
    }
}
