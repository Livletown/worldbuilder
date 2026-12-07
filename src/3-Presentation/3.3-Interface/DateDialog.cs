// DateDialog.cs (subset 3.3 Interface)
//
// WHAT: the small window to add or change a history date (step 9): a
// label ("Year 1066", any wording) and a number that puts the date in
// order (1066). OK checks both (DateDraft.cs) and closes.
//
// WHY BUILT IN CODE (no .axaml file): two boxes and two buttons, like
// ChoiceDialog.cs.

using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Asks for a date's label and number (see the file header).
/// Example: <c>DateDialogResult? typed = await DateDialog.AskAsync(window, null, 1100);</c>.
/// </summary>
public sealed class DateDialog : Window
{
    private readonly TextBox labelBox = new TextBox();
    private readonly TextBox numberBox = new TextBox();
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };

    private DateDialog(HistoryDate? existing, double suggestedNumber)
    {
        Title = existing == null ? "New date" : "Change date";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        labelBox.Text = existing == null ? "" : existing.Label;
        numberBox.Text = DateDraft.NumberText(existing == null ? suggestedNumber : existing.Order);

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        content.Children.Add(new TextBlock { Text = "Label, in any words or calendar (for example \"Year 1066\" or \"Third Age 3019\"):", TextWrapping = TextWrapping.Wrap });
        content.Children.Add(labelBox);
        content.Children.Add(new TextBlock { Text = "Number that puts the dates in order (may be negative, for example -250):", TextWrapping = TextWrapping.Wrap });
        content.Children.Add(numberBox);
        content.Children.Add(problemText);
        content.Children.Add(MakeButtons());
        Content = content;
    }

    /// <summary>Shows the window and waits for OK or Cancel.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="existing">The date to change, or null for a new date.</param>
    /// <param name="suggestedNumber">The number offered for a new date.</param>
    /// <returns>The checked label and number after OK, or null after Cancel.</returns>
    public static async Task<DateDialogResult?> AskAsync(Window owner, HistoryDate? existing, double suggestedNumber)
    {
        DateDialog dialog = new DateDialog(existing, suggestedNumber);
        return await ToolWindows.AskAsync<DateDialogResult?>(dialog, owner);
    }

    private Control MakeButtons()
    {
        Button ok = new Button { Content = "OK", IsDefault = true };
        ok.Click += (sender, e) => TryClose();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(null);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        return row;
    }

    private void TryClose()
    {
        string label = labelBox.Text ?? "";
        string? problem = DateDraft.Check(label, numberBox.Text ?? "", out double order);
        if (problem != null)
        {
            problemText.Text = problem;
            return;
        }

        Close(new DateDialogResult(label.Trim(), order));
    }
}

/// <summary>What the date window gives back after OK.</summary>
/// <param name="Label">The label, without spaces around it.</param>
/// <param name="Order">The number.</param>
public sealed record DateDialogResult(string Label, double Order);
