// AttributePanelValues.cs (subset 3.3 Interface)
//
// WHAT: the second part of the attribute panel ("partial class"): the
// provinces and (step 10c) cities selected with the Select tool (or a city
// picked with the City tool), their name and their values. Cities behave
// like provinces here: same rows, same commands, given the map's cities.
// One row per attribute:
//   - category: a list of its choices, "(none)" first;
//   - number and text: a box; Enter or leaving the box applies it
//     (an empty box removes the value; details in TypedValueBox.cs);
//   - yes/no: "(none)", "yes", "no";
//   - group family: one row per level (AttributePanelGroups.cs);
//   - states: a list, "States..." and "New state" (AttributePanelStates.cs).
// With several provinces selected, a value picked applies to all of them
// (one undo step); a row whose provinces differ shows "(mixed)". Under the
// rows, "Set a value over dates..." (step 10, AttributePanelSpan.cs).
//
// WHY "applying": while the panel runs its own command, the change notices
// it causes are ignored, so the panel is not rebuilt under the cursor
// (for example while moving from one box to the next with Tab).
//
// WHY EACH ROW REMEMBERS ITS PROVINCES: a row applies its value to the
// provinces that were selected when the row was made, never to a selection
// that changed in between (found by the independent review of step 7).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "selected provinces" part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    private readonly StackPanel selectionArea = new StackPanel { Spacing = 6 };

    // The boxes shown now, retired before the panel is rebuilt.
    private readonly List<TypedValueBox> typedBoxes = new List<TypedValueBox>();

    /// <summary>Gives the selected provinces one value (or none) for one attribute, as one undoable command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="value">The value, or null to remove it.</param>
    /// <returns>What happened, or null when nothing is selected.</returns>
    public CommandResult? SetValueForSelection(string attributeId, AttributeValue? value)
    {
        List<string> owners = SelectedOwners();
        return owners.Count == 0 ? null : SetValueFor(owners, attributeId, value);
    }

    /// <summary>Renames the one selected province or city, as one undoable command.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>What happened, or null when not exactly one province or city is selected.</returns>
    public CommandResult? RenameSelected(string name)
    {
        List<string> owners = SelectedOwners();
        return owners.Count == 1 ? Rename(owners[0], name) : null;
    }

    private CommandResult? SetValueFor(List<string> provinceIds, string attributeId, AttributeValue? value)
    {
        applying = true;
        try
        {
            return Run(new SetAttributeValueCommand(attributeId, provinceIds, value, session?.Editor.Features));
        }
        finally
        {
            applying = false;
        }
    }

    private void RefreshSelection()
    {
        foreach (TypedValueBox box in typedBoxes)
        {
            box.Retire();
        }

        typedBoxes.Clear();
        selectionArea.Children.Clear();
        selectionArea.Children.Add(new TextBlock { Text = "Selected provinces and cities", FontWeight = FontWeight.Bold });

        // Only provinces and cities that still exist (a change may have removed one).
        List<string> selected = SelectedOwners();
        if (session == null || selected.Count == 0)
        {
            selectionArea.Children.Add(new TextBlock
            {
                Text = ShowsValuesToRead
                    ? "Click a province or a city (Shift-click for more) to see its values."
                    : "Pick the Select tool and click a province or a city (Shift-click for more) to see and set its values.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
            return;
        }

        if (ShowsValuesToRead)
        {
            ShowSelectionToRead(selected);  // view mode: lines to read (AttributePanelReading.cs)
            return;
        }

        if (selected.Count == 1)
        {
            selectionArea.Children.Add(MakeNameRow(selected[0]));
        }
        else
        {
            selectionArea.Children.Add(new TextBlock { Text = DescribeCount(selected) + ": a value picked applies to all." });
        }

        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            if (attribute.Hidden && !session.ShowHidden)
            {
                continue;  // format 1.11: a hidden attribute has no value rows (View > Show hidden)
            }

            if (attribute.Kind == AttributeKind.Groups)
            {
                selectionArea.Children.Add(MakeFamilyRows(attribute, selected));
            }
            else if (attribute.Kind == AttributeKind.States)
            {
                selectionArea.Children.Add(MakeStatesRows(attribute, selected));  // AttributePanelStates.cs
            }
            else if (attribute.Kind != AttributeKind.FromNewerApp)
            {
                selectionArea.Children.Add(MakeValueRow(attribute, selected));
            }
        }

        selectionArea.Children.Add(MakeSpanArea(selected));
        if (selected.Count == 1)
        {
            selectionArea.Children.Add(MakeHistoryArea(selected[0]));
        }
    }

    private Control MakeNameRow(string provinceId)
    {
        string name = NameOf(provinceId) ?? "";
        TypedValueBox box = MakeTypedBox(name, "Name", text =>
        {
            Rename(provinceId, text);
            return NameOf(provinceId);
        });
        if (session == null)
        {
            return Labelled("Name", box.Box);
        }

        // Generate (format 1.17): a name from the province's list, saved at once (one undo step).
        EditingSession shown = session;
        Button generate = NameGeneration.MakeButton(
            () => box.Box.Text ?? "",
            avoid => NameGeneration.ForProvince(shown, provinceId, avoid),
            box.Apply,
            message => StatusMessage?.Invoke(this, message));
        generate.Margin = new Avalonia.Thickness(4, 0, 0, 0);
        DockPanel row = new DockPanel();
        DockPanel.SetDock(generate, Dock.Right);
        row.Children.Add(generate);
        row.Children.Add(box.Box);
        return Labelled("Name", NameGeneration.WithChooser(shown.Names, row));
    }

    private Control MakeValueRow(AttributeDefinition attribute, List<string> selected)
    {
        // The value shared by all selected provinces, or "mixed".
        AttributeBook book = session!.Editor.Attributes;
        AttributeValue? shared = book.ValueOf(attribute.Id, selected[0]);
        bool mixed = false;
        foreach (string provinceId in selected)
        {
            if (!Equals(book.ValueOf(attribute.Id, provinceId), shared))
            {
                mixed = true;
            }
        }

        Control editor;
        if (attribute.Kind == AttributeKind.Category || attribute.Kind == AttributeKind.YesNo)
        {
            editor = MakeListEditor(attribute, selected, mixed ? null : shared, mixed);
        }
        else
        {
            string text = !mixed && shared != null ? AttributeColours.Describe(attribute, shared) : "";
            editor = MakeTypedBox(text, mixed ? "(mixed)" : "(none)", typed => ApplyTypedValue(attribute, selected, typed)).Box;
        }

        return Labelled(attribute.Name.Length > 0 ? attribute.Name : "(no name)", editor);
    }

    private TypedValueBox MakeTypedBox(string text, string placeholder, Func<string, string?> apply, bool enterOnly = false)
    {
        TypedValueBox box = new TypedValueBox(text, placeholder, apply, undo =>
        {
            if (undo)
            {
                session?.Undo();
            }
            else
            {
                session?.Redo();
            }
        }, enterOnly);
        typedBoxes.Add(box);
        return box;
    }

    // A category's choices or yes/no, "(none)" first (ValueChoices.cs).
    private Control MakeListEditor(AttributeDefinition attribute, List<string> selected, AttributeValue? shared, bool mixed)
    {
        List<string> names = new List<string>();
        List<AttributeValue?> values = new List<AttributeValue?>();
        foreach (KeyValuePair<string, AttributeValue?> entry in ValueChoices.PickedValues(attribute))
        {
            names.Add(entry.Key);
            values.Add(entry.Value);
        }

        ComboBox box = new ComboBox { ItemsSource = names, MinWidth = 150, PlaceholderText = "(mixed)" };

        // Set before the handler is attached, so filling the list runs no command.
        box.SelectedIndex = mixed ? -1 : values.IndexOf(shared);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                SetValueFor(selected, attribute.Id, values[box.SelectedIndex]);
            }
        };
        return box;
    }

    // Applies a typed number or text (read by ValueChoices.cs); returns the
    // text to show, or null when refused.
    private string? ApplyTypedValue(AttributeDefinition attribute, List<string> selected, string text)
    {
        string? problem = ValueChoices.ReadTyped(attribute, text, out AttributeValue? value);
        if (problem != null)
        {
            StatusMessage?.Invoke(this, problem);
            return null;
        }

        SetValueFor(selected, attribute.Id, value);
        return value == null ? "" : AttributeColours.Describe(attribute, value);
    }

    private static Control Labelled(string label, Control editor)
    {
        StackPanel row = new StackPanel { Spacing = 2 };
        row.Children.Add(new TextBlock { Text = label, Opacity = 0.8 });
        editor.HorizontalAlignment = HorizontalAlignment.Stretch;
        row.Children.Add(editor);
        return row;
    }
}
