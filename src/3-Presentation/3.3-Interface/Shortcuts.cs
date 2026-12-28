// Shortcuts.cs (subset 3.3 Interface)
//
// WHAT: the table of every command that has, or can be given, a keyboard
// shortcut: its name in the settings file, its group and name on screen and
// its usual keys. ShortcutKeys, below, adds the user's own choices (File >
// Settings > Shortcuts) and answers "which command are these keys?".
//
// WHY ONE TABLE: the keys were written in the code of ten files, in the
// menus and in the help text, and could disagree. Now the menus, the hover
// texts, the help and the settings are all filled from here
// (MainWindowCommands.cs runs the commands).
//
// THE LOGIC OF THE USUAL KEYS, so that they can be guessed:
//   - a letter alone picks a tool;
//   - Shift and a letter shows or hides something on the map;
//   - Ctrl and a letter does something, as in other programs;
//   - F1 to F12 open a window or a panel.
// A command may have more keys that work too ("Second"): Backspace beside
// Delete, or Ctrl and "+". They belong to the usual keys: once the user has
// chosen keys for a command, only those count.
// The digits (map modes) and Escape are fixed: they are not in the table.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One command of the table (see the file header).</summary>
/// <param name="Id">Its name in the settings file; never changes. Example: "Tool.Draw".</param>
/// <param name="Group">The group it is listed under.</param>
/// <param name="Name">Its name on screen.</param>
/// <param name="Keys">Its usual keys, "" for none. Example: "Ctrl+S".</param>
/// <param name="Second">Other keys that work as long as the user has not chosen their own, separated by spaces, or "". Example: "Ctrl+Shift+Z" for Redo.</param>
/// <param name="WhileTyping">True when it also works while a text is being typed (files, undo, panels).</param>
/// <param name="Hint">One line under the name in the button's hover text, or "" when the name says it all.</param>
public sealed record ShortcutCommand(string Id, string Group, string Name, string Keys, string Second = "", bool WhileTyping = false, string Hint = "");

/// <summary>The table of commands (see the file header).</summary>
public static class Shortcuts
{
    private const string Tools = "Tools";
    private const string Files = "File";
    private const string Editing = "Edit";
    private const string Showing = "On the map";
    private const string Moving = "View and dates";
    private const string Windows = "Windows and panels";

    /// <summary>What the Id of a tool's command starts with; the rest is the ToolChoice.</summary>
    public const string ToolStart = "Tool.";

