// SettingsWindowShortcuts.cs (subset 3.3 Interface)
//
// WHAT: another part of the SettingsWindow class ("partial class"): the
// page "Shortcuts". One line per command: its name and a button with its
// keys. A click on the button waits for the new keys; Esc leaves them as
// they were, Backspace takes them away.
//
// KEYS ALREADY USED: they go to the command just changed, and the other
// one is left without keys; the page says so. WHY NOT REFUSE: the user would
// have to find the other command, empty it, then come back.
// Refused: the digits, and keys needed by every window (KeyText.IsReserved).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The page "Shortcuts" of the settings window (see the file header).</summary>
public sealed partial class SettingsWindow
{
    private readonly Dictionary<string, Button> keyButtons = new Dictionary<string, Button>();
    private readonly TextBlock keyNote = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    // The command whose new keys are waited for, or null.
    private string? waitingFor;

    /// <summary>What the page says after a change (for tests).</summary>
    public string ShortcutNote
    {
        get { return keyNote.Text ?? ""; }
    }

    private Control MakeShortcutsPage()
    {
        keyButtons.Clear();
        keyNote.Text = "";
        StackPanel top = MakePage("Shortcuts");
        DockPanel line = new DockPanel { LastChildFill = true };
        Button reset = new Button { Content = "Reset all" };
        reset.Click += (sender, e) =>
        {
            waitingFor = null;
            keeper.Change(now => now with { Keys = new Dictionary<string, string>() });
            keyNote.Text = "All shortcuts are as at first.";
            ShowKeys();
        };
        DockPanel.SetDock(reset, Dock.Right);
        line.Children.Add(reset);
        InfoButton info = new InfoButton("Click the keys of a command, then press the new ones. Esc: leave them. Backspace: no keys.\nThe digits always show the map modes.");
        DockPanel.SetDock(info, Dock.Left);
        info.Margin = new Thickness(0, 0, 8, 0);
        line.Children.Add(info);
        (keyNote.Parent as Panel)?.Children.Remove(keyNote);  // still in the page made before
        line.Children.Add(keyNote);
        top.Children.Add(line);

        StackPanel lines = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
        string group = "";
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (command.Group != group)
            {
                group = command.Group;
                TextBlock title = new TextBlock { Text = group };
                title.Classes.Add("heading");
                lines.Children.Add(title);
            }

            lines.Children.Add(LineOf(command));
        }

        ShowKeys();
        DockPanel page = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        page.Children.Add(top);
        page.Children.Add(new ScrollViewer { Content = lines, Margin = new Thickness(0, 6, 0, 0) });
        return page;
    }

    private Control LineOf(ShortcutCommand command)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,150"), Margin = new Thickness(0, 1) };
        line.Children.Add(new TextBlock { Text = command.Name, VerticalAlignment = VerticalAlignment.Center });
        Button keys = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        keys.Click += (sender, e) => WaitForKeys(command.Id);
        Grid.SetColumn(keys, 1);
        line.Children.Add(keys);
        keyButtons[command.Id] = keys;
        return line;
    }

    // Writes the keys on every button.
    private void ShowKeys()
    {
        ShortcutKeys now = new ShortcutKeys(keeper.Current.Keys);
        foreach (KeyValuePair<string, Button> entry in keyButtons)
        {
            string words = now.WordsOf(entry.Key);
            entry.Value.Content = entry.Key == waitingFor ? "Press the keys..." : words.Length > 0 ? words : "(none)";
        }
    }

    /// <summary>Waits for the new keys of a command (what a click on its button does).</summary>
    /// <param name="id">The command's Id.</param>
    public void WaitForKeys(string id)
    {
        waitingFor = id;
        keyNote.Text = "";
        ShowKeys();
    }

    // A key while new keys are waited for. "Tunnel": seen before the button that has the focus.
    private void OnKeyForShortcut(object? sender, KeyEventArgs e)
    {
        if (waitingFor == null || KeyText.IsHeldKey(e.Key))
        {
            return;  // Ctrl or Shift alone: another key follows
        }

        if (e.Key == Key.F4 && e.KeyModifiers == KeyModifiers.Alt)
        {
            return;  // Windows closes the window with these keys
        }

        e.Handled = true;
        string id = waitingFor;
        KeyGesture keys = KeyText.Normal(e.Key, e.KeyModifiers);
        bool alone = keys.KeyModifiers == KeyModifiers.None;
        if (alone && e.Key == Key.Escape)
        {
            waitingFor = null;
        }
        else if (alone && e.Key == Key.Back)
        {
            waitingFor = null;
            SetKeys(id, "");
        }
        else if (KeyText.IsReserved(keys))
        {
            keyNote.Text = KeyText.Describe(KeyText.Write(keys)) + " cannot be a shortcut alone: press other keys.";
        }
        else if (MapModeList.PositionOfKey(e.Key) >= 0 && (keys.KeyModifiers & KeyModifiers.Control) == 0)
        {
            keyNote.Text = "The digits show the map modes: press other keys.";
        }
        else
        {
            waitingFor = null;
            SetKeys(id, KeyText.Write(keys));
        }

        ShowKeys();
    }

    // Gives keys to a command, and takes them from the command that had them.
    private void SetKeys(string id, string keys)
    {
        ShortcutKeys before = new ShortcutKeys(keeper.Current.Keys);
        Dictionary<string, string> changed = new Dictionary<string, string>(keeper.Current.Keys);
        List<string> emptied = new List<string>();
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (keys.Length > 0 && command.Id != id && before.KeysOf(command.Id) == keys)
            {
                changed[command.Id] = "";
                emptied.Add(command.Name);
            }
        }

        if (Shortcuts.Find(id)?.Keys == keys)
        {
            changed.Remove(id);  // the usual keys again: nothing to remember
        }
        else
        {
            changed[id] = keys;
        }

        keeper.Change(now => now with { Keys = changed });
        keyNote.Text = emptied.Count == 0 ? "" : KeyText.Describe(keys) + " was used by \"" + string.Join("\", \"", emptied) + "\", now without keys.";
    }
}
