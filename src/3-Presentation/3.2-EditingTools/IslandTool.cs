// IslandTool.cs
//
// WHAT: the Island tool (step 13): add a natural-looking island, or a
// group of islands, in empty sea.
//   - Press where the island's centre should be and drag outwards: the
//     drag's length is the island's size, its direction the direction of
//     the stretch (like drawing an ellipse in Inkscape). A click without
//     a drag moves the centre and keeps the last size.
//   - While dragging, a quick preview shows the plain outlines; on release,
//     the coasts are shown as they will look (style applied), and islands
//     that would touch existing borders are left out.
//   - Shift + drag (or Shift-click): ANOTHER island (or group) somewhere
//     else, the ones placed before stay in the preview (after 0.15.0, the
//     project owner's request "more than one island at a time"). Ctrl+Z
//     takes back the last one placed (IUndoesOwnSteps); Escape drops all.
//   - "Re-roll" makes a new random draw of the last one placed; "Apply"
//     adds all the islands, as ONE undo step (AddIslandsCommand, 1.7).
//
// The preview of a coast is the style's line for that island's random
// draw; near other borders the command may calm it down (as the pen
// does), so the added coast can then be a little smoother than previewed.
//
// WHY A PREVIEW: as with the split tool, the owner wants to see a random
// result and re-roll it before the map changes. Planning (IslandPlanner,
// 1.7) only reads the map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Adds islands with a preview (see the file header).</summary>
public sealed partial class IslandTool : IMapTool, IUndoesOwnSteps
{
    // A press that moves less than this many pixels is a click, not a drag.
    private const double DragPixels = 4;

    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly List<List<Position>> previewCoasts = new List<List<Position>>();
    // Islands (or groups) placed before the last one (Shift): their centre
    // and settings, planned again with the map whenever the preview is.
    private readonly List<(Position Centre, IslandSettings Settings)> earlier = new List<(Position Centre, IslandSettings Settings)>();
    private readonly List<IslandPlan> earlierPlans = new List<IslandPlan>();
    private IslandSettings settings = new IslandSettings();
    private Position? centre;
    private Position pressedScreen;
    private bool dragging;

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that receives the command.</param>
    public IslandTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised when the plan changed (the window refreshes its controls).</summary>
    public event EventHandler? Changed;

    /// <summary>The current plan (shown as the preview), or null before the first click.</summary>
    public IslandPlan? Plan { get; private set; }

