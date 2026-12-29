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

    // The empty sea round the land, compared with an "ornament": a fortieth of the picture's longer side.
    private const double SeaRound = 3;

    // Zoomed in further than this, towns and coast lines grow with the picture: finer ones along
    // all the coasts of a large map would take minutes and make huge files.
    private const double SmallestUnit = 0.1;

    // The same number gives the same ships, as long as the settings, the legend and the title are the same.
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
        double unit = Math.Max(ornament, SmallestUnit * CartographyLook.UnitSizeFor(map));
        CartographyLook look = LookOf(scene.Cartography.Look, unit);

        // Sea round the whole map; a chosen part of it is framed exactly as asked.
        BoundingBox inner = settings.Area ?? ExportLayout.Join(map.Grow(SeaRound * ornament), content.Grow(0.5 * ornament));
        PictureTitle? title = TitleOf(settings, drawings, content, inner, ornament);
        if (title != null && settings.Area == null)
        {
            inner = new BoundingBox(inner.MinX, Math.Min(inner.MinY, title.TopWithGap(ornament)), inner.MaxX, inner.MaxY);
        }

        SheetPlan plan = new SheetPlan(inner, ornament);
        ExportScene prepared = Copy(scene, look, drawings, plan, title);
        if (settings.SeaDecorations && !drawings.Exists(IsShipOrBeast))
        {
            drawings.AddRange(SeaDrawings(prepared, settings, dateId, drawings));
            prepared = Copy(scene, look, drawings, plan, title);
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

    private static ExportScene Copy(ExportScene scene, CartographyLook look, List<Drawing> drawings, SheetPlan plan, PictureTitle? title)
    {
        InkPalette palette = new InkPalette(look);
        MapColour ink = ToMapColour(palette.Ink);
        return new ExportScene(scene.Map, scene.Shapes, scene.Features, scene.Timed, scene.AttributeId, scene.LevelId)
        {
            Characters = scene.Characters,
            OwnPictures = scene.OwnPictures,
            Conquests = scene.Conquests,
            Cartography = new CartographyBook(look, drawings),
            Plan = plan,
            Title = title,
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

    private static CartographyLook LookOf(CartographyLook own, double unit)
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
            UnitSize = unit,
            WaterAttributeId = own.WaterAttributeId,
            WaterValueId = own.WaterValueId,
        };
    }

    // The title, or null when none is asked for or when the user drew a title frame already.
    private static PictureTitle? TitleOf(ExportSettings settings, List<Drawing> drawings, BoundingBox content, BoundingBox inner, double ornament)
    {
        string words = settings.Title.Trim();
        if (words.Length == 0 || drawings.Exists(drawing => drawing is DrawnSymbol symbol && symbol.Kind == "title"))
        {
            return null;
        }

        return settings.Area is BoundingBox part ? PictureTitle.Inside(words, part, ornament) : PictureTitle.Above(words, content, inner, ornament);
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

    // A compass rose, ships and monsters where the sea is free: not on the land, the towns, the title or the legend.
    private static IReadOnlyList<DrawnSymbol> SeaDrawings(ExportScene scene, ExportSettings settings, string? dateId, List<Drawing> drawings)
    {
        CartographyLook look = scene.Cartography.Look;
        SheetPlan plan = scene.Plan!;
        bool medieval = FeatureDrawings.AreMedieval(drawings);
        List<Drawing> taken = new List<Drawing>(drawings);
        if (scene.Title != null)
        {
            taken.Add(scene.Title.Frame);
        }

        if (settings.ShowCities)
        {
            foreach (City city in scene.Features.Cities)
            {
                taken.Add(FeatureDrawings.TownOf(city, look.UnitSize > 0 ? look.UnitSize : plan.OrnamentSize, medieval));
            }
        }

        if (settings.ShowLegend)
        {
            ExportLayout layout = ExportLayout.Around(plan.Outer(look.Frame), settings.Width);

            // Each layer of an SVG has the legend of its date, but the ships are the same in all of them.
            bool everyDate = settings.Format == ExportFormat.Svg && settings.AllDates;
            foreach (string? date in everyDate ? scene.AllDateIds() : new[] { dateId })
            {
                LegendLayout legend = scene.LegendIn(layout, look, plan.Inner, date);

                // Only its box counts: a line from corner to corner has the same one.
                taken.Add(new DrawnLine("", "road", new List<Position>
                {
                    layout.Viewport.ToMap(new Position(legend.BoxX, legend.BoxY)),
                    layout.Viewport.ToMap(new Position(legend.BoxX + legend.BoxWidth, legend.BoxY + legend.BoxHeight)),
                }, 1, ExtraFields.None));
            }
        }

        HashSet<string>? water = CartographyWater.Of(scene.BookAt(dateId), look, scene.Map);
        LandGrid land = new LandGrid(LandOutline.Of(scene.Map, id => water == null || !water.Contains(id)), plan.Inner, plan.OrnamentSize / 8);
        return MapDecorator.Sea(plan.Inner, land.IsLand, plan.OrnamentSize, taken, SeaSeed, medieval ? SymbolStyle.Medieval : SymbolStyle.Engraved);
    }

    // True for what sails or swims: a sea with some was decorated by the user, and nothing is added to it.
    private static bool IsShipOrBeast(Drawing drawing)
    {
        return drawing is DrawnSymbol symbol && SymbolKind.Find(symbol.Kind)?.Group == SymbolGroup.Sea
            && symbol.Kind is not ("waves" or "old-waves" or "rocks" or "whirlpool");
    }

    private static MapColour ToMapColour(Color colour)
    {
        return new MapColour(colour.R, colour.G, colour.B);
    }
}
