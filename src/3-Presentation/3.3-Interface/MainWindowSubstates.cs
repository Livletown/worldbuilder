// MainWindowSubstates.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the names
// of SUBSTATES on the map (0.50.0, format 1.28; the project owner's request
// of 24 December 2026). View > "Substates" holds
//   - "Show substate names" (Shift+K): the vassals and other lower states
//     inside each coloured area are named, while the provinces keep the
//     colour of the state above them;
//   - "Next level down" or "Lowest states": which lower states;
//   - one tick per state attribute, written under each name.
// It works on every map mode of a States attribute; the other map modes
// have no substates and stay as they are.
//
// WHERE THE CHOICES ARE KEPT: in the map's look (MapLook.Substates), saved
// with the map. In VIEW MODE they are locked like the rest of the look (the
// project owner's choice, 25 December 2026): readers see what he chose, the
// menu is hidden (HideEditingParts, MainWindowViewMode.cs) and the map
// editor refuses Shift+K.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Labels;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The names of substates in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // What the painter's substates were made for: they are made again only
    // when one of these changes, so names are not placed again for nothing.
    private (EditingSession? Session, string? AttributeId, string? ModeKey, SubstateLook? Choices) substatesMadeFor;

    /// <summary>Changes how substates are written (what the menu and Shift+K do).</summary>
    /// <param name="choices">The new choices: saved in the map's look (refused in view mode).</param>
    public void SetSubstates(SubstateLook choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        if (session == null)
        {
            return;
        }

        SetLook(session.Editor.Look with { Substates = choices });  // comes back through ShowLook
        if (!InViewMode && choices.Shown && MapArea.Painter.Substates == null)
        {
            MessageText.Text = "Substates are named on the map modes of a States attribute, such as \"top states\".";
        }
    }

    // Changes the open map's present choices. Example: ChangeSubstates(now => now with { Shown = true }).
    private void ChangeSubstates(Func<SubstateLook, SubstateLook> change)
    {
        if (session != null)
        {
            SetSubstates(change(session.Editor.Look.Substates));
        }
    }

    // Gives the painter the substates to name on the shown map mode, ticks the menu, and redraws.
    private void ApplySubstates()
    {
        SubstateLook choices = session?.Editor.Look.Substates ?? SubstateLook.Default;
        AttributeDefinition? shown = session == null || ShownAttributeId == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        bool wanted = choices.Shown && shown != null && shown.Kind == AttributeKind.States && ShownModeKey != null;
        (EditingSession? Session, string? AttributeId, string? ModeKey, SubstateLook? Choices) made =
            wanted ? (session, ShownAttributeId, ShownModeKey, choices) : (null, null, null, null);
        if (made != substatesMadeFor)
        {
            substatesMadeFor = made;
            EditingSession? from = session;
            MapArea.Painter.Substates = wanted
                ? new SubstateNaming(() => from!.Editor.Attributes, () => from!.Editor.Characters,
                    () => CharactersWindow.ShownNumber(from!.Editor), ShownAttributeId!, ShownModeKey!, choices)
                : null;
        }

        FillSubstatesMenu(choices);
        MapArea.RedrawMap();
    }

    // The ticks of the three fixed lines, and one line per state attribute
    // (made again each time: attributes come, go and change names).
    private void FillSubstatesMenu(SubstateLook choices)
    {
        SubstatesShownCheck.IsChecked = choices.Shown;
        SubstatesNextCheck.IsChecked = choices.Depth == SubstateDepth.NextLevel;
        SubstatesLowestCheck.IsChecked = choices.Depth == SubstateDepth.Lowest;
        while (SubstatesMenuItem.Items.Count > SubstatesFixedItems)
        {
            SubstatesMenuItem.Items.RemoveAt(SubstatesMenuItem.Items.Count - 1);
        }

        if (session == null)
        {
            return;
        }

        List<Control> lines = new List<Control>();
        foreach (AttributeDefinition attribute in session.Editor.Characters.StateAttributes)
        {
            bool canBeShown = attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || session.ShowHidden);
            if (canBeShown || choices.Writes(attribute.Id))
            {
                lines.Add(AttributeLine(attribute, choices.Writes(attribute.Id)));
            }
        }

        if (lines.Count > 0)
        {
            SubstatesMenuItem.Items.Add(new Separator());
            foreach (Control line in lines)
            {
                SubstatesMenuItem.Items.Add(line);
            }
        }
    }

    // How many lines of the menu are written in MainWindow.axaml (the rest are state attributes).
    private const int SubstatesFixedItems = 4;

    private MenuItem AttributeLine(AttributeDefinition attribute, bool ticked)
    {
        // A text block, not a plain text: in a plain text menu header, "_" would mark a shortcut letter.
        MenuItem line = new MenuItem
        {
            Header = new TextBlock { Text = "Write " + (attribute.Name.Length > 0 ? attribute.Name : "(no name)") },
            Icon = new CheckBox { IsChecked = ticked, IsHitTestVisible = false },
        };
        string id = attribute.Id;
        line.Click += (sender, e) => ChangeSubstates(now => now.WithAttribute(id, !now.Writes(id)));
        return line;
    }

    private void OnSubstatesShownClick(object? sender, RoutedEventArgs e)
    {
        ChangeSubstates(now => now with { Shown = !now.Shown });
    }

    private void OnSubstatesNextClick(object? sender, RoutedEventArgs e)
    {
        ChangeSubstates(now => now with { Depth = SubstateDepth.NextLevel });
    }

    private void OnSubstatesLowestClick(object? sender, RoutedEventArgs e)
    {
        ChangeSubstates(now => now with { Depth = SubstateDepth.Lowest });
    }

    // Shift+K shows or hides the substates' names (K alone: the names of the map mode, MainWindowLook.cs).
    private bool TrySubstatesKey(KeyEventArgs e)
    {
        if (e.Key != Key.K || e.KeyModifiers != KeyModifiers.Shift || session == null)
        {
            return false;
        }

        ChangeSubstates(now => now with { Shown = !now.Shown });
        return true;
    }
}