    /// <summary>Every command, in the order shown.</summary>
    public static readonly IReadOnlyList<ShortcutCommand> All = new List<ShortcutCommand>
    {
        ForTool(ToolChoice.Select, "S"),
        ForTool(ToolChoice.Shape, "N"),
        ForTool(ToolChoice.Transform, "T"),
        ForTool(ToolChoice.Draw, "D"),
        ForTool(ToolChoice.DrawStraight, "L"),
        ForTool(ToolChoice.Erase, "E"),
        ForTool(ToolChoice.Split, "P"),
        ForTool(ToolChoice.Island, "I"),
        ForTool(ToolChoice.Paint, "B"),
        ForTool(ToolChoice.River, "R"),
        ForTool(ToolChoice.City, "C"),
        ForTool(ToolChoice.Cartography, "A"),
        ForTool(ToolChoice.Background, "G"),
        ForTool(ToolChoice.Pan, "H"),

        new ShortcutCommand("New", Files, "New map", "Ctrl+N", WhileTyping: true),
        new ShortcutCommand("Open", Files, "Open", "Ctrl+O", WhileTyping: true),
        new ShortcutCommand("Save", Files, "Save", "Ctrl+S", WhileTyping: true),
        new ShortcutCommand("SaveAs", Files, "Save as", "Ctrl+Shift+S", WhileTyping: true),
        new ShortcutCommand("Export", Files, "Export picture", "Ctrl+E", WhileTyping: true),

        new ShortcutCommand("Undo", Editing, "Undo", "Ctrl+Z", WhileTyping: true),
        new ShortcutCommand("Redo", Editing, "Redo", "Ctrl+Y", "Ctrl+Shift+Z", WhileTyping: true),
        new ShortcutCommand("Cut", Editing, "Cut", "Ctrl+X"),
        new ShortcutCommand("Copy", Editing, "Copy", "Ctrl+C"),
        new ShortcutCommand("Paste", Editing, "Paste", "Ctrl+V"),
        new ShortcutCommand("Delete", Editing, "Delete", "Delete", "Back"),
        new ShortcutCommand("SelectAll", Editing, "Select all", "Ctrl+A"),
        new ShortcutCommand("SelectNone", Editing, "Select none", "Ctrl+Shift+A"),
        new ShortcutCommand("Merge", Editing, "Merge provinces", "Ctrl+M"),
        new ShortcutCommand("AddNodes", Editing, "Add nodes", "Insert", Hint: "A node in the middle of each selected segment"),

        new ShortcutCommand("Legend", Showing, "Legend", "Shift+L"),
        new ShortcutCommand("StateCard", Showing, "State card", "Shift+S"),
        new ShortcutCommand("Names", Showing, "Region names", "Shift+N"),
        new ShortcutCommand("Substates", Showing, "Substate names", "Shift+U"),
        new ShortcutCommand("Flags", Showing, "Flags", "Shift+F"),
        new ShortcutCommand("Cartography", Showing, "Cartography", "Shift+C"),
        new ShortcutCommand("Image", Showing, "Background image", "Shift+B"),

        // "+" needs Shift on many keyboards. On a French one, "-" is on the key 6, which alone is a map mode: Ctrl and that key.
        new ShortcutCommand("ZoomIn", Moving, "Zoom in", "Ctrl+OemPlus", "OemPlus Add Shift+OemPlus Ctrl+Shift+OemPlus Ctrl+Add"),
        new ShortcutCommand("ZoomOut", Moving, "Zoom out", "Ctrl+OemMinus", "OemMinus Subtract Ctrl+Subtract Ctrl+D6"),
        new ShortcutCommand("ZoomAll", Moving, "Whole map", "Ctrl+D0", "Ctrl+NumPad0", WhileTyping: true),
        new ShortcutCommand("PreviousDate", Moving, "Previous date", "PageUp"),
        new ShortcutCommand("NextDate", Moving, "Next date", "PageDown"),

        new ShortcutCommand("Find", Windows, "Find a command", "Ctrl+F", WhileTyping: true),
        new ShortcutCommand("Settings", Windows, "Settings", "Ctrl+OemComma", WhileTyping: true),
        new ShortcutCommand("Wiki", Windows, "Wiki", "F1", WhileTyping: true),
        new ShortcutCommand("Help", Windows, "Keyboard and mouse", "Shift+F1", WhileTyping: true),
        new ShortcutCommand("States", Windows, "States", "F2", WhileTyping: true),
        new ShortcutCommand("Characters", Windows, "Characters", "F3", WhileTyping: true),
        new ShortcutCommand("HistoryText", Windows, "History text", "F4", WhileTyping: true),
        new ShortcutCommand("Timeline", Windows, "Timeline", "F5", WhileTyping: true),
        new ShortcutCommand("Dynasties", Windows, "Dynasties", "F6", WhileTyping: true),
        new ShortcutCommand("FamilyTree", Windows, "Family tree", "F7", WhileTyping: true),
        new ShortcutCommand("GeneratePeople", Windows, "Generate people", "Shift+F7", WhileTyping: true),
        new ShortcutCommand("Elections", Windows, "Elections", "F9", WhileTyping: true),
        new ShortcutCommand("Parties", Windows, "Parties", "Shift+F9", WhileTyping: true),
        new ShortcutCommand("Music", Windows, "Play music", "F8", WhileTyping: true),
        new ShortcutCommand("FullScreen", Windows, "Full screen", "F11", WhileTyping: true),
        new ShortcutCommand("SidePanels", Windows, "Toolbox and side panel", "F12", WhileTyping: true),
    };

