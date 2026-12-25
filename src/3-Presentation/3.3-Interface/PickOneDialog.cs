// PickOneDialog.cs (subset 3.3 Interface)
//
// WHAT: a small window with a question, a drop-down list and OK / Cancel,
// for example "Which category becomes states?" with the map's category
// attributes. Used by "Make states" and "Import characters and states"
// (MainWindowSharing.cs).
//
// WHY OUR OWN: ChoiceDialog.cs offers one button per answer, which does
// not fit a list of any length (a map may have dozens of attributes).
// Built in code (no .axaml file) because it is only a text, a list and
// two buttons.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// Asks the user to pick one entry of a list (see the file header).
/// Example: <c>int index = await PickOneDialog.AskAsync(window, "Make states", "Which category?", names, "Next");</c>.
/// </summary>
public sealed class PickOneDialog : Window
{
    private readonly ComboBox list = new ComboBox { MinWidth = 300 };

    // Internal (not private) so tests can make the window without showing it.
    internal PickOneDialog(string title, string question, IReadOnlyList<string> entries, string okText, string info = "")
    {
        Title = title;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        foreach (string entry in entries)
        {
            list.Items.Add(entry);
        }

        list.SelectedIndex = entries.Count > 0 ? 0 : -1;
        Button ok = new Button { Content = okText, IsDefault = true };
        ok.Click += (sender, e) => Close(list.SelectedIndex);
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close(-1);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        StackPanel content = new StackPanel { Margin = new Thickness(20), Spacing = 12, MaxWidth = 480 };
        content.Children.Add(InfoButton.Line(question, info));  // no "i" without explanation
        content.Children.Add(list);
        content.Children.Add(row);
        Content = content;
    }

    /// <summary>The list shown (for tests).</summary>
    internal ComboBox List
    {
        get { return list; }
    }

    /// <summary>Shows the window and waits for the user.</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="title">The window's title.</param>
    /// <param name="question">The question above the list.</param>
    /// <param name="entries">The entries of the list; the first is preselected.</param>
    /// <param name="okText">The text of the OK button, such as "Make states".</param>
    /// <param name="info">An explanation shown by an "i" under the question, or "".</param>
    /// <returns>The index of the entry picked, or -1 when the user cancelled.</returns>
    public static async Task<int> AskAsync(Window owner, string title, string question, IReadOnlyList<string> entries, string okText, string info = "")
    {
        PickOneDialog dialog = new PickOneDialog(title, question, entries, okText, info);
        int? picked = await ToolWindows.AskAsync<int?>(dialog, owner);
        return picked ?? -1;
    }
}
