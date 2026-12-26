// MainWindowPaint.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the Paint
// row, where the user chooses the value the Paint tool paints (step 10c).
// The tool always paints the attribute whose map mode is shown, so the
// row follows the map mode:
//   - plain provinces: nothing to paint (the row says so);
//   - a category or yes/no attribute: a list of its values, "(none)" first;
//   - a group family's level: "(none)", then the favourites and recently
//     used groups (all the groups when the level has few: GroupListing.cs);
//     "Find..." searches all of them, the star button stars the group
//     painted (0.18.0, for thousands of groups);
//   - a number or text attribute: a box to type the value in (empty: none);
//     for a number, "Set to", "Add" or "Subtract" (after 0.18.0).
// With more than 10 values (groups of a level, or category values), only
// the favourites are listed unless "All" is ticked (after 0.18.0, the
// project owner's request); the star button stars the value painted.
// The brush size is in the same row (MainWindowPaintOptions.cs), and so are
// "New value..." and "New attribute..." (MainWindowPaintNew.cs).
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
    private MapEditor? paintEditor;  // the editor whose AttributesChanged the row listens to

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
            session.Painter.ValuePicked += (sender, e) => RefreshPaintRow();  // also lists a value that was not a favourite
        }

        // A group used or starred moves in the short list (0.18.0). Only the
        // map open now is listened to.
        if (paintEditor != null)
        {
            paintEditor.AttributesChanged -= OnPaintAttributesChanged;
        }

        paintEditor = editor;
        editor.AttributesChanged += OnPaintAttributesChanged;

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
        bool same = painter.AttributeId == attribute?.Id && painter.GroupLevelId == ShownGroupLevelId;
        bool paintable = attribute != null && attribute.Kind != AttributeKind.FromNewerApp;
        // A value that no longer exists (Ctrl+Z after "New value...") is
        // not painted with either (MainWindowPaintNew.cs).
        same = same && ValueStillExists(attribute, painter.Value);
        painter.Value = same ? painter.Value : null;
        painter.ValueChosen = same && painter.ValueChosen;
        painter.AttributeId = paintable ? attribute!.Id : null;
        painter.GroupLevelId = ShownGroupLevelId;
        fillingPaint = true;
        paintValues = new List<AttributeValue?>();
        List<string> names = new List<string>();
        bool typed = attribute != null && (attribute.Kind == AttributeKind.Number || attribute.Kind == AttributeKind.Text);
        if (attribute != null && ShownGroupLevelId != null)
        {
            AddGroupValues(attribute, ShownGroupLevelId, names);
        }
        else if (attribute != null && ValueChoices.IsPicked(attribute))
        {
            AddPickedValues(attribute, names);  // MainWindowPaintOptions.cs
        }

        PaintValueBox.ItemsSource = names;
        // With no attribute shown, only the hint (0.17.1: an empty list
        // looked like "nothing can be painted", the project owner's report).
        PaintValueBox.IsVisible = !typed && attribute != null;
        PaintValueBox.IsEnabled = names.Count > 0;
        PaintTextBox.IsVisible = typed;
        PaintFindButton.IsVisible = attribute != null && ShownGroupLevelId != null;
        PaintAllCheck.IsVisible = attribute != null && ValueCount(attribute) > FavouritesOnlyAbove;
        PaintNumberModeBox.IsVisible = attribute != null && attribute.Kind == AttributeKind.Number;
        ShowPaintNewButtons(attribute);  // MainWindowPaintNew.cs
        PaintHint.Text = attribute == null
            ? "Choose a map mode first"
            : (attribute.Kind == AttributeKind.FromNewerApp ? "Made by a newer version of the app: cannot be painted here." : FavouritesHint(attribute));
        PaintHint.IsVisible = PaintHint.Text.Length > 0;
        ToolTip.SetTip(PaintHint, attribute == null
            ? "Paint paints the map mode shown: pick an attribute or a group level in the Map mode list (or keys 1-9)."
            : null);
        fillingPaint = false;
        ShowPaintValue();
    }

    // Not while the list is open under the mouse.
    private void OnPaintAttributesChanged(object? sender, EventArgs e)
    {
        if (!PaintValueBox.IsDropDownOpen)
        {
            RefreshPaintRow();
        }
    }

    // A group level: "(none)" (takes the provinces out of their group at
    // that level), then the groups: all of them when there are 10 or fewer
    // (or "All" is ticked), otherwise the favourites and the group being
    // painted with (after 0.18.0, the project owner's rule).
    private void AddGroupValues(AttributeDefinition family, string levelId, List<string> names)
    {
        names.Add("(none)");
        paintValues.Add(null);
        string? painted = session != null && session.Painter.ValueChosen ? session.Painter.Value?.ChoiceId : null;
        List<GroupRow> rows = PaintableGroupRows(family, levelId);  // hidden ones left out
        bool all = rows.Count <= FavouritesOnlyAbove || PaintAllCheck.IsChecked == true;
        List<GroupRow> listed = all ? rows : rows.FindAll(row => row.Favourite || row.Id == painted);
        foreach (GroupRow row in GroupListing.Arrange(listed, "", GroupOrder.NameAToZ))
        {
            names.Add(GroupListing.ShortLabel(row));
            paintValues.Add(AttributeValue.FromGroup(row.Id));
        }
    }

    // "Find...": every group of the level shown, in the chooser window; the
    // group chosen becomes the one painted.
    private async void OnPaintFindClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        AttributeDefinition? family = session == null || ShownAttributeId == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        int levelIndex = family == null || ShownGroupLevelId == null ? -1 : family.LevelIndex(ShownGroupLevelId);
        if (session == null || family == null || levelIndex < 0)
        {
            return;
        }

        GroupChoice? choice = await session.ChooseGroupAsync(this, family.Id, family.Levels[levelIndex]);
        if (choice != null && session != null)
        {
            session.Painter.Value = choice.GroupId == null ? null : AttributeValue.FromGroup(choice.GroupId);
            session.Painter.ValueChosen = true;
            RefreshPaintRow();
        }
    }

    // The star: the group or category value painted becomes a favourite,
    // or stops being one. The row is refreshed by AttributesChanged.
    private void OnPaintStarClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ProvinceGroup? group = PaintedGroup();
        CategoryChoice? choice = PaintedChoice();
        if (session != null && group != null && ShownAttributeId != null)
        {
            session.SetGroupFavourite(ShownAttributeId, group.Id, !group.Favourite);
        }
        else if (session != null && choice != null && ShownAttributeId != null)
        {
            session.SetChoiceFavourite(ShownAttributeId, choice.Id, !choice.Favourite);
        }
    }

    // The star button: shown for a group or a category value, filled when it is a favourite.
    private void ShowPaintStar()
    {
        ProvinceGroup? group = PaintedGroup();
        CategoryChoice? choice = PaintedChoice();
        PaintStarButton.IsVisible = group != null || choice != null;
        PaintStar.IsFilled = (group != null && group.Favourite) || (choice != null && choice.Favourite);
    }

    // The group the Paint tool paints with, or null (no group chosen, or another kind of attribute).
    private ProvinceGroup? PaintedGroup()
    {
        if (session == null || !session.Painter.ValueChosen || session.Painter.Value?.ChoiceId == null || ShownGroupLevelId == null)
        {
            return null;
        }

        AttributeDefinition? family = ShownAttributeId == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        return family?.FindGroup(session.Painter.Value.ChoiceId);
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
        ShowPaintStar();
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
        ShowPaintStar();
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
