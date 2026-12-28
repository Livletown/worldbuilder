// MainWindowCommands.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): links the
// table of commands (Shortcuts.cs) to the window. For each command: what it
// runs, the menu entry that shows its keys, and the button whose hover text
// shows its name and keys.
//
// WHY: the keys can be changed in the settings; the menus and the hover
// texts are filled again from here (ShowShortcutKeys). No other text of the
// app may name a key of the table: it would be wrong after a change.

using System;
using System.Collections.Generic;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the commands of the shortcut table run (see the file header).</summary>
public sealed partial class MainWindow
{
    private readonly Dictionary<string, MenuItem> menuItemsOfCommands = new Dictionary<string, MenuItem>();
    private readonly Dictionary<string, Control> buttonsOfCommands = new Dictionary<string, Control>();
    private ShortcutKeys shortcutKeys = new ShortcutKeys(new Dictionary<string, string>());

    /// <summary>The keys in use (the settings may have changed some).</summary>
    public ShortcutKeys ShortcutKeysNow
    {
        get { return shortcutKeys; }
    }

    // Fills the two lists (once, when the window is made; FillToolsMenu adds the tools).
    private void ConnectCommands()
    {
        (string Id, MenuItem Item, Control? Button)[] entries =
        {
            ("New", NewMapMenuItem, NewQuickButton),
            ("Open", OpenButton, OpenQuickButton),
            ("Save", SaveButton, SaveQuickButton),
            ("SaveAs", SaveAsButton, null),
            ("Export", ExportButton, null),
            ("Undo", UndoButton, UndoQuickButton),
            ("Redo", RedoButton, RedoQuickButton),
            ("Cut", CutMenuItem, null),
            ("Copy", CopyMenuItem, null),
            ("Paste", PasteMenuItem, null),
            ("Delete", DeleteMenuItem, null),
            ("SelectAll", SelectAllMenuItem, null),
            ("SelectNone", SelectNoneMenuItem, null),
            ("Merge", MergeButton, null),
            ("Legend", LegendMenuItem, LegendCheck),
            ("StateCard", StatePanelMenuItem, StateCardCheck),
            ("Names", NamesMenuItem, NamesCheck),
            ("Substates", SubstatesShownItem, SubstatesCheck),
            ("Flags", FlagsMenuItem, FlagsCheck),
            ("Cartography", CartographyMenuItem, CartographyCheck),
            ("Image", ShowImageMenuItem, ImageLayerCheck),
            ("ZoomIn", ZoomInMenuItem, ZoomInButton),
            ("ZoomOut", ZoomOutMenuItem, ZoomOutButton),
            ("ZoomAll", ZoomAllMenuItem, ZoomAllButton),
            ("Find", FindCommandMenuItem, FindCommandButton),
            ("Settings", SettingsMenuItem, SettingsButton),
            ("Wiki", WikiMenuItem, null),
            ("Help", ShortcutsMenuItem, null),
            ("States", StatesMenuItem, null),
            ("Characters", CharactersMenuItem, null),
            ("Dynasties", LineagesMenuItem, null),
            ("FamilyTree", FamilyTreeMenuItem, null),
            ("GeneratePeople", GeneratePeopleMenuItem, null),
            ("Elections", ElectionsMenuItem, null),
            ("Parties", PartiesMenuItem, null),
            ("HistoryText", HistoryPanelMenuItem, HistoryPanelButton),
            ("Timeline", TimelinePanelMenuItem, TimelinePanelButton),
            ("SidePanels", SidePanelsMenuItem, null),
            ("Music", MusicMenuItem, null),
            ("FullScreen", FullScreenMenuItem, null),
        };
        foreach ((string Id, MenuItem Item, Control? Button) entry in entries)
        {
            menuItemsOfCommands[entry.Id] = entry.Item;
            if (entry.Button != null)
            {
                buttonsOfCommands[entry.Id] = entry.Button;
            }
        }

        buttonsOfCommands["PreviousDate"] = PreviousDateButton;
        buttonsOfCommands["NextDate"] = NextDateButton;
        buttonsOfCommands["AddNodes"] = AddNodesButton;
        foreach (ToolWords words in ToolHelp.Tools)
        {
            buttonsOfCommands[Shortcuts.IdOf(words.Tool)] = ButtonOf(words.Tool);
        }
    }

    // Writes the keys in the menus and in the hover texts (at start, and when the settings change them).
    private void ShowShortcutKeys()
    {
        foreach (KeyValuePair<string, MenuItem> entry in menuItemsOfCommands)
        {
            entry.Value.InputGesture = shortcutKeys.GestureOf(entry.Key);
        }

        foreach (KeyValuePair<string, Control> entry in buttonsOfCommands)
        {
            ShortcutCommand command = Shortcuts.Find(entry.Key)!;
            string name = command.Name;
            string keys = shortcutKeys.WordsOf(entry.Key);
            string tip = keys.Length == 0 ? name : name + " (" + keys + ")";
            if (command.Hint.Length > 0)
            {
                tip += "\n" + command.Hint;
            }

            foreach (ToolWords words in ToolHelp.Tools)
            {
                if (Shortcuts.IdOf(words.Tool) == entry.Key)
                {
                    tip += "\n" + words.Hint;
                }
            }

            ToolTip.SetTip(entry.Value, tip);
            AutomationProperties.SetName(entry.Value, name);  // icon buttons have no words for screen readers
        }
    }

    /// <summary>Runs a command of the table, as its keys do.</summary>
    /// <param name="id">The command's Id (Shortcuts.cs).</param>
    /// <returns>True when the command did something; false leaves the key to others.</returns>
    public bool RunCommand(string id)
    {
        switch (id)
        {
            case "Undo":
                session?.Undo();  // not through the menu entry, greyed out in a read-only map: the editor says why nothing happens
                return true;
            case "Redo":
                session?.Redo();
                return true;
            case "Delete":
                return DeleteWithCurrentTool();
            case "AddNodes":
                if (session == null || session.CurrentTool != ToolChoice.Shape)
                {
                    return false;
                }

                session.ShapeEditor.InsertNodesInSelectedSegments();
                return true;
            case "PreviousDate":
                ShowPreviousDate();
                return true;
            case "NextDate":
                ShowNextDate();
                return true;
        }

        if (!menuItemsOfCommands.TryGetValue(id, out MenuItem? item) || !item.IsEnabled || !item.IsVisible)
        {
            return false;
        }

        // The same as a click on the menu entry.
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        return true;
    }

    // Zooms round the middle of the map.
    private void Zoom(double factor)
    {
        MapArea.Viewport.ZoomAt(new Position(MapArea.Bounds.Width / 2, MapArea.Bounds.Height / 2), factor);
        MapArea.RedrawMap();
    }

    private void OnZoomInClick(object? sender, RoutedEventArgs e)
    {
        Zoom(MapView.ZoomPerNotch);
    }

    private void OnZoomOutClick(object? sender, RoutedEventArgs e)
    {
        Zoom(1 / MapView.ZoomPerNotch);
    }
}
