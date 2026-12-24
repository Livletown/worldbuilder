// AttributePanelReading.cs (subset 3.3 Interface)
//
// WHAT: another part of the attribute panel ("partial class"): how the
// panel looks while the map is in view mode (0.48.1). The list of
// attributes and its New / Edit / Delete buttons are hidden, and the
// selected provinces and cities are shown as plain lines to read:
// "Culture: Breton", one line per level of a group family, the state with
// its place ("Dijon, a substate of Burgundy"), its flag and the holders of
// its functions (a click on a holder still opens the family tree), and
// the province's dated changes. "Set a value over dates..." is left out.
//
// WHY PLAIN LINES: in view mode nothing can be changed, so lists and boxes
// to pick values would only invite clicks that are refused. The project
// owner asked for the tools and the usual interface not to show in view
// mode (24 December 2026).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The attribute panel in view mode (see the file header).</summary>
public sealed partial class AttributePanel
{
    /// <summary>True when the panel shows values to read only (the map is in view mode).</summary>
    public bool ShowsValuesToRead
    {
        get { return session != null && session.Editor.ViewMode; }
    }

    // Hides the editing part (the attribute list and its buttons) in view
    // mode, shows it otherwise.
    private void ShowEditingPart()
    {
        bool editing = !ShowsValuesToRead;
        foreach (Control control in editingPart)
        {
            control.IsVisible = editing;
        }
    }

    // The selection as lines to read (view mode). "selected" holds at least one ID.
    private void ShowSelectionToRead(List<string> selected)
    {
        if (selected.Count == 1)
        {
            string name = NameOf(selected[0]) ?? "";
            selectionArea.Children.Add(new TextBlock
            {
                Text = name.Length > 0 ? name : "(no name)",
                FontSize = 16,
                FontWeight = FontWeight.SemiBold,
                TextWrapping = TextWrapping.Wrap,
            });
        }
        else
        {
            selectionArea.Children.Add(new TextBlock { Text = DescribeCount(selected) });
        }

        foreach (AttributeDefinition attribute in session!.Editor.Attributes.Attributes)
        {
            if (attribute.Hidden && !session.ShowHidden)
            {
                continue;  // a hidden attribute has no lines (View > Show hidden)
            }

            if (attribute.Kind == AttributeKind.Groups)
            {
                selectionArea.Children.Add(MakeTitle(attribute));
                for (int i = attribute.Levels.Count - 1; i >= 0; i--)  // the largest level first
                {
                    GroupLevel level = attribute.Levels[i];
                    string levelName = level.Name.Length > 0 ? level.Name : "(level without a name)";
                    selectionArea.Children.Add(MakeLine(levelName + ": " + SharedWords(attribute, selected, level.Id)));
                }
            }
            else if (attribute.Kind == AttributeKind.States)
            {
                selectionArea.Children.Add(MakeStateLines(attribute, selected));
            }
            else if (attribute.Kind != AttributeKind.FromNewerApp)
            {
                string attributeName = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
                selectionArea.Children.Add(MakeLine(attributeName + ": " + SharedWords(attribute, selected, null)));
            }
        }

        if (selected.Count == 1)
        {
            selectionArea.Children.Add(MakeHistoryArea(selected[0]));  // AttributePanelHistory.cs (only text)
        }
    }

    // A States attribute: its name, the state, where it lies, its flag and
    // the holders of its functions (the same lines as when editing).
    private Control MakeStateLines(AttributeDefinition attribute, List<string> selected)
    {
        StackPanel lines = new StackPanel { Spacing = 2 };
        lines.Children.Add(MakeTitle(attribute));
        string? shared = SharedStateOf(attribute, selected, out bool mixed);  // AttributePanelStates.cs
        if (mixed)
        {
            lines.Children.Add(MakeLine("(mixed)"));
        }
        else if (shared == null)
        {
            lines.Children.Add(MakeLine("(none)"));
        }
        else
        {
            lines.Children.Add(MakePlaceLine(attribute, shared));
            lines.Children.Add(MakeHolderLines(attribute, shared));  // AttributePanelFunctions.cs
        }

        return lines;
    }

    // The value of the selected provinces in words, or "(mixed)" when they
    // differ. levelId: the level of a group family, null otherwise.
    private string SharedWords(AttributeDefinition attribute, List<string> selected, string? levelId)
    {
        AttributeBook book = session!.Editor.Attributes;
        string first = AttributeColours.Describe(attribute, book.ValueOf(attribute.Id, selected[0]), levelId);
        foreach (string id in selected)
        {
            if (AttributeColours.Describe(attribute, book.ValueOf(attribute.Id, id), levelId) != first)
            {
                return "(mixed)";
            }
        }

        return first;
    }

    private static TextBlock MakeTitle(AttributeDefinition attribute)
    {
        return new TextBlock { Text = attribute.Name.Length > 0 ? attribute.Name : "(no name)", FontWeight = FontWeight.SemiBold };
    }

    private static TextBlock MakeLine(string text)
    {
        return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
    }
}
