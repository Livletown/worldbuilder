// EditingSession.cs
//
// WHAT: everything needed to edit one map in the window, connected
// together: the MapEditor (1.5), the tools of 3.2 (pen, selection, eraser,
// since step 7b the River and City tools with the selected river or city,
// since step 10c the Paint tool and the Scale and rotate tool; the Move
// province tool became part of the Select tool; since step 10d the Split
// tool), and the map view (3.1).
// It switches tools, runs undo and redo, and passes the tools' messages on
// to the window. Copy, cut, paste and delete of provinces are in
// EditingSessionClipboard.cs.
//
// WHY: the window's code-behind (MainWindow.axaml.cs) should only react to
// buttons. Keeping the wiring here means "open another map" is one line:
// throw the old session away, make a new one. It also makes the whole chain
// (click -> tool -> command -> redraw) testable without buttons.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The tools a user can pick in the toolbar.</summary>
public enum ToolChoice
{
    /// <summary>No editing: every button drags (pans) the view. Called "Move" before step 6b.</summary>
    Pan,

    /// <summary>The pen: draw lines.</summary>
    Draw,

    /// <summary>The pen in straight-segment mode: click nodes, then the style makes the border (step 10c).</summary>
    DrawStraight,

    /// <summary>The selection tool: click or drag round provinces, drag selected ones to move them, merge them.</summary>
    Select,

    /// <summary>The eraser: click or drag over borders to erase them (step 6b).</summary>
    Erase,

    /// <summary>Paint an attribute value onto provinces (step 10c).</summary>
    Paint,

    /// <summary>Resize and turn the selected provinces (step 10c).</summary>
    Transform,

    /// <summary>The River tool: draw a river, or click one to select it (step 7b).</summary>
    River,

    /// <summary>The City tool: click to add a city, click or drag one to select or move it (step 7b).</summary>
    City,

    /// <summary>The Split tool: split one province into several, with a preview (step 10d).</summary>
    Split,

    /// <summary>The Edit shape tool: move, add and delete the nodes of provinces' borders (step 10e).</summary>
    Shape,

    /// <summary>The Island tool: add an island or a group of islands, with a preview (step 13).</summary>
    Island,

    /// <summary>Draw on the Cartography layer: mountains, trees, coasts... (format 1.31).</summary>
    Cartography,

    /// <summary>Move and resize the background image (step 13).</summary>
    Background,
}

/// <summary>One map being edited in a map view (see the file header).</summary>
public sealed partial class EditingSession
{
    private readonly MapView view;
    private readonly Dictionary<string, ListMemory> listMemories = new Dictionary<string, ListMemory>(StringComparer.Ordinal);

