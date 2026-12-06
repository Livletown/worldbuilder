// MainWindowPaint.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the Paint
// row, where the user chooses the value the Paint tool paints (step 10c).
// The tool always paints the attribute whose map mode is shown, so the
// row follows the map mode:
//   - plain provinces: nothing to paint (the row says so);
//   - a category or yes/no attribute: a list of its values, "(none)" first;
//   - a group family's level: the groups of that level, "(none)" first;
//   - a number or text attribute: a box to type the value in (empty: none).
// Shift-click with the Paint tool picks a province's value up; the row
// then shows it.
//
// WHY PAINT THE MAP MODE SHOWN: the user sees the colours change under the
// brush, and never paints an attribute that is not on screen.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Paint row of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The values in the list, in the same order as its items.
    private List<AttributeValue?> paintValues = new List<AttributeValue?>();
    private bool fillingPaint;
    private bool paintConnected;

    // Connects the row to a new session's Paint tool (called for every map opened).
    private void ConnectPaint(MapEditor editor)
    {
        if (!paintConnected)
        {
            paintConnected = true;
            PaintValueBox.SelectionChanged += (sender, e) => OnPaintValuePicked();
            PaintTextBox.TextChanged += (sender, e) => OnPaintTextChanged();
        }

        if (session != null)
        {
            session.Painter.ValuePicked += (sender, e) => ShowPaintValue();
        }

        RefreshPaintRow();
    }

    // Fills the row for the map mode shown (called whenever it changes).
    private void RefreshPaintRow()
    {
        if (session == null)
        {
            return;
        }

        PaintTool painter = session.Painter;
        AttributeDefinition? attribute = ShownAttributeId == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        // Another attribute (or level): the value must be chosen again. An
        // attribute made by a newer app version cannot be painted at all.
        bool same = painter.AttributeId == attribute?.Id && painter.GroupLevelId == ShownLevelId;
        bool paintable = attribute != null && attribute.Kind != AttributeKind.FromNewerApp;
        painter.Value = same ? painter.Value : null;
        painter.ValueChosen = same && painter.ValueChosen;
        painter.AttributeId = paintable ? attribute!.Id : null;
        painter.GroupLevelId = ShownLevelId;
        fillingPaint = true;
        paintValues = new List<AttributeValue?>();
        List<string> names = new List<string>();
        bool typed = attribute != null && (attribute.Kind == AttributeKind.Number || attribute.Kind == AttributeKind.Text);
        if (attribute != null && ShownLevelId != null)
        {
            AddGroupValues(attribute, ShownLevelId, names);
        }
        else if (attribute != null && ValueChoices.IsPicked(attribute))
        {
            foreach (KeyValuePair<string, AttributeValue?> pair in ValueChoices.PickedValues(attribute))
            {
                names.Add(pair.Key);
                paintValues.Add(pair.Value);
            }
        }

        PaintValueBox.ItemsSource = names;
        // With no attribute shown, only the hint (0.17.1: an empty list
        // looked like "nothing can be painted", the project owner's report).
        PaintValueBox.IsVisible = !typed && attribute != null;
        PaintValueBox.IsEnabled = names.Count > 0;
        PaintTextBox.IsVisible = typed;
        PaintHint.Text = attribute == null
            ? "Select a map mode"
            : (attribute.Kind == AttributeKind.FromNewerApp ? "Made by a newer version of the app: cannot be painted here." : "");
        PaintHint.IsVisible = PaintHint.Text.Length > 0;
        ToolTip.SetTip(PaintHint, attribute == null
            ? "Paint paints the map mode shown: pick an attribute or a group level in the Map mode list (or keys 1-9)."
            : null);
        fillingPaint = false;
        ShowPaintValue();
    }

    // A group level: "(none)" (takes the provinces out of their group at
    // that level), then the groups of that level, in the family's order.
    private void AddGroupValues(AttributeDefinition family, string levelId, List<string> names)
    {
        names.Add("(none)");
        paintValues.Add(null);
        foreach (ProvinceGroup group in family.Groups)
        {
            if (group.LevelId == levelId)
            {
                names.Add(group.Name.Length > 0 ? group.Name : "(a group without a name)");
                paintValues.Add(AttributeValue.FromGroup(group.Id));
            }
        }
    }

    // Shows the painter's value in the list or the box.
    private void ShowPaintValue()
    {
        if (session == null)
        {
            return;
        }

        fillingPaint = true;
        AttributeValue? value = session.Painter.Value;
        int index = session.Painter.ValueChosen ? paintValues.FindIndex(candidate => Equals(candidate, value)) : -1;
        PaintValueBox.SelectedIndex = index;
        if (PaintTextBox.IsVisible)
        {
            PaintTextBox.Text = value == null || !session.Painter.ValueChosen ? "" : (value.Kind == AttributeKind.Text ? value.Text : value.Number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        fillingPaint = false;
    }

    private void OnPaintValuePicked()
    {
        if (fillingPaint || session == null)
        {
            return;
        }

        int index = PaintValueBox.SelectedIndex;
        bool picked = index >= 0 && index < paintValues.Count;
        session.Painter.Value = picked ? paintValues[index] : null;
        session.Painter.ValueChosen = picked;
    }

    private void OnPaintTextChanged()
    {
        if (fillingPaint || session == null || session.Painter.AttributeId == null)
        {
            return;
        }

        AttributeDefinition? attribute = session.Editor.Attributes.Find(session.Painter.AttributeId);
        if (attribute == null)
        {
            return;
        }

        string? problem = ValueChoices.ReadTyped(attribute, PaintTextBox.Text ?? "", out AttributeValue? value);
        PaintHint.Text = problem ?? "";
        // A wrong number paints nothing (not the value typed before).
        session.Painter.ValueChosen = problem == null;
        session.Painter.Value = problem == null ? value : null;
    }
}
