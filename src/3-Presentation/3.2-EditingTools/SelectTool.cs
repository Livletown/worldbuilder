// SelectTool.cs
//
// WHAT: the Select tool, which since step 10c also MOVES provinces (the
// project owner asked for Select and Move province to be one tool):
//   - click a province: select it (and only it); Shift-click: add it to
//     the selection, or take it out;
//   - RIGHT click (0.35.0): select the whole group or state the province
//     is in, on the level the map mode shows (Shift: add or take out);
//   - Ctrl+click (Cmd+click on a Mac, 0.35.0): show the next map mode in
//     the list (with the right button: the previous one); on a Mac,
//     Ctrl+click is a right click; SelectToolClicks.cs;
//   - drag from empty space or from a province that is NOT selected:
//     draw a rectangle (or, with Lasso on, a free shape); the provinces
//     inside it are selected instead. The press itself already counted
//     as a click, which the area then replaces; with Shift, the press
//     added (or took out) the province under it, and the area's
//     provinces are added too. An area selects provinces one by one;
//   - drag a province that IS selected: the whole selection moves, as one
//     undo step (TransformProvincesCommand, subset 1.5);
//   - click outside every province, or Escape: clear the selection.
// MergeSelected turns the selection into one MergeProvincesCommand: the
// first province clicked keeps its ID and name.
//
// WHY "ONLY A SELECTED PROVINCE MOVES": in step 10b the project owner
// moved a province about 200 km by accident while he meant to select it.
// Here a drag can only move what is already selected (blue outline), and
// only once the cursor has gone DragStartPixels away from where it was
// pressed: a click with a shaky hand never moves anything, and a drag
// started on an unselected province only draws a selection rectangle.
//
// The selection is kept in the tool, not in the map: selecting is not a
// change of the map, so it is not a command and is not undone. After any
// change of the map, provinces that no longer exist leave the selection.
//
// WHOLE GROUPS AND STATES: when the window shows a group level's or a
// state level's map mode, it sets GroupOf. Until 0.33 a LEFT click then
// selected the whole group; the project owner asked (December 2026) for
// the left click to always select one province and the right click to
// select the whole group or state, so GroupOf now serves right clicks.
//
// CITIES (step 10c): a click on a city's square selects the city, and an
// area selects the cities inside it too (SelectToolCities.cs). They are
// kept apart (SelectedCities) and only get values and groups; moving and
// the other province actions leave them alone.
//
// LONE LINES AND RIVERS: a click right on one selects it, an area selects
// those entirely inside it (SelectToolLines.cs). Delete erases them with
// the rest of the selection, in one undo step.
//
// The moving part (drag, outline preview, the command) is in
// SelectToolMove.cs, the clicks and areas in SelectToolArea.cs, the right
// clicks and Ctrl+clicks in SelectToolClicks.cs.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The Select (and move) tool (see the file header).</summary>
public sealed partial class SelectTool : IMapTool, IRightClickTool
{
    /// <summary>Width of the outline round selected provinces, in pixels.</summary>
    public const double SelectionPixels = 3.0;

    /// <summary>A press becomes a drag only once the cursor is this far (in pixels) from where it was pressed.</summary>
    public const double DragStartPixels = 6.0;

    private readonly MapView view;
    private readonly MapEditor editor;

    // Selected province IDs, in the order they were clicked.
    private readonly List<string> selected = new List<string>();

    // What the left button is doing now (see Gesture).
    private Gesture gesture = Gesture.None;
    private Position pressedAt;          // screen pixels
    private bool pressedWithShift;
    private string? pressedOn;           // the province under the press, or null
    private bool clickWaits;             // the press was on a selected province (or city, river, lone line): click or move?
    private string? waitingId;           // a selected city, river or lone line pressed: a click (no drag) selects it alone
    private List<string>? waitingList;   // with waitingId: selectedRivers or selectedLines, or null for a city
    private readonly List<Position> area = new List<Position>();  // the rectangle's corners or the lasso, map units