    /// <summary>Shows the editor's map in the view and connects the tools to it.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The map to edit.</param>
    public EditingSession(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        Editor = editor;
        Pen = new PenTool(view, editor);
        Selection = new SelectTool(view, editor);
        Eraser = new EraserTool(view, editor);
        RightButtonEraser = new EraserTool(view, editor);
        Painter = new PaintTool(view, editor);
        Transformer = new TransformTool(view, editor, Selection);
        Splitter = new SplitTool(view, editor);
        Splitter.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        BackgroundMover = new BackgroundTool(view, editor);
        BackgroundMover.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Islands = new IslandTool(view, editor);
        Islands.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        ShapeEditor = new ShapeTool(view, editor);
        ShapeEditor.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Features = new FeatureSelection(editor);
        Rivers = new RiverTool(view, editor, Features);
        Cities = new CityTool(view, editor, Features);
        Rivers.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Cities.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Features.Changed += (sender, e) => view.RedrawOverlay();

        // A city picked with the City tool is also selected for the
        // attribute panel, where its values and groups are set (step 10c).
        // That selection replaces the provinces selected before, as a
        // click on the city with the Select tool would.
        Features.Changed += (sender, e) =>
        {
            if (Features.SelectedCity != null)
            {
                Selection.SelectOnlyCity(Features.SelectedCity.Id);
            }
        };
        Editor.FeaturesChanged += OnFeaturesChanged;
        Pen.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Selection.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Eraser.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        RightButtonEraser.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Painter.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Transformer.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Editor.Changed += OnMapChanged;
        view.Tool = null;
        view.ShowMap(editor.Map);
        view.ShowFeatures(editor.Features);
        ConnectFlags();  // EditingSessionFlags.cs
        ConnectCartography();  // EditingSessionCartography.cs
        if (view.ShowsCartography)
        {
            view.FitWholeMap();  // again: with the frame and the drawings at sea
        }
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised after every change of the map (to update the Undo and Redo buttons).</summary>
    public event EventHandler? MapChanged;

    /// <summary>The map being edited.</summary>
    public MapEditor Editor { get; }

    /// <summary>The pen tool.</summary>
    public PenTool Pen { get; }

    /// <summary>The selection tool.</summary>
    public SelectTool Selection { get; }

    /// <summary>
    /// The name lists of this computer, for the Generate buttons (format 1.17).
    /// They belong to the app, not to the map: the main window gives every
    /// session its own keeper (NameListKeeper.cs); by default, lists in memory only.
    /// </summary>
    public NameListKeeper Names { get; set; } = new NameListKeeper();

    /// <summary>
    /// The lineage generator's presets of this computer ("Medieval", "Elves", "Modern"...).
    /// Like the name lists, they belong to the app; by default, in memory only.
    /// </summary>
    public LineagePresetKeeper Presets { get; set; } = new LineagePresetKeeper();

    /// <summary>What the window "Generate people" remembers while the map is open.</summary>
    internal GeneratorMemory Generator { get; } = new GeneratorMemory();

    /// <summary>
    /// How the user arranged a list of objects (what it is grouped by, what is
    /// folded), kept while the map is open. The same object each time.
    /// </summary>
    /// <param name="listKey">The list, for example "characters" (FolderLists).</param>
    /// <returns>Its memory, new the first time.</returns>
    public ListMemory ListMemoryOf(string listKey)
    {
        ArgumentNullException.ThrowIfNull(listKey);
        if (!listMemories.TryGetValue(listKey, out ListMemory? memory))
        {
            memory = new ListMemory();
            listMemories.Add(listKey, memory);
        }

        return memory;
    }

    /// <summary>The eraser.</summary>
    public EraserTool Eraser { get; }

    /// <summary>
    /// The eraser of the right button while a pen is in use (step 13). A
    /// second eraser, always in Borders mode: a right-drag while drawing
    /// erases the borders it touches, whatever mode the Eraser tool is set to,
    /// so a quick correction never deletes a whole area of provinces.
    /// </summary>
    public EraserTool RightButtonEraser { get; }

    /// <summary>The Paint tool (step 10c).</summary>
    public PaintTool Painter { get; }

    /// <summary>The Scale and rotate tool (step 10c).</summary>
    public TransformTool Transformer { get; }

    /// <summary>The Split tool (step 10d).</summary>
    public SplitTool Splitter { get; }

    /// <summary>The Move image tool (step 13).</summary>
    public BackgroundTool BackgroundMover { get; }

    /// <summary>The Island tool (step 13).</summary>
    public IslandTool Islands { get; }

    /// <summary>The selected river or city (step 7b).</summary>
    public FeatureSelection Features { get; }

    /// <summary>The River tool (step 7b).</summary>
    public RiverTool Rivers { get; }

    /// <summary>The City tool (step 7b).</summary>
    public CityTool Cities { get; }

    /// <summary>The tool in use.</summary>
    public ToolChoice CurrentTool { get; private set; } = ToolChoice.Pan;

    /// <summary>Undoes the last change and says so in the status line.</summary>
    public void Undo()
    {
        if (Editor.ViewMode)
        {
            // The editor would refuse it too; this says why (MapEditorViewMode.cs).
            StatusMessage?.Invoke(this, "Nothing undone: " + MapEditor.ViewModeRefusal);
            return;
        }

        // The tool in use first takes back its own unfinished steps (a node
        // of Draw straight, a drag still going on, a move of the image).
        IUndoesOwnSteps? tool = view.Tool as IUndoesOwnSteps;
        string? own = tool?.UndoOwnStep();
        if (own != null)
        {
            StatusMessage?.Invoke(this, "Undone: " + own + ".");
            return;
        }

        // Ctrl+Z now goes past the tool's own steps: a later Ctrl+Y must redo
        // this map step, not an own step taken back earlier.
        tool?.ForgetRedo();

        string? name = Editor.Undo();
        StatusMessage?.Invoke(this, name == null ? "Nothing to undo." : "Undone: " + name + ".");
    }

    /// <summary>Redoes the last undone change and says so in the status line.</summary>
    public void Redo()
    {
        if (Editor.ViewMode)
        {
            // The editor would refuse it too; this says why (MapEditorViewMode.cs).
            StatusMessage?.Invoke(this, "Nothing redone: " + MapEditor.ViewModeRefusal);
            return;
        }

        string? own = (view.Tool as IUndoesOwnSteps)?.RedoOwnStep();
        if (own != null)
        {
            StatusMessage?.Invoke(this, "Redone: " + own + ".");
            return;
        }

        string? name = Editor.Redo();
        StatusMessage?.Invoke(this, name == null ? "Nothing to redo." : "Redone: " + name + ".");
    }

    /// <summary>Stops listening to the editor (call before throwing the session away).</summary>
    public void Close()
    {
        view.Tool = null;
        view.RightButtonTool = null;
        Editor.Changed -= OnMapChanged;
        Editor.FeaturesChanged -= OnFeaturesChanged;
        Selection.Detach();
        Features.Detach();
        ShapeEditor.Detach();
        DisconnectCartography();
        view.Painter.FlagOfState = null;  // the next session connects its own flags
    }

    /// <summary>The pen's snap distance at the current zoom, in map units (river commands need it).</summary>
    public double SnapDistance
    {
        get { return ToolSettings.SnapPixels / view.Viewport.Scale; }
    }

    /// <summary>Deletes the selected river or city, if any (Delete key or the panel's button).</summary>
    public void DeleteSelectedFeature()
    {
        string? id = Features.SelectedId;
        if (id == null)
        {
            return;
        }

        CommandResult result;
        string? leftWater = null;
        try
        {
            if (Features.SelectedRiver != null)
            {
                DeleteRiverCommand command = new DeleteRiverCommand(id);
                result = Editor.Execute(command);
                leftWater = command.LeftWater;
            }
            else
            {
                result = Editor.Execute(new DeleteCityCommand(id));
            }
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            StatusMessage?.Invoke(this, "Not deleted, because of an internal error: " + problem.Message);
            return;
        }

        string message = result.WasDone ? "Deleted." : "Not deleted: " + result.RefusalReason;
        if (leftWater != null)
        {
            message += " The water channel stays: " + leftWater;
        }

        StatusMessage?.Invoke(this, message);
    }

    // Rivers and cities changed (command, undo, redo): redraw them.
    private void OnFeaturesChanged(object? sender, EventArgs e)
    {
        view.ShowFeatures(Editor.Features);
    }

    // Every change (command, undo, redo) is redrawn here, and only here.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        view.ApplyChanges(changes);
        Splitter.OnMapChanged();
        Islands.OnMapChanged();
        MapChanged?.Invoke(this, EventArgs.Empty);
    }
}
