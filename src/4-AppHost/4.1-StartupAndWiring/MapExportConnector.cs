// MapExportConnector.cs (subset 4.1 Startup and wiring)
//
// WHAT: the bridge between the window's Export button (set 3.3, which asks
// through the IMapExport description) and the export subset (3.4, which
// makes the pictures). It
//   1. turns the window's choices (ExportChoices) into export settings;
//   2. prepares the map's shapes and the scene (ExportScene);
//   3. has SvgMapWriter or PngMapPainter make the file's bytes;
//   4. writes them with the safe writer of storage (2.2): a half-written
//      picture never replaces an older one.
//
// WHY HERE: 3.3 may not use 3.4 (a subset only uses lower numbers), so
// the one place that knows both, the app host, connects them, as
// MapFilesConnector does for files.
//
// The picture is made on the window's thread: PNG drawing needs it, and the
// map must not change while it is read. A big picture can keep the window
// busy for a few seconds (5,000 provinces on parchment: about 2, measured).

using System;
using System.Threading.Tasks;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Storage.FilesAndSaving;

namespace Worldbuilder.AppHost.StartupAndWiring;

/// <summary>Connects IMapExport (3.3) to the export subset (3.4) and the safe file writer (2.2).</summary>
public sealed class MapExportConnector : IMapExport
{
    /// <inheritdoc/>
    public async Task ExportAsync(MapExportRequest request, string path)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(path);
        byte[] bytes = MakeBytes(request);

        // Writing can take a moment on a slow disk: done on another thread so
        // the window stays responsive; the bytes are already complete.
        await Task.Run(() => SafeFileWriter.Write(path, stream => stream.Write(bytes, 0, bytes.Length)));
    }

    /// <summary>Makes the file's bytes (SVG text or PNG picture) without writing anything.</summary>
    /// <param name="request">What to export, and how.</param>
    /// <returns>The bytes.</returns>
    public static byte[] MakeBytes(MapExportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ExportSettings settings = SettingsOf(request.Choices, request.ShownArea);
        // The window's own prepared shapes are not reused on purpose: they
        // hold simplified copies for the screen's zoom, and the export needs
        // full detail. Preparing 5,000 provinces again takes a fraction of a
        // second (measured in the step 11 speed test with the picture itself).
        ProvinceShapes shapes = new ProvinceShapes(request.Map);
        ExportScene scene = new ExportScene(request.Map, shapes, request.Features, request.Timed, request.AttributeId, request.LevelId)
        {
            Look = request.Look,
            Characters = request.Characters,
            Cartography = request.Cartography,
            OwnPictures = request.OwnPictures,
            Conquests = request.Conquests,
        };
        return settings.Format == ExportFormat.Svg
            ? SvgMapWriter.Export(scene, settings, request.DateId)
            : PngMapPainter.Export(scene, settings, request.DateId);
    }

    /// <summary>The export settings matching the window's choices.</summary>
    /// <param name="choices">The Export window's choices.</param>
    /// <param name="shownArea">The part of the map on screen (used when only that part is wanted).</param>
    /// <returns>The settings.</returns>
    public static ExportSettings SettingsOf(ExportChoices choices, BoundingBox shownArea)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return new ExportSettings(
            choices.Svg ? ExportFormat.Svg : ExportFormat.Png,
            choices.Width,
            choices.ShownAreaOnly ? shownArea : null,
            choices.Legend,
            choices.Rivers,
            choices.Cities,
            choices.CityNames,
            choices.AllDates,
            choices.StoreValues)
        {
            CartographerStyle = choices.CartographerStyle,
            Title = choices.Title,
            SeaDecorations = choices.SeaDecorations,
        };
    }
}
