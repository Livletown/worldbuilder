// KeyboardWindow.cs (subset 3.3 Interface)
//
// WHAT: Help > "Keyboard and mouse...": every shortcut, in groups, and
// what the mouse does. The shortcuts are read from the table (Shortcuts.cs)
// with the user's own keys, so the window is always right. To CHANGE them:
// the settings window.
//
// WHY A TABLE and not a text: one looks for one line, one does not read it all.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows the shortcuts and the mouse gestures (see the file header).</summary>
public sealed class KeyboardWindow : Window
{
    // What the mouse does, and the keys that belong to one panel only.
    private static readonly (string Group, string What, string How)[] Fixed =
    {
        ("Mouse, on the map", "Zoom", "Wheel"),
        ("Mouse, on the map", "Move the view", "Space + drag, wheel button, or right-drag"),
        ("Mouse, on the map", "Erase, with the Draw tools", "Right-drag"),
        ("Map modes", "First ten map modes", "1 to 9, 0"),
        ("Map modes", "Next, previous one (Select tool)", "Ctrl + click, right-click"),
        ("History text", "Bold, italic, underline", "Ctrl + B, I, U"),
        ("History text", "Bullet", "- and a space"),
        ("History text", "Move a bullet right, left", "Tab, Shift+Tab"),
        ("Family tree", "Zoom", "Wheel"),
        ("Family tree", "Move the view", "Drag with the wheel button, or from an empty place"),
        ("Family tree", "Character sheet", "Double-click"),
        ("Timeline", "Zoom", "Wheel"),
        ("Timeline", "New event, or edit one", "Double-click"),
        ("Timeline", "Move, or change the length", "Drag it, or its edge"),
        ("Timeline", "Show the map at a date", "Click the axis"),
    };

    private KeyboardWindow(ShortcutKeys keys)
    {
        Title = "Keyboard and mouse";
        Width = 780;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WrapPanel columns = new WrapPanel { Orientation = Orientation.Vertical, Margin = new Thickness(16, 6) };
        string group = "";
        StackPanel lines = new StackPanel();
        foreach ((string Group, string What, string How) line in LinesOf(keys))
        {
            if (line.Group != group)
            {
                group = line.Group;
                lines = new StackPanel { Width = 235, Margin = new Thickness(0, 0, 14, 8) };
                TextBlock title = new TextBlock { Text = group };
                title.Classes.Add("heading");
                lines.Children.Add(title);
                columns.Children.Add(lines);
            }

            lines.Children.Add(LineOf(line.What, line.How));
        }

        DockPanel content = new DockPanel();
        Control note = InfoButton.Line("On a Mac, Ctrl is the Cmd key.", "Change the shortcuts in File > Settings > Shortcuts.", 0.7);
        note.Margin = new Thickness(16, 4, 16, 10);
        DockPanel.SetDock(note, Dock.Bottom);
        content.Children.Add(note);
        content.Children.Add(columns);
        Content = content;
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="keys">The keys in use.</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public static async Task ShowAsync(Window main, ShortcutKeys keys)
    {
        KeyboardWindow? open = ToolWindows.FindOpen<KeyboardWindow>(main, w => true);
        if (open != null)
        {
            open.Activate();
            return;
        }

        await ToolWindows.ShowBeside(new KeyboardWindow(keys), main);
    }

    // The table's commands that have keys, then the fixed lines.
    private static List<(string Group, string What, string How)> LinesOf(ShortcutKeys keys)
    {
        List<(string Group, string What, string How)> lines = new List<(string Group, string What, string How)>();
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            string words = keys.WordsOf(command.Id);
            if (words.Length > 0)
            {
                lines.Add((command.Group, command.Name, words));
            }
        }

        lines.AddRange(Fixed);
        return lines;
    }

    private static Control LineOf(string what, string how)
    {
        DockPanel line = new DockPanel { Margin = new Thickness(0, 1) };
        TextBlock keys = new TextBlock { Text = how, Opacity = 0.75, TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap, MaxWidth = 120 };
        DockPanel.SetDock(keys, Dock.Right);
        line.Children.Add(keys);
        line.Children.Add(new TextBlock { Text = what, TextWrapping = TextWrapping.Wrap });
        return line;
    }
}
