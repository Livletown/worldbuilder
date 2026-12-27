// StatesWindowFunctions.cs (subset 3.3 Interface)
//
// WHAT: the part of the States window ("partial class") about the selected
// state's FUNCTIONS (format 1.15, spec section 3). It only sums them up:
//   - one line per function: its name ("head of state" for the ruler's),
//     its number of holders and who holds it at the date shown; a click
//     on the line opens the Functions window on that function;
//   - "Functions...": opens the Functions window (FunctionsWindow.cs),
//     where functions, holders and their dates are edited;
//   - "New function: type a name, Enter", kept here so that a state's
//     first function (its head of state, inferred: the ruler is usually
//     the first one a worldbuilder writes down) is quick to make.
//
// WHY ONLY A SUMMARY: a kingdom may have 100 kings; their table did not
// fit in this narrow side, which also holds flags, links and relations.
// The project owner chose a window of its own for them (2026-12-07).

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The functions part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    // The Functions window opened from here, if still open: a second click
    // brings it to the front instead of opening another one.
    private FunctionsWindow? functionsWindow;

    private Control MakeFunctionsArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Offices and their holders", FontWeight = FontWeight.SemiBold });
        CharacterBook book = session.Editor.Characters;
        List<StateFunction> functions = book.FunctionsOf(state.Id);
        if (functions.Count == 0)
        {
            area.Children.Add(InfoButton.Line("None yet: type one below.", "The first office you add is the head of state (the ruler), for example \"King of " + state.Name + "\".", 0.75));
        }

        double? shown = CharactersWindow.ShownNumber(session.Editor);
        foreach (StateFunction function in functions)
        {
            area.Children.Add(MakeFunctionSummary(state, function, book, shown));
        }

        Button open = new Button { Content = "Offices..." };
        ToolTip.SetTip(open, "Opens the Offices window: every office of this state, its holders in a table, and the date generator.");
        open.Click += (sender, e) => OpenFunctions(state, null);
        area.Children.Add(open);

        TextBox newFunction = new TextBox { PlaceholderText = "New office: type a name, Enter" };
        newFunction.KeyDown += (sender, e) =>
        {
            string name = (newFunction.Text ?? "").Trim();
            if (e.Key == Avalonia.Input.Key.Enter && name.Length > 0)
            {
                e.Handled = true;
                bool head = session.Editor.Characters.HeadOf(state.Id) == null;
                Run(new AddFunctionCommand(new StateFunction(StableIds.NewFunctionId(), state.Id, name) { IsHeadOfState = head }));
            }
        };
        area.Children.Add(newFunction);
        return area;
    }

    // A council of forty would fill the window with names: above this, only their number is written.
    private const int MostNamesInSummary = 3;

    // "King of Runios (head of state), 100 holders, now Hugh"; a click opens the Functions window on it.
    // "Now" is the date shown.
    private Button MakeFunctionSummary(PoliticalState state, StateFunction function, CharacterBook book, double? shown)
    {
        int count = book.HoldingsOf(function.Id).Count;
        string text = function.ShownName + (function.IsHeadOfState ? " (head of state)" : "") + ", "
            + count + (count == 1 ? " holder" : " holders");
        if (shown != null)
        {
            List<Character> now = book.HoldersAt(function.Id, shown.Value);
            text += now.Count == 0 ? ", nobody now"
                : now.Count > MostNamesInSummary ? ", " + now.Count + " now"
                : ", now " + string.Join(", ", now.ConvertAll(person => book.WholeNameOf(person, function.Id)));
        }

        Button line = new Button
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ToolTip.SetTip(line, "Open the Offices window on this office");
        line.Click += (sender, e) => OpenFunctions(state, function.Id);
        return line;
    }

    // Opens the Functions window, or brings the open one to the front (for the state now selected).
    private void OpenFunctions(PoliticalState state, string? functionId)
    {
        if (functionsWindow != null && functionsWindow.StateId == state.Id)
        {
            if (functionId != null)
            {
                functionsWindow.ShowFunctionOf(functionId);
            }

            functionsWindow.Activate();
            return;
        }

        functionsWindow?.Close();  // it shows another state
        FunctionsWindow opened = FunctionsWindow.Open(this, session, state.Id, state.Name, functionId, status);
        opened.Closed += (sender, e) =>
        {
            if (functionsWindow == opened)
            {
                functionsWindow = null;
            }
        };
        functionsWindow = opened;
    }
}
