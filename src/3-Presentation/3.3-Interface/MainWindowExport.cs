// MainWindowExport.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the
// "Export..." button (step 11). It opens the Export window (ExportDialog),
// asks where to save, then has the picture made and written through
// IMapExport (made by the app host, 4.1). What is exported is what the
// window shows: the current map mode and date.
//
// WHY THROUGH AN INTERFACE: see IMapExport.cs (3.3 may not use 3.4).
// The choices are kept in lastExportChoices, so the next export starts
// from them (until the app closes).

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Export button of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private static readonly FilePickerFileType PngType = new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } };
    private static readonly FilePickerFileType SvgType = new FilePickerFileType("SVG picture") { Patterns = new[] { "*.svg" } };

    private readonly IMapExport? exporter;
    private ExportChoices lastExportChoices = ExportChoices.Default;

    // The title last suggested, and the open map it was for.
    private string suggestedTitle = "";
    private EditingSession? titleSession;

    /// <summary>
    /// Exports the shown map mode and date to a file, without any window (the button's work after the questions; also used by tests).
    /// </summary>
    /// <param name="choices">The Export window's choices.</param>
    /// <param name="path">The file to write.</param>
    /// <returns>True when the file was written; the message line says what happened.</returns>
    public async Task<bool> ExportToFileAsync(ExportChoices choices, string path)
    {
        if (exporter == null || session == null)
        {
            MessageText.Text = "Export is not available here.";
            return false;
        }

        lastExportChoices = choices;
        MessageText.Text = "Exporting " + System.IO.Path.GetFileName(path) + "...";

        // Let the window draw that message before the picture keeps it busy.
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        BoundingBox shownArea = MapArea.Viewport.VisibleMapBox(MapArea.Bounds.Width, MapArea.Bounds.Height);
        MapExportRequest request = new MapExportRequest(session.Editor.Map, session.Editor.Features, session.Editor.Timed,
            ShownAttributeId, ShownModeKey, session.Editor.ShownDateId, shownArea, choices)
        {
            Look = session.Editor.Look,
            Characters = session.Editor.Characters,
            Cartography = MapArea.Cartography,
            OwnPictures = session.OwnPictures,
            Conquests = Conquests,  // MainWindowConquests.cs
        };
        try
        {
            await exporter.ExportAsync(request, path);
            MessageText.Text = "Exported " + System.IO.Path.GetFileName(path) + ".";
            return true;
        }
        catch (Exception problem)
        {
            MessageText.Text = "The picture could not be exported: " + problem.Message;
            return false;
        }
    }

    // "async void" because Avalonia's Click wants it. Nothing may escape it:
    // an error here would close the app, so every problem (even one from the
    // system's file window) ends up in the message line instead.
    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await ExportWithQuestionsAsync();
        }
        catch (Exception problem)
        {
            MessageText.Text = "The picture could not be exported: " + problem.Message;
        }
    }

    // Offers the map's name as the picture's title. A title the user typed is kept as long as the same map is open.
    private void SuggestTitle()
    {
        bool untouched = lastExportChoices.Title == suggestedTitle;
        if (session != titleSession || untouched)
        {
            string name = currentPath == null ? "" : ExportNames.MapName(currentPath);
            suggestedTitle = name.Length > ExportChoices.LongestTitle ? name.Substring(0, ExportChoices.LongestTitle).Trim() : name;
            titleSession = session;
            lastExportChoices = lastExportChoices with { Title = suggestedTitle };
        }
    }

    // The Export window, then the save window, then the export.
    private async Task ExportWithQuestionsAsync()
    {
        if (exporter == null || session == null)
        {
            MessageText.Text = "Export is not available here.";
            return;
        }

        string modeName = ShownModeName();
        string dateLabel = ShownDateLabel();
        string whatIsShown = "Map mode: " + modeName + "." + (dateLabel.Length > 0 ? " Date: " + dateLabel + "." : "");
        SuggestTitle();
        ExportChoices? choices = await ExportDialog.AskAsync(this, lastExportChoices, whatIsShown);
        if (choices == null)
        {
            return; // the user cancelled
        }

        lastExportChoices = choices;

        // An SVG of every date holds them all: its name says no single date.
        string nameDate = choices.Svg && choices.AllDates ? "" : dateLabel;
        string? path = await AskExportPathAsync(choices.Svg, ExportNames.Suggest(currentPath, modeName, nameDate, choices.Svg));
        if (path != null)
        {
            await ExportToFileAsync(choices, path);
        }
    }

    // Asks where to save the picture; null when cancelled or not a local folder.
    private async Task<string?> AskExportPathAsync(bool svg, string suggestedName)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export the map",
            SuggestedFileName = suggestedName,
            DefaultExtension = svg ? "svg" : "png",
            FileTypeChoices = new List<FilePickerFileType> { svg ? SvgType : PngType },
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await WhileFileWindowAsync(StorageProvider.SaveFilePickerAsync(options));
        if (file == null)
        {
            return null;
        }

        string? path = file.TryGetLocalPath();
        if (path == null)
        {
            MessageText.Text = "This place cannot be used for saving; pick a folder on this computer.";
            return null;
        }

        // Some systems give the name back without its ending.
        string ending = svg ? ".svg" : ".png";
        return path.EndsWith(ending, StringComparison.OrdinalIgnoreCase) ? path : path + ending;
    }

    // The shown map mode's name, without its key ("Culture", not "2  Culture");
    // on the relations mode, with the chosen state ("States: relations of Runios").
    private string ShownModeName()
    {
        if (Conquests != null)
        {
            return "Conquests since " + Conquests.LabelOf(Conquests.Choices.FromDateId);
        }

        AttributeDefinition? states = ShownAttributeId == null || session == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        if (states != null && states.Kind == AttributeKind.States && FunctionMapModes.IsRelationsKey(ShownLevelId))
        {
            return FunctionMapModes.TitleOf(states, ShownModeKey!, session!.Editor.Characters);
        }

        int shown = MapModeList.PositionOf(modes, ShownAttributeId, ShownLevelId);
        return shown >= 0 && shown < modes.Count ? modes[shown].Name : "Provinces";
    }

    // The shown date's label; "Start" before the first date; "" when the map has no dates.
    private string ShownDateLabel()
    {
        if (session == null || session.Editor.Timed.Timeline.Dates.Count == 0)
        {
            return "";
        }

        HistoryDate? date = session.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        return date == null ? "Start" : date.Label;
    }
}
