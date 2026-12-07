// FunctionsWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Functions" window of one state (format 1.15), opened by
// "Functions..." in the States window. It is built for long lists: a
// kingdom may have 100 kings (the project owner chose this layout on
// 2026-12-07, among four).
//   - on the left, the state's functions, each with its number of
//     holders; one is shown at a time; under the list, a box to add one;
//   - on the right, the chosen function: its name, seats and "Head of
//     state" (and "Parliament view..." for several seats, 0.42.0), then a TABLE of its holders, one line each, that can be
//     searched by name, narrowed to the years between two numbers, and
//     sorted by clicking a column title (FunctionsWindowHolders.cs);
//   - under the table: "Add holder...", and the date generator, "Generate
//     all dates" with its "until death" tick (FunctionsWindowDates.cs).
//
// Every button runs its command at once, one undo step each, like the
// States window; the map behind shows the result straight away.
//
// THE WINDOW DOES NOT BLOCK THE APP (the owner's wish, 2026-12-07): it is
// opened with Show, not ShowDialog, so the map and the other windows stay
// usable while it is open. It therefore follows every change of the
// characters, wherever it comes from (Ctrl+Z in the main window, a death
// typed in the Characters window), through MapEditor.CharactersChanged,
// and lets go of that event when it closes. Each refresh redraws the table
// from the map: a number typed in a line but not saved is lost when
// something else changes (inferred acceptable: "Save" is on the same line).
// Ctrl+Z and Ctrl+Y work in it as in the main window.
//
// WHY A WINDOW OF ITS OWN: the States window's right side is narrow and
// holds many other parts (flags, links, relations...); a table of 100
// people there made it hard to use. The States window now only sums the
// functions up (StatesWindowFunctions.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Functions window of one state (see the file header).</summary>
public sealed partial class FunctionsWindow : Window
{
    private readonly EditingSession session;
    private readonly string stateId;
    private readonly Action<string> status;
    private readonly ListBox functionList = new ListBox();
    private readonly DockPanel right = new DockPanel { Margin = new Thickness(12, 0, 0, 0) };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap };
    private string? shownFunctionId;
    private bool fillingList;  // true while the list is refilled: its selection events are not the user's

    private FunctionsWindow(EditingSession session, string stateId, string stateName, Action<string> status)
    {
        this.session = session;
        this.stateId = stateId;
        this.status = status;
        Title = "Functions: " + stateName;
        Width = 980;
        Height = 700;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        functionList.SelectionChanged += (sender, e) =>
        {
            if (!fillingList && functionList.SelectedItem is ListBoxItem item && item.Tag is string id && id != shownFunctionId)
            {
                shownFunctionId = id;
                ResetTableChoices();  // FunctionsWindowHolders.cs: a new function starts with no search
                ShowFunction();
            }
        };
        Content = MakeLayout(stateName);

        // Follow every change of the characters while open (see the file header).
        EventHandler follow = (sender, e) => Dispatcher.UIThread.Post(() => Refresh());
        session.Editor.CharactersChanged += follow;
        Closed += (sender, e) => session.Editor.CharactersChanged -= follow;
        KeyDown += OnUndoKeys;
    }

    /// <summary>Opens the window beside the others (it does not block them) and returns at once.</summary>
    /// <param name="owner">The window it belongs to (the States window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="stateId">The state whose functions are shown.</param>
    /// <param name="stateName">The state's name, for the title.</param>
    /// <param name="functionId">The function shown at first, or null for the state's first one.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown.</returns>
    public static FunctionsWindow Open(Window owner, EditingSession session, string stateId, string stateName, string? functionId,
        Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        FunctionsWindow window = new FunctionsWindow(session, stateId, stateName, status);
        window.shownFunctionId = functionId;
        window.Refresh();
        window.Show(owner);
        return window;
    }

    /// <summary>The ID of the state whose functions are shown.</summary>
    public string StateId
    {
        get { return stateId; }
    }

    /// <summary>The ID of the function shown on the right, or null when the state has none.</summary>
    public string? ShownFunctionId
    {
        get { return shownFunctionId; }
    }

    /// <summary>Shows another function of the state, as a click in the list does.</summary>
    /// <param name="functionId">The function's ID.</param>
    public void ShowFunctionOf(string functionId)
    {
        shownFunctionId = functionId;
        ResetTableChoices();
        Refresh();
    }

    // The list (with the new-function box) on the left, the function on the right, Close at the bottom.
    private Control MakeLayout(string stateName)
    {
        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        close.Click += (sender, e) => Close();

        DockPanel left = new DockPanel { Width = 250 };
        TextBlock title = new TextBlock { Text = "Functions of " + stateName + ":", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
        DockPanel.SetDock(title, Dock.Top);
        left.Children.Add(title);
        TextBox newFunction = MakeNewFunctionBox();
        DockPanel.SetDock(newFunction, Dock.Bottom);
        left.Children.Add(newFunction);
        left.Children.Add(functionList);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(close, Dock.Bottom);
        content.Children.Add(close);
        DockPanel.SetDock(left, Dock.Left);
        content.Children.Add(left);
        content.Children.Add(right);
        return content;
    }

    // "New function: type a name, Enter". The first function of a state is its head (as in the States window before).
    private TextBox MakeNewFunctionBox()
    {
        TextBox box = new TextBox { PlaceholderText = "New function: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
        box.KeyDown += (sender, e) =>
        {
            string name = (box.Text ?? "").Trim();
            if (e.Key == Avalonia.Input.Key.Enter && name.Length > 0)
            {
                e.Handled = true;
                bool head = session.Editor.Characters.HeadOf(stateId) == null;
                StateFunction function = new StateFunction(StableIds.NewFunctionId(), stateId, name) { IsHeadOfState = head };
                shownFunctionId = function.Id;
                ResetTableChoices();
                Run(new AddFunctionCommand(function));
                box.Text = "";
            }
        };
        return box;
    }

    // Refills the list and the right side from the map as it is now.
    private void Refresh(string? problem = null)
    {
        CharacterBook book = session.Editor.Characters;
        List<StateFunction> functions = book.FunctionsOf(stateId);
        if (shownFunctionId == null || book.FindFunction(shownFunctionId) == null)
        {
            shownFunctionId = functions.Count > 0 ? functions[0].Id : null;
        }

        fillingList = true;
        List<ListBoxItem> items = new List<ListBoxItem>();
        foreach (StateFunction function in functions)
        {
            int count = book.HoldingsOf(function.Id).Count;
            string text = (function.IsHeadOfState ? "♛ " : "") + function.ShownName + "  (" + count + (count == 1 ? " holder)" : " holders)");
            items.Add(new ListBoxItem { Content = text, Tag = function.Id });
        }

        functionList.ItemsSource = items;
        functionList.SelectedItem = items.Find(item => (string)item.Tag! == shownFunctionId);
        fillingList = false;
        ShowFunction(problem);
    }

    // Runs a command and says how it went; true when it was done.
    private bool Run(ICharacterCommand command)
    {
        CommandResult result = session.Editor.Execute(command);
        status(result.WasDone ? command.Name + ": done (Ctrl+Z to undo)." : command.Name + ": " + result.RefusalReason);

        // A change done refreshes the window through CharactersChanged (see
        // the constructor); a refusal changes nothing, so it is only shown.
        if (!result.WasDone)
        {
            ShowProblem(result.RefusalReason ?? "");
        }

        return result.WasDone;
    }

    // Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes the last step of the
    // map, as in the main window (CharactersWindowFields.cs does the same);
    // the window follows through CharactersChanged.
    private void OnUndoKeys(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (Avalonia.Input.KeyModifiers.Control | Avalonia.Input.KeyModifiers.Meta)) != 0;
        bool shift = (e.KeyModifiers & Avalonia.Input.KeyModifiers.Shift) != 0;
        if (!command || (e.Key != Avalonia.Input.Key.Z && e.Key != Avalonia.Input.Key.Y))
        {
            return;
        }

        e.Handled = true;
        bool redo = e.Key == Avalonia.Input.Key.Y || shift;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        status(name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name);
    }

    // Says what is wrong above the table (a refused command, a wrong number).
    private void ShowProblem(string problem)
    {
        problemText.Text = problem;
    }

    // The right side: the function's fields, then its holders (FunctionsWindowHolders.cs).
    private void ShowFunction(string? problem = null)
    {
        right.Children.Clear();
        problemText.Text = problem ?? "";
        StateFunction? function = shownFunctionId == null ? null : session.Editor.Characters.FindFunction(shownFunctionId);
        if (function == null)
        {
            right.Children.Add(new TextBlock
            {
                Text = "This state has no function yet. Type one under the list: the first is the head of state (the ruler), for example \"King\".",
                TextWrapping = TextWrapping.Wrap,
            });
            return;
        }

        StackPanel top = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 6) };
        top.Children.Add(MakeFunctionFields(function));
        string? overfilled = SeatCheck.Problem(session.Editor.Characters, function.Id);
        if (overfilled != null)
        {
            top.Children.Add(new TextBlock { Text = overfilled, Classes = { "problem" }, TextWrapping = TextWrapping.Wrap });
        }

        // The problem line is kept from one redraw to the next: take it out of the old one first.
        (problemText.Parent as Panel)?.Children.Remove(problemText);
        top.Children.Add(problemText);
        DockPanel.SetDock(top, Dock.Top);
        right.Children.Add(top);
        AddHoldersTable(function);  // FunctionsWindowHolders.cs
    }

    // Name, seats, "Head of state", Save and Remove function, on one line.
    private Control MakeFunctionFields(StateFunction function)
    {
        TextBox name = new TextBox { Text = function.Name, PlaceholderText = "Name", Width = 200 };
        TextBox seats = new TextBox { Text = function.Seats.ToString(System.Globalization.CultureInfo.InvariantCulture), Width = 44 };
        ToolTip.SetTip(seats, "Seats: how many people may hold it at the same time (2 for co-rulers, 12 for a council).");
        CheckBox head = new CheckBox { Content = "Head of state", IsChecked = function.IsHeadOfState };
        ToolTip.SetTip(head, "Its holders are the state's rulers (one head-of-state function per state).");
        Button save = new Button { Content = "Save" };
        save.Click += (sender, e) =>
        {
            if (!int.TryParse((seats.Text ?? "").Trim(), out int count) || count < 1)
            {
                ShowProblem("Seats must be a whole number, 1 or more.");
                return;
            }

            Run(new ChangeFunctionCommand(function with { Name = (name.Text ?? "").Trim(), Seats = count, IsHeadOfState = head.IsChecked == true }));
        };
        Button remove = new Button { Content = "Remove function" };
        ToolTip.SetTip(remove, "Removes the function and its holders' dates. Ctrl+Z brings them back.");
        remove.Click += (sender, e) => Run(new RemoveFunctionCommand(function.Id));
        List<Control> parts = new List<Control> { name, seats, new TextBlock { Text = "seats", VerticalAlignment = VerticalAlignment.Center }, head, save, remove };
        if (function.Seats > 1)
        {
            // 0.42.0: the seats drawn as a parliament (ParliamentWindow.cs).
            Button parliament = new Button { Content = "Parliament view..." };
            parliament.Click += (sender, e) => ParliamentWindow.Open(this, session, function.Id, status);
            parts.Add(parliament);
        }

        WrapPanel fields = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (Control part in parts)
        {
            part.Margin = new Thickness(0, 0, 8, 4);
            fields.Children.Add(part);
        }

        return fields;
    }
}
