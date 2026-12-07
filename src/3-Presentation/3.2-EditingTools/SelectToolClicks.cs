// SelectToolClicks.cs
//
// WHAT: the part of the Select tool ("partial class") that handles the two
// clicks added in 0.35.0, at the project owner's request:
//   - a RIGHT click selects the whole group or state under the cursor, on
//     the level the map mode shows (GroupOf, set by the window); with
//     Shift (Cmd on a Mac) it adds that group or state to the selection,
//     or takes it out when the clicked province is already selected;
//   - a Ctrl+click (Cmd+click on a Mac) asks the window for the NEXT map
//     mode in the list, a Ctrl+right click (Cmd+right click) for the
//     PREVIOUS one (MapModeAsked);
//   - on a Mac, Ctrl+click is the system's usual right click, so it does
//     what a right click does (the project owner's choice, 7 December 2026).
//     Only Shift adds to the selection there (Cmd changes the map mode).
//
// WHY THE TOOL ONLY "ASKS" FOR A MAP MODE: the map modes belong to the
// window (subset 3.3), which this subset may not use. The tool raises an
// event; the window decides which mode is next (MapModeSteps.Next).
//
// WHY A RIGHT DRAG STILL MOVES THE MAP: the map view sends only a right
// press and release that did not move (IRightClickTool, subset 3.1); a
// drag with the right button pans the map as before.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Right clicks and Ctrl+clicks of the Select tool (see the file header).</summary>
public sealed partial class SelectTool
{
    /// <summary>
    /// When set, a RIGHT click selects a whole group or state: given a
    /// province's (or city's) ID, it returns every province and city of the
    /// same group or state on the level shown (the name says "group"; since 0.35.0 it also serves states) (or that ID alone when it is in
    /// none). Null: a right click selects one province, like a left click.
    /// </summary>
    public Func<string, IReadOnlyList<string>>? GroupOf { get; set; }

    /// <summary>
    /// Raised by a Ctrl+click (the next map mode) or a Ctrl+right click (the
    /// previous one). The window changes the map mode.
    /// </summary>
    public event EventHandler<MapModeRequest>? MapModeAsked;

    /// <summary>
    /// True to use a Mac's keys: Cmd+click changes the map mode and
    /// Ctrl+click is a right click. False (Windows): Ctrl+click changes the
    /// map mode. Set from the computer the app runs on; tests may change it.
    /// </summary>
    public bool MacKeys { get; set; } = OperatingSystem.IsMacOS();

    /// <inheritdoc/>
    public void RightClicked(Position screen, KeyModifiers keys)
    {
        if (IsMapModeKey(keys))
        {
            AskForMapMode(true);
            return;
        }

        // Nothing happens in the middle of a left-button gesture (a move or
        // an area being drawn): the right click would spoil it.
        if (gesture == Gesture.Moving || gesture == Gesture.AreaSelecting)
        {
            return;
        }

        // A city's square lies on top of a province: the city wins, as for a left click.
        string? under = CityAt(screen) ?? editor.Map.FindProvinceAt(view.Viewport.ToMap(screen));
        IReadOnlyList<string>? members = under != null && GroupOf != null ? GroupOf(under) : null;
        bool extend = (keys & KeyModifiers.Shift) != 0;
        Click(under, extend, members);
        view.RedrawOverlay();
    }

    // True when the keys held ask for another map mode: Cmd on a Mac, Ctrl elsewhere.
    private bool IsMapModeKey(KeyModifiers keys)
    {
        KeyModifiers mapModeKey = MacKeys ? KeyModifiers.Meta : KeyModifiers.Control;
        return (keys & mapModeKey) != 0;
    }

    // True when a LEFT press is a Mac's Ctrl+click, which acts as a right click.
    private bool IsMacRightClick(KeyModifiers keys)
    {
        return MacKeys && (keys & KeyModifiers.Control) != 0;
    }

    // Raises MapModeAsked (where the click was does not matter).
    private void AskForMapMode(bool previous)
    {
        MapModeAsked?.Invoke(this, new MapModeRequest(previous));
    }
}

/// <summary>What a Ctrl+click asks the window for (see SelectToolClicks.cs).</summary>
/// <param name="Previous">True for the previous map mode (Ctrl+right click), false for the next one (Ctrl+click).</param>
public sealed record MapModeRequest(bool Previous);
