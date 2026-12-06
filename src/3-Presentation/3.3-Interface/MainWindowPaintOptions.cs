// MainWindowPaintOptions.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class: the Paint row's options
// added after 0.18.0 (the project owner's requests):
//   - favourites only: with more than 10 values (category values, or the
//     groups of a level, or states), the list holds only "(none)", the favourites and
//     the value being painted; "All" lists every value. Numbers and text
//     are typed, so this does not apply to them;
//   - Set to / Add / Subtract for a number attribute;
//   - the brush size of the Paint tool and of the eraser's Brush mode.
//
// WHY 10: the owner's number. A list of 10 is read at a glance; beyond it,
// the values worked with are the ones worth starring.

using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Paint row's options (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>With more values than this, the Paint row lists only the favourites (unless "All" is ticked).</summary>
    public const int FavouritesOnlyAbove = 10;

    // Listens to the options (once, when the window opens).
    private void ListenToPaintOptions()
    {
        PaintAllCheck.IsCheckedChanged += (sender, e) => RefreshPaintRow();
        PaintNumberModeBox.SelectionChanged += (sender, e) => ApplyNumberMode();
        PaintBrushSlider.PropertyChanged += (sender, e) =>
        {
            if (e.Property == Slider.ValueProperty)
            {
                ApplyToolOptions();
            }
        };
        EraserBrushSlider.PropertyChanged += (sender, e) =>
        {
            if (e.Property == Slider.ValueProperty)
            {
                ApplyToolOptions();
            }
        };
    }

    // How many values the attribute offers in a list: category values, or the
    // groups of the level shown; 0 for the others (yes/no has only two).
    private int ValueCount(AttributeDefinition attribute)
    {
        if (ShownGroupLevelId != null && attribute.Kind == AttributeKind.Groups)
        {
            return PaintableGroupRows(attribute, ShownGroupLevelId).Count;
        }

        if (attribute.Kind == AttributeKind.States)
        {
            return attribute.States.Count;  // format 1.12
        }

        return attribute.Kind == AttributeKind.Category ? attribute.Choices.Count : 0;
    }

    // A category or yes/no attribute: "(none)", then its values (only the
    // favourites and the value painted when there are more than 10).
    private void AddPickedValues(AttributeDefinition attribute, List<string> names)
    {
        bool all = ValueCount(attribute) <= FavouritesOnlyAbove || PaintAllCheck.IsChecked == true;
        AttributeValue? painted = session != null && session.Painter.ValueChosen ? session.Painter.Value : null;
        bool showHidden = session == null || session.ShowHidden;
        foreach (KeyValuePair<string, AttributeValue?> pair in ValueChoices.PickedValues(attribute, showHidden, painted))
        {
            bool listed = all || pair.Value == null || IsFavouriteValue(attribute, pair.Value) || Equals(pair.Value, painted);
            if (listed)
            {
                names.Add(pair.Key);
                paintValues.Add(pair.Value);
            }
        }
    }

    // Says how to reach the other values when only favourites are listed and there are none yet.
    private string FavouritesHint(AttributeDefinition attribute)
    {
        if (ValueCount(attribute) <= FavouritesOnlyAbove || PaintAllCheck.IsChecked == true || HasFavourite(attribute))
        {
            return "";
        }

        return "No favourites yet: tick All, pick a value and star it (☆)";
    }

    private bool HasFavourite(AttributeDefinition attribute)
    {
        if (ShownGroupLevelId != null && attribute.Kind == AttributeKind.Groups)
        {
            return PaintableGroupRows(attribute, ShownGroupLevelId).Exists(row => row.Favourite);
        }

        foreach (CategoryChoice choice in attribute.Choices)
        {
            if (choice.Favourite)
            {
                return true;
            }
        }

        foreach (PoliticalState state in attribute.States)
        {
            if (state.Favourite)
            {
                return true;
            }
        }

        return false;
    }

    // True for a starred category value or state (format 1.12); yes and no
    // are never starred, and are always listed (only two of them).
    private static bool IsFavouriteValue(AttributeDefinition attribute, AttributeValue value)
    {
        if (value.ChoiceId == null)
        {
            return true;
        }

        if (attribute.Kind == AttributeKind.States)
        {
            return attribute.FindState(value.ChoiceId)?.Favourite ?? false;
        }

        return attribute.FindChoice(value.ChoiceId)?.Favourite ?? true;
    }

    // The groups of a level that the Paint list may offer: all of them, less
    // the hidden ones unless View > Show hidden is on (format 1.11). The
    // group being painted with stays, even hidden. Counting from the same
    // rows as the list keeps "more than 10" and "no favourites" honest.
    private List<GroupRow> PaintableGroupRows(AttributeDefinition family, string levelId)
    {
        string? painted = session != null && session.Painter.ValueChosen ? session.Painter.Value?.ChoiceId : null;
        List<GroupRow> rows = GroupListing.RowsOf(family, levelId);
        if (session != null && !session.ShowHidden)
        {
            rows = GroupListing.WithoutHidden(rows, painted);
        }

        return rows;
    }

    // The category value the Paint tool paints with, or null.
    private CategoryChoice? PaintedChoice()
    {
        if (session == null || !session.Painter.ValueChosen || session.Painter.Value?.ChoiceId == null || ShownGroupLevelId != null)
        {
            return null;
        }

        AttributeDefinition? attribute = ShownAttributeId == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
        return attribute?.Kind == AttributeKind.Category ? attribute.FindChoice(session.Painter.Value.ChoiceId) : null;
    }

    // Set to, Add or Subtract, in the order of the list's items.
    private void ApplyNumberMode()
    {
        if (session == null)
        {
            return;
        }

        int index = PaintNumberModeBox.SelectedIndex;
        session.Painter.NumberMode = index == 1 ? PaintNumberMode.Add : (index == 2 ? PaintNumberMode.Subtract : PaintNumberMode.Set);
    }
}
