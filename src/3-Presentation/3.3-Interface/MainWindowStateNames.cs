// MainWindowStateNames.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): View >
// "State names" (0.79.0, format 1.34), which chooses the names of states
// written on the map:
//   - "Short" (France) or "Long" (Kingdom of France) for each state;
//   - "Short overlord" or "Long overlord" for the name in the brackets of a
//     vassal: "Duchy of Burgundy", and "(France)" under it.
//
// WHY TWO CHOICES: the project owner asked for the choice "especially in
// the parentheses of a vassal", where a long name takes the most room.
//
// WHERE THEY ARE KEPT: in the map's look (MapLook.StateNames), saved with
// the map and locked in view mode, like the substate names.

using Avalonia.Interactivity;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Short and long names of states on the map (see the file header).</summary>
public sealed partial class MainWindow
{
    // Saves a new choice in the map's look; it comes back through ShowLook, which redraws the names and ticks the menu.
    private void SetStateNames(StateNameStyle names)
    {
        if (session != null)
        {
            SetLook(session.Editor.Look with { StateNames = names });
        }
    }

    // The choices of the open map.
    private StateNameStyle StateNamesNow()
    {
        return session?.Editor.Look.StateNames ?? StateNameStyle.Default;
    }

    // Ticks the four lines of the menu.
    private void ShowStateNamesInMenu()
    {
        StateNameStyle names = StateNamesNow();
        ShortNamesCheck.IsChecked = names.Own == StateNameForm.Short;
        LongNamesCheck.IsChecked = names.Own == StateNameForm.Long;
        ShortOverlordCheck.IsChecked = names.Overlord == StateNameForm.Short;
        LongOverlordCheck.IsChecked = names.Overlord == StateNameForm.Long;
    }

    private void OnShortNamesClick(object? sender, RoutedEventArgs e)
    {
        SetStateNames(StateNamesNow() with { Own = StateNameForm.Short });
    }

    private void OnLongNamesClick(object? sender, RoutedEventArgs e)
    {
        SetStateNames(StateNamesNow() with { Own = StateNameForm.Long });
    }

    private void OnShortOverlordClick(object? sender, RoutedEventArgs e)
    {
        SetStateNames(StateNamesNow() with { Overlord = StateNameForm.Short });
    }

    private void OnLongOverlordClick(object? sender, RoutedEventArgs e)
    {
        SetStateNames(StateNamesNow() with { Overlord = StateNameForm.Long });
    }
}
