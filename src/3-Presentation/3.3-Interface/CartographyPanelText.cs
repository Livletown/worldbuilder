// CartographyPanelText.cs
//
// WHAT: the part of the Cartography panel for texts: words, lettering, size,
// letter spacing, turn and bend. With one text selected on the map, the same
// boxes show and change THAT text.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The texts of the panel.</summary>
public sealed partial class CartographyPanel
{
    private readonly StackPanel textPart = new StackPanel { Spacing = 6 };
    private readonly TextBox wordsBox = new TextBox { PlaceholderText = "Name" };
    private readonly ComboBox letteringBox = new ComboBox { ItemsSource = new[] { "Roman", "Italic", "Gothic" }, SelectedIndex = 0, MinWidth = 130 };
    private readonly SliderRow textSizeRow = new SliderRow("Size", 0.2, 4, 0.1, AsPercent) { Value = 0.8 };
    private readonly SliderRow spacingRow = new SliderRow("Spacing", 0, 2, 0.05, AsPercent) { Value = 0.1 };
    private readonly SliderRow angleRow = new SliderRow("Turn", -90, 90, 5, degrees => degrees + "°") { Value = 0 };
    private readonly SliderRow bendRow = new SliderRow("Bend", -1, 1, 0.05, AsPercent) { Value = 0 };

    /// <summary>The box of the words (for tests).</summary>
    internal TextBox WordsBox
    {
        get { return wordsBox; }
    }

    /// <summary>The slider of the bend (for tests).</summary>
    internal SliderRow BendRow
    {
        get { return bendRow; }
    }

    private Control MakeTextPart()
    {
        textPart.Children.Add(wordsBox);
        textPart.Children.Add(letteringBox);
        wordsBox.TextChanged += (sender, e) => GiveOptions();
        wordsBox.LostFocus += (sender, e) => GiveWords();
        wordsBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                GiveWords();
            }
        };
        letteringBox.SelectionChanged += (sender, e) => OnTextOption(text => text with { Style = (LetterStyle)Math.Max(0, letteringBox.SelectedIndex) });
        AddTextRow(textSizeRow, text => text with { Size = textSizeRow.Value * Tool!.Unit });
        AddTextRow(spacingRow, text => text with { Spacing = spacingRow.Value });
        AddTextRow(angleRow, text => text with { Angle = angleRow.Value });
        AddTextRow(bendRow, text => text with { Bend = bendRow.Value });
        return textPart;
    }

    // The next text follows the slider at once; a selected text only when the
    // slider is let go, as one undo step.
    private void AddTextRow(SliderRow row, Func<DrawnText, DrawnText> change)
    {
        textPart.Children.Add(row);
        row.Changed += (sender, e) => GiveOptions();
        row.Settled += (sender, e) => OnTextOption(change);
    }

    private void GiveTextOptions(CartographyOptions options)
    {
        if (SelectedText() != null)
        {
            return;  // the boxes describe the selected text, not the next one
        }

        options.Text = wordsBox.Text ?? "";
        options.Style = (LetterStyle)Math.Max(0, letteringBox.SelectedIndex);
        options.TextSize = textSizeRow.Value;
        options.Spacing = spacingRow.Value;
        options.Angle = angleRow.Value;
        options.Bend = bendRow.Value;
    }

    // The one selected text, or null.
    private DrawnText? SelectedText()
    {
        IReadOnlyList<Drawing> selected = Tool?.Selected() ?? Array.Empty<Drawing>();
        return pickedAction == CartographyAction.Select && selected.Count == 1 ? selected[0] as DrawnText : null;
    }

    private void ShowTextPart(CartographyAction action, IReadOnlyList<Drawing> selected)
    {
        DrawnText? text = SelectedText();
        textPart.IsVisible = action == CartographyAction.Text || text != null;
        if (Tool == null)
        {
            return;
        }

        CartographyOptions options = Tool.Options;
        filling = true;
        wordsBox.Text = text?.Text ?? options.Text;
        letteringBox.SelectedIndex = (int)(text?.Style ?? options.Style);
        textSizeRow.Value = text == null ? options.TextSize : text.Size / Tool.Unit;
        spacingRow.Value = text?.Spacing ?? options.Spacing;
        angleRow.Value = text?.Angle ?? options.Angle;
        bendRow.Value = text?.Bend ?? options.Bend;
        filling = false;
    }

    // One setting was changed by the user. In a selected text ONLY that
    // property changes: the others may hold values the sliders cannot show
    // (made by hand in the file, or by "Larger").
    private void OnTextOption(Func<DrawnText, DrawnText> change)
    {
        if (filling || Tool == null)
        {
            return;
        }

        if (SelectedText() == null)
        {
            GiveOptions();
            return;
        }

        Tool.ChangeSelected("Change text", drawing => change((DrawnText)drawing));
    }

    private void GiveWords()
    {
        string words = (wordsBox.Text ?? "").Trim();
        if (words.Length > 0)
        {
            OnTextOption(text => text with { Text = words });
        }
    }
}
