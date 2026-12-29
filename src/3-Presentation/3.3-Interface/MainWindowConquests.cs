// MainWindowConquests.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): shows on the
// map what the Conquests window compares (0.107.0), in place of the map mode:
// its colours, its fronts and arrows, its legend, its words in the status line.
//
// WHY THE MAP MODE IS KEPT UNDERNEATH: closing the window, or picking any map
// mode in the list or with a key, gives back the ordinary map.

using Avalonia.Input;
using Avalonia.Interactivity;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Conquests view on the map (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>What the Conquests window shows on the map, or null when it is closed.</summary>
    public ConquestView? Conquests { get; private set; }

    private void OnConquestsClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        AttributeDefinition? states = StatesForPanel(session.Editor.Attributes);  // the one shown, else the first
        if (states == null)
        {
            MessageText.Text = "This map has no states yet: World > States... makes them.";
            return;
        }

        ConquestsWindow.Open(this, session, states.Id, ShowConquests, TryDateKey);
    }

    // Called by the window at each change of what it shows, and with null when it closes.
    private void ShowConquests(ConquestView? view)
    {
        Conquests = view;
        MapArea.Painter.Conquests = view;
        ApplyMapMode();         // the colours, the names, the legend (MainWindowMapModes.cs)
        ApplyReferenceMode();   // no second map mode over the comparison (MainWindowReferenceMode.cs)
    }

    // The keys of the previous and next date, pressed in the Conquests window.
    private bool TryDateKey(KeyEventArgs e)
    {
        string? id = shortcutKeys.CommandOf(e.Key, e.KeyModifiers)?.Id;
        return (id == "PreviousDate" || id == "NextDate") && RunCommand(id);
    }

    // Another map mode was asked for: the window closes, which calls ShowConquests(null).
    private void CloseConquests()
    {
        // Open even when it has nothing to show (Conquests is then null): an undo could bring its colours back.
        ToolWindows.FindOpen<ConquestsWindow>(this, window => true)?.Close();
    }

    // The words of the status line for a province.
    private static string DescribeConquest(ConquestView view, string provinceId)
    {
        LandChange? change = view.ChangeOf(provinceId);
        string words = change != null ? view.Describe(change) : view.NameOf(view.After.HolderOf(provinceId)) + ", no change";
        return "   |   " + words;
    }
}
