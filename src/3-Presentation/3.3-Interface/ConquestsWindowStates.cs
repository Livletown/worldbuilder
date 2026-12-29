// ConquestsWindowStates.cs (subset 3.3 Interface)
//
// WHAT: another part of the ConquestsWindow class ("partial class"): the list
// of states with what each gained and lost, for example "France +12 −3",
// and the state chosen in it, whose changes are then shown alone.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Conquests;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The list of states (see the file header).</summary>
public sealed partial class ConquestsWindow
{
    private readonly ListBox stateList = new ListBox { MaxHeight = 210 };
    private readonly List<string?> listedStates = new List<string?>();  // the IDs behind the lines; null: "All states"
    private List<string> stateWords = new List<string>();  // what the lines say
    private string? focusStateId;  // the state chosen, or null for all

    /// <summary>The list of states: "All states", then each one that gained or lost (for tests).</summary>
    internal ListBox StateList
    {
        get { return stateList; }
    }

    // One line per state that gained or lost, the largest changes first.
    private void FillStateList()
    {
        List<StateBalance> balances = new List<StateBalance>(View?.Balances ?? Array.Empty<StateBalance>());
        if (focusStateId != null && !balances.Exists(balance => balance.StateId == focusStateId))
        {
            // Still chosen, but these dates changed nothing for it: said, not silently forgotten.
            balances.Add(new StateBalance(focusStateId, Array.Empty<LandChange>(), Array.Empty<LandChange>()));
        }

        // As in FillBox: the lines are made again only when one of them would be different.
        List<string> wordsNow = View == null ? new List<string>()
            : balances.ConvertAll(balance => View.NameOf(balance.StateId) + ConquestPalette.StateColour(View, balance.StateId) + CountsOf(balance));
        listedStates.Clear();
        listedStates.Add(null);
        listedStates.AddRange(balances.ConvertAll(balance => balance.StateId));
        if (stateList.ItemsSource == null || !wordsNow.SequenceEqual(stateWords))
        {
            stateWords = wordsNow;
            List<Control> lines = new List<Control> { new TextBlock { Text = "All states" } };
            lines.AddRange(View == null ? new List<Control>() : balances.ConvertAll(balance => MakeStateLine(View, balance)));
            stateList.ItemsSource = lines;
        }

        stateList.SelectedIndex = listedStates.IndexOf(focusStateId);
    }

    // Example: "France   +12 −3   vassals +4".
    private static Control MakeStateLine(ConquestView view, StateBalance balance)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        line.Children.Add(LegendBox.ColourSquare(ConquestPalette.StateColour(view, balance.StateId)));
        TextBlock name = new TextBlock { Text = view.NameOf(balance.StateId), Margin = new Thickness(6, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(name, 1);
        line.Children.Add(name);
        TextBlock counts = new TextBlock { Text = CountsOf(balance), Margin = new Thickness(12, 0, 0, 0) };
        Grid.SetColumn(counts, 2);
        line.Children.Add(counts);
        return line;
    }

    private static string CountsOf(StateBalance balance)
    {
        string land = GainAndLoss(balance.ProvincesGained, balance.ProvincesLost);
        string vassals = GainAndLoss(balance.VassalProvincesGained, balance.VassalProvincesLost);
        if (land.Length == 0 && vassals.Length == 0)
        {
            return "no change";
        }

        return land + (land.Length > 0 && vassals.Length > 0 ? "   " : "") + (vassals.Length > 0 ? "vassals " + vassals : "");
    }

    // Example: "+12 −3"; "" for nothing at all.
    private static string GainAndLoss(int gained, int lost)
    {
        string gain = gained > 0 ? "+" + gained : "";
        string loss = lost > 0 ? "\u2212" + lost : "";  // a true minus sign, as wide as the plus
        return gain + (gain.Length > 0 && loss.Length > 0 ? " " : "") + loss;
    }

    private void PickState()
    {
        if (!filling && stateList.SelectedIndex >= 0)
        {
            focusStateId = listedStates[stateList.SelectedIndex];
            Refresh();
        }
    }
}
