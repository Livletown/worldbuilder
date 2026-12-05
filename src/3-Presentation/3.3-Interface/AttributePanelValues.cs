// AttributePanelValues.cs (subset 3.3 Interface)
//
// WHAT: the second part of the attribute panel ("partial class"): the
// provinces selected with the Select tool, their name and their values.
// One row per attribute:
//   - category: a list of its choices, "(none)" first;
//   - number and text: a box; Enter or leaving the box applies it
//     (an empty box removes the value);
//   - yes/no: "(none)", "yes", "no".
// With several provinces selected, a value picked applies to all of them
// (one undo step); a row whose provinces differ shows "(mixed)".
//
// WHY "applying": while the panel runs its own command, the change notices
// it causes are ignored, so the panel is not rebuilt under the cursor
// (for example while moving from one box to the next with Tab).

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.MapDocument;

namespace FantasyMap.Presentation.Interface;

/// <summary>The "selected provinces" part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    private readonly StackPanel selectionArea = new StackPanel { Spacing = 6 };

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

        SetAttributeValueCommand command = new SetAttributeValueCommand(attributeId, session.Selection.Selected, value);
        applying = true;
        try
        {
            return Run(command);
        }
        finally
        {
            applying = false;
        }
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

        RenameProvinceCommand command = new RenameProvinceCommand(session.Selection.Selected[0], name);
        applying = true;
        try
        {
            return session.Editor.Execute(command);
        }
        finally
        {
            applying = false;
        }
    }

    private void RefreshSelection()
    {
        selectionArea.Children.Clear();
        selectionArea.Children.Add(new TextBlock { Text = "Selected provinces", FontWeight = FontWeight.Bold });
        IReadOnlyList<string> selected = session == null ? new List<string>() : session.Selection.Selected;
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
            selectionArea.Children.Add(MakeNameRow(session.Editor.Map.GetProvince(selected[0]).Name));
        }
        else
        {
            selectionArea.Children.Add(new TextBlock { Text = selected.Count + " provinces: a value picked applies to all." });
        }

        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp)
            {
                selectionArea.Children.Add(MakeValueRow(attribute, selected));
            }
        }
    }

    private Control MakeNameRow(string name)
    {
        TextBox box = new TextBox { Text = name, PlaceholderText = "Province name" };
        ApplyOnEnterOrLeave(box, text => RenameSelected(text));
        return Labelled("Name", box);
    }

    private Control MakeValueRow(AttributeDefinition attribute, IReadOnlyList<string> selected)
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
            editor = MakeListEditor(attribute, mixed ? null : shared, mixed);
        }
        else
        {
            TextBox box = new TextBox { PlaceholderText = mixed ? "(mixed)" : "(none)" };
            if (!mixed && shared != null)
            {
                box.Text = AttributeColours.Describe(attribute, shared);
            }

            ApplyOnEnterOrLeave(box, text => ApplyTypedValue(attribute, text));
            editor = box;
        }

        return Labelled(attribute.Name.Length > 0 ? attribute.Name : "(no name)", editor);
    }

    // A category's choices or yes/no, "(none)" first.
    private Control MakeListEditor(AttributeDefinition attribute, AttributeValue? shared, bool mixed)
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
        box.SelectedIndex = mixed ? -1 : values.IndexOf(shared);
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                SetValueForSelection(attribute.Id, values[box.SelectedIndex]);
            }
        };
        return box;
    }

    private void ApplyTypedValue(AttributeDefinition attribute, string text)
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
                return;
            }

            value = AttributeValue.FromNumber(number);
        }

        SetValueForSelection(attribute.Id, value);
    }

    // Typed values are applied when Enter is pressed or the box is left,
    // and only if the text was changed (leaving an untouched box does nothing).
    private static void ApplyOnEnterOrLeave(TextBox box, Action<string> apply)
    {
        string original = box.Text ?? "";
        void ApplyIfChanged()
        {
            string now = box.Text ?? "";
            if (now != original)
            {
                original = now;
                apply(now);
            }
        }

        box.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Enter)
            {
                ApplyIfChanged();
                e.Handled = true;
            }
        };
        box.LostFocus += (sender, e) => ApplyIfChanged();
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
