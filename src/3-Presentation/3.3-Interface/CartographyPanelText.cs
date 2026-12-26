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

    private Control MakeTextPart()
    {
        textPart.Children.Add(wordsBox);
        textPart.Children.Add(letteringBox);
        wordsBox.TextChanged += (sender, e) => OnTextOption(false);
        wordsBox.LostFocus += (sender, e) => OnTextOption(true);
        wordsBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                OnTextOption(true);
            }
        };
        letteringBox.SelectionChanged += (sender, e) => OnTextOption(true);
        foreach (SliderRow row in new[] { textSizeRow, spacingRow, angleRow, bendRow })
        {
            textPart.Children.Add(row);
            row.Changed += (sender, e) => OnTextOption(false);
            row.Settled += (sender, e) => OnTextOption(true);
        }

        return textPart;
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
        if (Tool == null || !textPart.IsVisible)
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

    // A box or slider changed. The next text follows at once; a selected
    // text only when the change is finished, as one undo step.
    private void OnTextOption(bool finished)
    {
        if (filling || Tool == null)
        {
            return;
        }

        if (SelectedText() is not DrawnText before)
        {
            GiveOptions();
            return;
        }

        string words = (wordsBox.Text ?? "").Trim();
        if (finished && words.Length > 0)
        {
            double unit = Tool.Unit;
            Tool.ChangeSelected("Change text", drawing => before with
            {
                Text = words,
                Style = (LetterStyle)Math.Max(0, letteringBox.SelectedIndex),
                Size = Math.Abs(textSizeRow.Value - (before.Size / unit)) < 0.051 ? before.Size : textSizeRow.Value * unit,
                Spacing = spacingRow.Value,
                Angle = angleRow.Value,
                Bend = bendRow.Value,
            });
        }
    }
}
