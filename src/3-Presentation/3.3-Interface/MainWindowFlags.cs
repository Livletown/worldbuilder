// MainWindowFlags.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the switch
// that fills states with their flags or with their plain colours (0.49.0).
// It is in two places that always agree: the "Flags" box on the "Also show"
// line, and View > "Fill states with their flags".
//
// WHY A SWITCH: a flag hides the state's colour, which is needed while
// painting states and to match the legend's colours.
//
// WHY NOT SAVED: like the zoom, it is a way of looking at the map, not part
// of it, so the file format does not change. A map always opens with its
// flags shown.

using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The switch for flags on the map (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>True when states are filled with their flags (in the map modes of states).</summary>
    public bool ShowFlags
    {
        get
        {
            return MapArea.Painter.ShowFlags;
        }

        set
        {
            MapArea.Painter.ShowFlags = value;
            FlagsCheck.IsChecked = value;
            FlagsMenuCheck.IsChecked = value;
            MapArea.RedrawMap();
        }
    }

    // Connects the "Flags" box (called once, by ConnectReferenceControls).
    private void ConnectFlagsCheck()
    {
        FlagsCheck.IsCheckedChanged += (sender, e) => ShowFlags = FlagsCheck.IsChecked == true;
    }

    private void OnFlagsMenuClick(object? sender, RoutedEventArgs e)
    {
        ShowFlags = !ShowFlags;
    }
}
