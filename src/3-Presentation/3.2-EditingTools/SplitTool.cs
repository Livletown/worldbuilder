// SplitTool.cs
//
// WHAT: the Split tool (step 10d): split one province into several.
//   - Click a province: it is the one to split, and a preview of the new
//     borders appears at once (the window's Split row holds the settings).
//   - Click inside it: pin a centre there (pinned centres count in the
//     number of provinces, spec 2.2). Click a pin to select it (the window
//     then lets you give its province its own border style); Shift-click
//     a pin to remove it. Click another province to split that one instead.
//   - "Re-roll" makes a new random draw; "Apply" splits the province, as
//     ONE undo step (SplitProvinceCommand, subset 1.6).
//
// WHY A PREVIEW: the project owner wants to see the result and re-roll
// before anything changes (spec 5.2). The plan (SplitPlanner, 1.6) changes
// nothing on the map; only Apply does.
//
// Drawing the preview is in SplitToolPaint.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Splits a province into several, with a preview (see the file header).</summary>
public sealed partial class SplitTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly List<PinnedCentre> pins = new List<PinnedCentre>();
    private SplitSettings settings = new SplitSettings();
    private bool applying;

    // The preview: the planned lines as they will look (styles applied).
    private readonly List<List<Position>> previewLines = new List<List<Position>>();

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The editor that receives the command.</param>
    public SplitTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised when the province, the pins, the selected pin or the plan changed (the window refreshes its row).</summary>
    public event EventHandler? Changed;

    /// <summary>The province to split, or null when none is chosen yet.</summary>
    public string? ProvinceId { get; private set; }

    /// <summary>The current plan (shown as the preview), or null.</summary>
    public SplitPlan? Plan { get; private set; }

    /// <summary>The pinned centres, in the order they were pinned.</summary>
    public IReadOnlyList<PinnedCentre> Pins
    {
        get { return pins; }
    }

    /// <summary>The selected pin's index in <see cref="Pins"/>, or -1.</summary>
    public int SelectedPin { get; private set; } = -1;

    /// <summary>
    /// The settings (count, method, shape, style...). The pins and the seed are
    /// kept by the tool: setting this keeps the current pins and draw. Call
    /// <see cref="Replan"/> afterwards to update the preview.
    /// </summary>
    public SplitSettings Settings
    {
        get { return settings with { Pins = new List<PinnedCentre>(pins) }; }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            settings = value with { Seed = settings.Seed };
        }
    }

    /// <summary>Chooses the province to split (its pins are cleared) and plans it.</summary>
    /// <param name="provinceId">An existing province, or null to choose none.</param>
    public void Start(string? provinceId)
    {
        ProvinceId = provinceId != null && editor.Map.HasProvince(provinceId) ? provinceId : null;
        pins.Clear();
        SelectedPin = -1;
        Replan();
    }

    /// <summary>Makes a new random draw and plans again ("Re-roll").</summary>
    public void Reroll()
    {
        settings = settings with { Seed = unchecked(settings.Seed + 1) };
        Replan();
    }

    /// <summary>Gives the selected pin's province its own border style.</summary>
    /// <param name="style">The style, or null for the style of all new borders.</param>
    public void SetSelectedPinStyle(TerrainStyle? style)
    {
        if (SelectedPin < 0 || ReferenceEquals(pins[SelectedPin].OwnStyle, style))
        {
            return;
        }

        pins[SelectedPin] = new PinnedCentre(pins[SelectedPin].Where, style);
        Replan();
    }

    /// <summary>Plans the split again with the current settings and pins, and redraws the preview.</summary>
    public void Replan()
    {
        Plan = null;
        previewLines.Clear();
        if (ProvinceId != null && !editor.Map.HasProvince(ProvinceId))
        {
            ProvinceId = null;
            pins.Clear();
            SelectedPin = -1;
        }

        if (ProvinceId != null)
        {
            try
            {
                Plan = SplitPlanner.Plan(editor.Map, ProvinceId, RiverLines(), Settings);
                foreach (PlannedLine line in Plan.Lines)
                {
                    previewLines.Add(line.Generate(Plan.Roughness));
                }
            }
            catch (ArgumentException problem)
            {
                StatusMessage?.Invoke(this, "Cannot split: " + problem.Message);
            }
        }

        view.RedrawOverlay();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Splits the province as previewed, in one undo step.</summary>
    /// <returns>True when the province was split.</returns>
    public bool Apply()
    {
        if (Plan == null)
        {
            StatusMessage?.Invoke(this, "Split: click a province first.");
            return false;
        }

        string oldName = editor.Map.GetProvince(Plan.ProvinceId).Name;
        SplitProvinceCommand command = new SplitProvinceCommand(Plan);
        CommandResult result;
        applying = true;
        try
        {
            result = editor.Execute(command);
        }
        finally
        {
            applying = false;
        }

        if (!result.WasDone)
        {
            StatusMessage?.Invoke(this, "Split refused: " + result.RefusalReason);
            Replan();
            return false;
        }

        string skipped = command.SkippedLines == 0 ? string.Empty : " (" + command.SkippedLines + " border pieces could not be drawn)";
        StatusMessage?.Invoke(this, "Split " + oldName + " into " + CountWords.Of(command.MadeProvinceIds.Count, "province") + skipped + ". Undo takes it back.");
        Start(null);
        return true;
    }

    /// <summary>
    /// Called after every change of the map (an undo, another tool): the
    /// preview is planned again, as the province may have changed.
    /// </summary>
    public void OnMapChanged()
    {
        if (!applying && ProvinceId != null)
        {
            Replan();
        }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        Position where = view.Viewport.ToMap(screen);
        int pin = PinNear(screen);
        if (pin >= 0)
        {
            if (extend)
            {
                pins.RemoveAt(pin);
                SelectedPin = -1;
                Replan();
            }
            else
            {
                SelectedPin = pin;
                view.RedrawOverlay();
                Changed?.Invoke(this, EventArgs.Empty);
            }

            return;
        }

        string? clicked = editor.Map.FindProvinceAt(where);
        if (clicked == null)
        {
            return;
        }

        if (clicked != ProvinceId)
        {
            Start(clicked);
            return;
        }

        if (settings.Method != SplitMethod.GrowFromCentres)
        {
            StatusMessage?.Invoke(this, "Cuts ignore pinned centres: choose \"Natural\" to pin them.");
        }

        pins.Add(new PinnedCentre(where, null));
        SelectedPin = pins.Count - 1;
        Replan();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        // Nothing follows the cursor: clicks do everything.
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        // Clicks are handled when the button is pressed.
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        if (ProvinceId != null)
        {
            Start(null);
        }
    }

    // The pin within the pick distance of a screen position, or -1 (the last pinned wins a tie).
    private int PinNear(Position screen)
    {
        for (int i = pins.Count - 1; i >= 0; i--)
        {
            if (SegmentMath.Distance(view.Viewport.ToScreen(pins[i].Where), screen) <= ToolSettings.PickFeaturePixels)
            {
                return i;
            }
        }

        return -1;
    }

    // The map's river lines: they act as borders (spec 4.6).
    private List<IReadOnlyList<Position>> RiverLines()
    {
        List<IReadOnlyList<Position>> lines = new List<IReadOnlyList<Position>>();
        foreach (River river in editor.Features.Rivers)
        {
            lines.Add(river.Line);
        }

        return lines;
    }
}