    /// <summary>
    /// The settings. Setting them keeps the size, direction and random draw
    /// chosen on the map (those come from the mouse and Re-roll); call
    /// <see cref="Replan()"/> afterwards to update the preview.
    /// </summary>
    public IslandSettings Settings
    {
        get { return settings; }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            settings = value with { Radius = settings.Radius, Direction = settings.Direction, Seed = settings.Seed };
        }
    }

    /// <summary>Makes a new random draw and plans again ("Re-roll").</summary>
    public void Reroll()
    {
        settings = settings with { Seed = unchecked(settings.Seed + 1) };
        Replan();
    }

    /// <summary>Plans again with the current settings and redraws the preview.</summary>
    public void Replan()
    {
        MakePreview(false);
    }

    // Plans again. "quick" (while dragging): the outlines are planned on an
    // empty map and shown without style, which is fast enough for every
    // mouse move; the full plan comes when the button is released.
    private void MakePreview(bool quick)
    {
        Plan = null;
        previewCoasts.Clear();
        earlierPlans.Clear();
        if (centre != null)
        {
            try
            {
                foreach ((Position Centre, IslandSettings Settings) group in earlier)
                {
                    // Earlier islands are always planned with the map (not "quick").
                    earlierPlans.Add(PlanAndPreview(group.Centre, group.Settings, false));
                }

                IslandPlan plan = PlanAndPreview(centre.Value, settings, quick);
                Plan = quick ? null : plan;  // never Apply a plan made without the map
            }
            catch (ArgumentException problem)
            {
                StatusMessage?.Invoke(this, "Cannot plan islands: " + problem.Message);
            }
        }

        view.RedrawOverlay();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Plans one group and adds its coasts to the preview. "quick" (while
    // dragging): planned on an empty map and shown without style, which is
    // fast enough for every mouse move.
    private IslandPlan PlanAndPreview(Position where, IslandSettings used, bool quick)
    {
        ProvinceMap map = quick ? new ProvinceMap() : editor.Map;
        IslandPlan plan = IslandPlanner.Plan(map, where, used, ToolSettings.SnapPixels / view.Viewport.Scale);
        for (int i = 0; i < plan.Outlines.Count; i++)
        {
            previewCoasts.Add(used.CoastStyle == null || quick
                ? new List<Position>(plan.Outlines[i])
                : used.CoastStyle.Generate(plan.Outlines[i], used.Roughness, plan.CoastSeed(i)));
        }

        return plan;
    }

    /// <summary>Adds the previewed islands, in one undo step.</summary>
    /// <returns>True when at least one island was added.</returns>
    public bool Apply()
    {
        if (Plan == null)
        {
            StatusMessage?.Invoke(this, "Island: drag on the map from the island's centre outwards first.");
            return false;
        }

        // The preview is dropped BEFORE the command runs: the map's change
        // notice would otherwise plan again over the new coasts (OnMapChanged).
        List<IslandPlan> plans = new List<IslandPlan>(earlierPlans) { Plan };
        Position? oldCentre = centre;
        centre = null;
        AddIslandsCommand command = new AddIslandsCommand(plans);
        CommandResult result = editor.Execute(command);
        if (!result.WasDone)
        {
            centre = oldCentre;
            Replan();
            StatusMessage?.Invoke(this, "Islands not added: " + result.RefusalReason);
            return false;
        }

        int islands = 0;
        foreach (IslandPlan one in plans)
        {
            islands += one.Outlines.Count;
        }

        islands -= command.LeftOut;
        string unsplit = command.UnsplitIslands == 0 ? string.Empty : " " + command.UnsplitIslands + " island(s) were too small for their provinces and stayed whole.";
        string leftOut = command.LeftOut == 0 ? string.Empty : " " + command.LeftOut + " island(s) touched another one and were left out.";
        StatusMessage?.Invoke(this, "Added " + islands + " island(s), " + command.MadeProvinceIds.Count + " province(s)." + unsplit + leftOut + " Undo takes it back.");
        Cancel();
        return true;
    }

    /// <summary>
    /// Called after every change of the map (an undo, another tool): a
    /// preview being shown is planned again, as the free sea may have changed.
    /// </summary>
    public void OnMapChanged()
    {
        if (centre != null)
        {
            Replan();
        }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        // Shift: the island shown so far stays, and another one is placed.
        if (extend && centre != null)
        {
            earlier.Add((centre.Value, settings));
            settings = settings with { Seed = unchecked(settings.Seed + 7) };
            StatusMessage?.Invoke(this, (earlier.Count + 1) + " islands or groups placed. Apply adds them all; Ctrl+Z takes back the last one.");
        }

        centre = view.Viewport.ToMap(screen);
        pressedScreen = screen;
        dragging = true;
        MakePreview(true);
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (!dragging || !buttonDown || centre == null)
        {
            return;
        }

        double pixels = SegmentMath.Distance(pressedScreen, screen);
        if (pixels < DragPixels)
        {
            return;
        }

        // The drag sets the size and the direction of the stretch.
        Position where = view.Viewport.ToMap(screen);
        double dx = where.X - centre.Value.X;
        double dy = where.Y - centre.Value.Y;
        double degrees = Math.Atan2(dy, dx) * 180 / Math.PI;
        if (degrees < 0)
        {
            degrees += 180;
        }

        settings = settings with
        {
            Radius = SegmentMath.Distance(centre.Value, where),
            Direction = Math.Clamp(degrees, 0, 180),
        };
        MakePreview(true);
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (dragging)
        {
            dragging = false;
            Replan();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        centre = null;
        earlier.Clear();
        dragging = false;
        Replan();
    }
}