    /// <summary>The Id of a tool's command. Example: "Tool.Draw".</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>The Id.</returns>
    public static string IdOf(ToolChoice tool)
    {
        return ToolStart + tool;
    }

    /// <summary>The command of an Id.</summary>
    /// <param name="id">The Id.</param>
    /// <returns>The command, or null when unknown (a settings file of a newer app).</returns>
    public static ShortcutCommand? Find(string id)
    {
        foreach (ShortcutCommand command in All)
        {
            if (command.Id == id)
            {
                return command;
            }
        }

        return null;
    }

    private static ShortcutCommand ForTool(ToolChoice tool, string key)
    {
        return new ShortcutCommand(IdOf(tool), Tools, ToolHelp.NameOf(tool), key);
    }
}

/// <summary>The keys in use: the usual ones, changed by the user's choices (see the file header).</summary>
public sealed class ShortcutKeys
{
    private readonly IReadOnlyDictionary<string, string> changed;

    /// <summary>Reads the user's choices.</summary>
    /// <param name="changed">The changed commands and their keys (AppPreferences.Keys).</param>
    public ShortcutKeys(IReadOnlyDictionary<string, string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        this.changed = changed;
    }

    /// <summary>The keys of a command as text, for example "Ctrl+S"; "" for none.</summary>
    /// <param name="id">The command's Id.</param>
    /// <returns>The keys.</returns>
    public string KeysOf(string id)
    {
        if (changed.TryGetValue(id, out string? own) && (own.Length == 0 || KeyText.Read(own) != null))
        {
            return own;
        }

        return Shortcuts.Find(id)?.Keys ?? "";
    }

    /// <summary>The keys of a command for a menu entry, or null for none.</summary>
    /// <param name="id">The command's Id.</param>
    /// <returns>The keys.</returns>
    public KeyGesture? GestureOf(string id)
    {
        return KeyText.Read(KeysOf(id));
    }

    /// <summary>The keys of a command as people read them, for example "Page Up"; "" for none.</summary>
    /// <param name="id">The command's Id.</param>
    /// <returns>The words.</returns>
    public string WordsOf(string id)
    {
        return KeyText.Describe(KeysOf(id));
    }

    /// <summary>The other keys that work for a command: none once the user has chosen its keys.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The keys, in the table's order.</returns>
    public IReadOnlyList<KeyGesture> SecondOf(ShortcutCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        List<KeyGesture> others = new List<KeyGesture>();
        if (KeysOf(command.Id) != command.Keys)
        {
            return others;
        }

        foreach (string text in command.Second.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            KeyGesture? keys = KeyText.Read(text);
            if (keys != null)
            {
                others.Add(keys);
            }
        }

        return others;
    }

    /// <summary>The command that keys belong to.</summary>
    /// <param name="key">The key pressed.</param>
    /// <param name="modifiers">Ctrl, Shift... held with it.</param>
    /// <returns>The command, or null. A user's choice wins over the keys of the table.</returns>
    public ShortcutCommand? CommandOf(Key key, KeyModifiers modifiers)
    {
        KeyGesture pressed = KeyText.Normal(key, modifiers);

        // First the keys the user chose: a newer app may use the same ones for something else.
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (KeysOf(command.Id) != command.Keys && pressed.Equals(GestureOf(command.Id)))
            {
                return command;
            }
        }

        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (pressed.Equals(GestureOf(command.Id)))
            {
                return command;
            }
        }

        foreach (ShortcutCommand command in Shortcuts.All)
        {
            if (SecondOf(command).Contains(pressed))
            {
                return command;
            }
        }

        return null;
    }
}
