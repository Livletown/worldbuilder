// ChoiceDialog.cs (subset 3.3 Interface)
//
// WHAT: a small window with a question and a few buttons, for example
// "Save the changes to Europe?" with Save / Don't save / Cancel.
//
// WHY OUR OWN: Avalonia has no ready-made message box. Built in code (no
// .axaml file) because it is only a text and a row of buttons.

using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A question with buttons. Example: <c>int choice = await ChoiceDialog.AskAsync(window, "Title", "Question?", "Yes", "No");</c>.</summary>
public sealed class ChoiceDialog : Window
{
    private ChoiceDialog(string title, string question, string[] buttons)
    {
        Title = title;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i; // each button needs its own copy of the number
            Button button = new Button { Content = buttons[i] };
            button.Click += (sender, e) => Close(index);
            row.Children.Add(button);
        }

        StackPanel content = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 16, MaxWidth = 460 };
        SelectableTextBlock words = new SelectableTextBlock { Text = question, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 0, 12, 0) };

        // A long text (the music credits) scrolls, so the buttons stay on the screen;
        // the margin at its right leaves room for the scroll bar.
        // It can then be reached with Tab, to scroll with the keyboard.
        bool isLong = question.Length > 1500;
        content.Children.Add(new ScrollViewer { Content = words, MaxHeight = 420, Focusable = isLong });
        content.Children.Add(row);
        Content = content;
    }

    /// <summary>Shows the question over a window and waits for a button.</summary>
    /// <param name="owner">The window the question belongs to.</param>
    /// <param name="title">The dialog's title.</param>
    /// <param name="question">The question, in full sentences.</param>
    /// <param name="buttons">The buttons' texts, left to right.</param>
    /// <returns>The index of the button pressed, or -1 when the dialog was closed another way.</returns>
    public static async Task<int> AskAsync(Window owner, string title, string question, params string[] buttons)
    {
        ChoiceDialog dialog = new ChoiceDialog(title, question, buttons);
        int? choice = await ToolWindows.AskAsync<int?>(dialog, owner);
        return choice ?? -1;
    }
}
