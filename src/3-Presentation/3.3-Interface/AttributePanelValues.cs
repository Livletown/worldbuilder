// AttributePanelValues.cs (subset 3.3 Interface)
//
// WHAT: the second part of the attribute panel ("partial class"): the
// provinces selected with the Select tool, their name and their values.
// One row per attribute:
//   - category: a list of its choices, "(none)" first;
//   - number and text: a box; Enter or leaving the box applies it
//     (an empty box removes the value; details in TypedValueBox.cs);
//   - yes/no: "(none)", "yes", "no";
//   - group family: one row per level (AttributePanelGroups.cs).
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
using FantasyMap.Model.Attributes;
using FantasyMap.Model.MapDocument;

namespace FantasyMap.Presentation.Interface;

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
        if (session == null || session.Selection.Selected.Count == 0)
        {
            return null;
        }

        return SetValueFor(new List<string>(session.Selection.Selected), attributeId, value);
    }

    /// <summary>Renames the one selected province, as one undoable command.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>What happened, or null when not exactly one province is selected.</returns>
    public CommandResult? RenameSelected(string name)
    {
        if (session == null || session.Selection.Selected.Count != 1)
        {
            return null;
        }

        return Rename(session.Selection.Selected[0], name);
    }

    private CommandResult? SetValueFor(List<string> provinceIds, string attributeId, AttributeValue? value)
    {
        applying = true;
        try
        {
            return Run(new SetAttributeValueCommand(attributeId, provinceIds, value));
        }
        finally
        {
            applying = false;
        }
    }

    private CommandResult? Rename(string provinceId, string name)
    {
        if (session == null)
        {
            return null;
        }

        applying = true;
        try
        {
            CommandResult result = session.Editor.Execute(new RenameProvinceCommand(provinceId, name));
            StatusMessage?.Invoke(this, result.WasDone
                ? "Rename province: done (Ctrl+Z to undo)."
                : "Rename province: " + result.RefusalReason);
            return result;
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
        selectionArea.Children.Add(new TextBlock { Text = "Selected provinces", FontWeight = FontWeight.Bold });

        // Only provinces that still exist (a change may have removed one).
        List<string> selected = new List<string>();
        if (session != null)
        {
            foreach (string provinceId in session.Selection.Selected)
            {
                if (session.Editor.Map.HasProvince(provinceId))
                {
                    selected.Add(provinceId);
                }
            }
        }

        if (session == null || selected.Count == 0)
        {
            selectionArea.Children.Add(new TextBlock
            {
                Text = "Pick the Select tool and click a province (Shift-click for more) to see and set its values.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
            return;
        }

        if (selected.Count == 1)
        {
            selectionArea.Children.Add(MakeNameRow(selected[0]));
        }
        else
        {
            selectionArea.Children.Add(new TextBlock { Text = selected.Count + " provinces: a value picked applies to all." });
        }

        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            if (attribute.Kind == AttributeKind.Groups)
            {
                selectionArea.Children.Add(MakeFamilyRows(attribute, selected));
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
        string name = session!.Editor.Map.GetProvince(provinceId).Name;
        TypedValueBox box = MakeTypedBox(name, "Province name", text =>
        {
            Rename(provinceId, text);
            return session?.Editor.Map.HasProvince(provinceId) == true ? session.Editor.Map.GetProvince(provinceId).Name : null;
        });
        return Labelled("Name", box.Box);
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

    // A category's choices or yes/no, "(none)" first.
    private Control MakeListEditor(AttributeDefinition attribute, List<string> selected, AttributeValue? shared, bool mixed)
    {
        List<string> names = new List<string> { "(none)" };
        List<AttributeValue?> values = new List<AttributeValue?> { null };
        if (attribute.Kind == AttributeKind.Category)
        {
            foreach (CategoryChoice choice in attribute.Choices)
            {
                names.Add(choice.Name.Length > 0 ? choice.Name : "(a choice without a name)");
                values.Add(AttributeValue.FromChoice(choice.Id));
            }
        }
        else
        {
            names.Add("yes");
            values.Add(AttributeValue.FromYesNo(true));
            names.Add("no");
            values.Add(AttributeValue.FromYesNo(false));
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

    // Applies a typed number or text; returns the text to show, or null when refused.
    private string? ApplyTypedValue(AttributeDefinition attribute, List<string> selected, string text)
    {
        AttributeValue? value = null;
        if (attribute.Kind == AttributeKind.Text)
        {
            value = text.Length > 0 ? AttributeValue.FromText(text) : null;
        }
        else if (text.Trim().Length > 0)
        {
            if (!AttributeColours.TryReadNumber(text, out double number))
            {
                StatusMessage?.Invoke(this, "'" + text + "' is not a number (write for example 12000 or 3.5).");
                return null;
            }

            value = AttributeValue.FromNumber(number);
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