    /// <summary>Creates a selection tool for one map view and one editor.</summary>
    /// <param name="view">The view clicked in.</param>
    /// <param name="editor">The editor that receives the merge and move commands.</param>
    public SelectTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
        editor.Changed += OnMapChanged;
        editor.FeaturesChanged += OnFeaturesChanged;
    }

    // What a press is turning into.
    private enum Gesture
    {
        None,          // the button is up
        Undecided,     // pressed, not yet moved DragStartPixels
        AreaSelecting, // drawing a rectangle or lasso
        Moving,        // dragging the selection
    }

    /// <summary>False (the default): a drag draws a rectangle. True: a free lasso shape.</summary>
    public bool Lasso { get; set; }

    /// <summary>Raised when the selection changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>The selected province IDs, in the order they were clicked.</summary>
    public IReadOnlyList<string> Selected
    {
        get { return selected; }
    }

    /// <summary>True while a rectangle or lasso is being drawn.</summary>
    public bool IsAreaSelecting
    {
        get { return gesture == Gesture.AreaSelecting; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        // Ctrl+click (Cmd+click on a Mac) changes the map mode and selects
        // nothing; a Mac's Ctrl+click is a right click (SelectToolClicks.cs).
        KeyModifiers keys = view.LastPressModifiers;
        if (IsMapModeKey(keys) || IsMacRightClick(keys))
        {
            gesture = Gesture.None;
            if (IsMapModeKey(keys))
            {
                AskForMapMode(false);
            }
            else
            {
                RightClicked(screen, keys & ~KeyModifiers.Control);
            }

            return;
        }

        // From here, "extend" means Shift: the map view also counts Ctrl and
        // Cmd as "extend", but here those keys were handled just above.
        pressedAt = screen;
        pressedWithShift = extend;
        pressedOn = editor.Map.FindProvinceAt(view.Viewport.ToMap(screen));
        gesture = Gesture.Undecided;
        area.Clear();

        // A city's square lies on top of a province: the city wins. A group
        // left click on a city selects the city alone (a right click passes
        // it to GroupOf, SelectToolClicks.cs). A drag
        // that starts on a city draws a selection area.
        string? city = CityAt(screen);
        waitingId = null;
        waitingList = null;
        if (city != null)
        {
            // A press on a selected city (no Shift) may start a move of the
            // whole selection (after 0.15.0); else it is a click at once.
            clickWaits = !extend && selectedCities.Contains(city);
            if (clickWaits)
            {
                waitingId = city;
            }
            else
            {
                ClickCity(city, extend);
            }

            return;
        }

        // A river or a lone line comes next (drawn on top of provinces too),
        // but only a click right on it (LinePickPixels) picks it. Not on a
        // province already selected (without Shift): that press may start a
        // move, and a river beside the cursor must not steal it.
        bool mayMove = pressedOn != null && selected.Contains(pressedOn) && !extend;
        string? river = mayMove ? null : RiverAt(screen);
        string? loneLine = mayMove || river != null ? null : LoneLineAt(screen);
        if (river != null || loneLine != null)
        {
            // As for a city: a press on a selected river or lone line may start a move.
            List<string> list = river != null ? selectedRivers : selectedLines;
            string id = (river ?? loneLine)!;
            clickWaits = !extend && list.Contains(id);
            if (clickWaits)
            {
                waitingId = id;
                waitingList = list;
            }
            else
            {
                ClickLine(list, id, extend);
            }

            return;
        }

        // A press on a province already selected (without Shift) may start
        // a move, so the click waits for the release. Any other press is a
        // click at once (a drag that follows then draws an area instead).
        clickWaits = mayMove;
        if (!clickWaits)
        {
            Click(pressedOn, extend);
        }
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (!buttonDown || gesture == Gesture.None)
        {
            return;
        }

        if (gesture == Gesture.Undecided)
        {
            if (SegmentMath.Distance(pressedAt, screen) < DragStartPixels)
            {
                return;
            }

            // Only a press on something already selected, without Shift, moves.
            gesture = clickWaits ? Gesture.Moving : Gesture.AreaSelecting;
            if (clickWaits)
            {
                StartMove();
            }
            else
            {
                area.Add(view.Viewport.ToMap(pressedAt));
            }
        }

        if (gesture == Gesture.Moving)
        {
            DragTo(screen);
        }
        else
        {
            ExtendArea(view.Viewport.ToMap(screen));
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        Gesture was = gesture;
        gesture = Gesture.None;
        if (was == Gesture.Undecided && clickWaits)
        {
            // A click (no drag) on a selected province (or city, river, lone
            // line): it alone is selected now.
            if (waitingId != null && waitingList == null)
            {
                ClickCity(waitingId, false);
            }
            else if (waitingId != null)
            {
                ClickLine(waitingList!, waitingId, false);
            }
            else
            {
                Click(pressedOn, false);
            }
        }
        else if (was == Gesture.AreaSelecting)
        {
            ExtendArea(view.Viewport.ToMap(screen));
            SelectArea();
        }
        else if (was == Gesture.Moving)
        {
            FinishMove(screen);
        }

        area.Clear();
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        // A drag is dropped (nothing moves, nothing is selected); the
        // selection itself is kept, so switching tools and back keeps it.
        gesture = Gesture.None;
        area.Clear();
        StopMove();
        view.RedrawOverlay();
    }

    /// <summary>Stops listening to the editor (call when the tool is thrown away).</summary>
    public void Detach()
    {
        editor.Changed -= OnMapChanged;
        editor.FeaturesChanged -= OnFeaturesChanged;
    }

    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        int before = selected.Count;
        selected.RemoveAll(id => !editor.Map.HasProvince(id));
        bool linesLeft = ForgetChangedLines();
        if (selected.Count != before || linesLeft)
        {
            SelectionWasChanged();
        }
    }

    private void SelectionWasChanged()
    {
        view.RedrawOverlay();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
