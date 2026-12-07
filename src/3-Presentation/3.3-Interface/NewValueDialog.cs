// NewValueDialog.cs (subset 3.3 Interface)
//
// WHAT: the small window opened by the Paint row's "New..." button: a
// name, a colour, for a group the larger group it lies in ("Find..."
// searches all of them), and "Favourite". OK checks the typing
// (NewValueDraft.cs) and closes; the Paint row then adds the value and
// paints with it at once (MainWindowPaintNew.cs).
//
// WHY A WINDOW AND NOT A BOX IN THE ROW: a group needs three things (name,
// colour, larger group); a window has room for them and for a sentence
// saying what is wrong, and Escape leaves it without making anything.
// Built in code (no .axaml file), like DateDialog.cs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Asks for a new value's name, colour and larger group (see the file header).
/// Example: <c>bool ok = await NewValueDialog.AskAsync(window, draft, null);</c>.
/// </summary>
public sealed class NewValueDialog : Window
{
    private readonly NewValueDraft draft;
    private readonly Func<Window, GroupLevel, Task<GroupChoice?>>? findLarger;
    private readonly TextBox nameBox = new TextBox();
    private readonly ComboBox largerBox = new ComboBox { MinWidth = 220 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };
    private List<string?> largerIds = new List<string?>();

    private NewValueDialog(NewValueDraft draft, Func<Window, GroupLevel, Task<GroupChoice?>>? findLarger)
    {
        this.draft = draft;
        this.findLarger = findLarger;
        Title = "New " + draft.What;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        content.Children.Add(new TextBlock { Text = "Name:" });
        nameBox.Text = draft.Name;
        nameBox.TextChanged += (sender, e) => draft.Name = nameBox.Text ?? "";
        content.Children.Add(nameBox);
        content.Children.Add(MakeRow("Colour:", AttributeDialog.MakeColourEditor(draft.ColourText, text => draft.ColourText = text)));
        if (draft.LargerLevel != null)
        {
            content.Children.Add(MakeLargerRow(draft.LargerLevel));
        }

        CheckBox favourite = new CheckBox { Content = "Favourite (★): always listed in the Paint row", IsChecked = draft.Favourite };
        favourite.IsCheckedChanged += (sender, e) => draft.Favourite = favourite.IsChecked == true;
        content.Children.Add(favourite);
        content.Children.Add(new TextBlock { Text = "After OK, Paint paints with it at once (Ctrl+Z takes it away).", Opacity = 0.7, TextWrapping = TextWrapping.Wrap });
        content.Children.Add(problemText);
        content.Children.Add(MakeButtons());
        Content = content;
        Opened += (sender, e) => nameBox.Focus();
    }

    /// <summary>Shows the window and waits for OK or Cancel; after OK, the draft holds the checked typing.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="draft">The draft, with its defaults (NewValueDraft.For).</param>
    /// <param name="findLarger">Opens the "Find a group" window for the larger level, or null to offer only the list.</param>
    /// <returns>True after OK, false after Cancel.</returns>
    public static async Task<bool> AskAsync(Window owner, NewValueDraft draft, Func<Window, GroupLevel, Task<GroupChoice?>>? findLarger)
    {
        ArgumentNullException.ThrowIfNull(draft);
        NewValueDialog dialog = new NewValueDialog(draft, findLarger);
        return await ToolWindows.AskAsync<bool>(dialog, owner);
    }

    private static Control MakeRow(string label, Control control)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Width = 80 });
        row.Children.Add(control);
        return row;
    }

    // "Inside: [list] Find...": the larger group, or "(none)".
    private Control MakeLargerRow(GroupLevel largerLevel)
    {
        FillLargerBox();
        largerBox.SelectionChanged += (sender, e) =>
        {
            int index = largerBox.SelectedIndex;
            if (index >= 0 && index < largerIds.Count)
            {
                draft.LargerGroupId = largerIds[index];
            }
        };
        StackPanel controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        controls.Children.Add(largerBox);
        if (findLarger != null)
        {
            Button find = new Button { Content = "Find..." };
            ToolTip.SetTip(find, "Search among all the groups of the level above");
            find.Click += async (sender, e) =>
            {
                GroupChoice? choice = await findLarger(this, largerLevel);
                if (choice != null)
                {
                    draft.LargerGroupId = choice.GroupId;
                    FillLargerBox();
                }
            };
            controls.Children.Add(find);
        }

        StackPanel all = new StackPanel { Spacing = 2 };
        all.Children.Add(MakeRow("Inside:", controls));
        string larger = largerLevel.Name.Trim().Length > 0 ? largerLevel.Name.Trim().ToLowerInvariant() : "larger group";
        all.Children.Add(new TextBlock { Text = "The " + larger + " it lies in, or (none).", Opacity = 0.7 });
        return all;
    }

    // "(none)", then the short list of the level above, the chosen one selected.
    private void FillLargerBox()
    {
        List<string> names = new List<string> { "(none)" };
        largerIds = new List<string?> { null };
        foreach (GroupRow row in draft.LargerGroupRows())
        {
            names.Add(GroupListing.ShortLabel(row));
            largerIds.Add(row.Id);
        }

        string? chosen = draft.LargerGroupId;
        largerBox.ItemsSource = names;
        largerBox.SelectedIndex = Math.Max(0, largerIds.IndexOf(chosen));
        // WHY AGAIN: replacing the list fires SelectionChanged while it is
        // half filled, which may have written another group in the draft.
        draft.LargerGroupId = chosen;
    }

    private Control MakeButtons()
    {
        Button ok = new Button { Content = "OK", IsDefault = true };
        ok.Click += (sender, e) => TryClose();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(false);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        return row;
    }

    private void TryClose()
    {
        string? problem = draft.FindProblem();
        if (problem != null)
        {
            problemText.Text = problem;
            return;
        }

        Close(true);
    }
}
