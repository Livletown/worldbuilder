// MainWindowLevelClicks.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): what the
// Select tool's right click and Ctrl+click do with the map modes (0.35.0):
//   - right click: the window tells the tool (SelectTool.GroupOf) what
//     "the whole thing under the cursor" is in the map mode shown: the
//     group on the level shown (a group family's mode), or the state shown
//     on the level (a States attribute's modes; MapModeSteps.StateLevelOf);
//     in any other mode, the province alone;
//   - Ctrl+click: the next map mode in the list; Ctrl+right click: the
//     previous one, going round at both ends (MapModeSteps.Next).
//
// WHY: the project owner's request (December 2026): "left click selects one
// province, right click the whole state or group, Ctrl+left click changes
// the map mode", and his answer to our question: "next map mode in the list".

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Right clicks and Ctrl+clicks of the Select tool on map modes (see the file header).</summary>
public sealed partial class MainWindow
{
    // Called when a map is opened: Ctrl+clicks of its Select tool change the map mode.
    private void ConnectLevelClicks(EditingSession opened)
    {
        CloseModeOrderWindow();  // it belonged to the previous map (MainWindowModeOrder.cs)
        opened.Selection.MapModeAsked += (sender, request) => StepMapMode(request.Previous);
    }

    /// <summary>Shows the next map mode in the list (or the previous one), as a Ctrl+click (Ctrl+right click) does.</summary>
    /// <param name="previous">True for the previous mode.</param>
    /// <returns>True when the map mode changed (false when the list has only one mode).</returns>
    public bool StepMapMode(bool previous)
    {
        int shown = MapModeList.PositionOf(modes, ShownAttributeId, ShownLevelId);
        int next = MapModeSteps.Next(modes.Count, shown, previous);
        if (next < 0)
        {
            MessageText.Text = "There is only one map mode: create an attribute to get more.";
            return false;
        }

        ShowMapModeAt(next);
        return true;
    }

    // What a right click selects in the mode shown: the whole group or
    // state on the level shown, or null (the province alone).
    private Func<string, IReadOnlyList<string>>? WholeSelector(EditingSession shown)
    {
        if (ShownAttributeId == null)
        {
            return null;
        }

        if (ShownGroupLevelId != null)
        {
            return GroupSelector(shown, ShownAttributeId, ShownGroupLevelId);  // MainWindowMapModes.cs
        }

        AttributeDefinition? attribute = shown.Editor.Attributes.Find(ShownAttributeId);
        if (attribute == null || attribute.Kind != AttributeKind.States)
        {
            return null;
        }

        return StateSelector(shown, ShownAttributeId, MapModeSteps.StateLevelOf(ShownLevelId));
    }

    // Every province and city whose state shown on the level is the same as
    // the clicked one's (the clicked one alone when it has no state).
    private static Func<string, IReadOnlyList<string>> StateSelector(EditingSession shown, string statesId, int level)
    {
        return clickedId =>
        {
            AttributeBook book = shown.Editor.Attributes;
            AttributeDefinition? states = book.Find(statesId);
            if (states == null)
            {
                return new[] { clickedId };
            }

            // The state shown for each province's own state, worked out once
            // per own state: thousands of provinces share a few hundred states.
            Dictionary<string, string?> shownFor = new Dictionary<string, string?>(StringComparer.Ordinal);
            string? clickedState = ShownStateOf(states, book, clickedId, level, shownFor);
            if (clickedState == null)
            {
                return new[] { clickedId };
            }

            List<string> all = new List<string>();
            foreach (Province province in shown.Editor.Map.Provinces)
            {
                all.Add(province.Id);
            }

            foreach (City city in shown.Editor.Features.Cities)
            {
                all.Add(city.Id);
            }

            List<string> members = new List<string>();
            foreach (string id in all)
            {
                if (ShownStateOf(states, book, id, level, shownFor) == clickedState)
                {
                    members.Add(id);
                }
            }

            return members;
        };
    }

    // The ID of the state shown on the level for a province or city, or null.
    // The answer for each own state is remembered (null for a value that
    // does not fit), so the checks run once per state, not once per province.
    private static string? ShownStateOf(AttributeDefinition states, AttributeBook book, string id, int level, Dictionary<string, string?> shownFor)
    {
        AttributeValue? value = book.ValueOf(states.Id, id);
        if (value == null || value.ChoiceId == null)
        {
            return null;
        }

        if (!shownFor.TryGetValue(value.ChoiceId, out string? stateId))
        {
            stateId = value.Fits(states) ? states.StateShownOnLevel(value.ChoiceId, level)?.Id : null;
            shownFor[value.ChoiceId] = stateId;
        }

        return stateId;
    }
}
