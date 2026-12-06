// StatesWindowFunctions.cs (subset 3.3 Interface)
//
// WHAT: the part of the States window ("partial class") about the selected
// state's FUNCTIONS and their holders (format 1.15, spec section 3):
//   - one block per function: its name, its number of seats, "Head of
//     state" (the ruler; one per state), "Save" and "Remove";
//   - under it, its holders, one row each: the person, "from" and "to"
//     numbers (on the history dates' scale; empty = not known), "Save" and
//     "Remove"; a click on the person opens the family tree on them;
//   - "Add holder...": choose a person; the holding starts at the date
//     shown on the map (or has no start, with the starting values shown);
//   - a red line when a function has more holders at one time than seats
//     (SeatCheck.cs; possible after a death was typed elsewhere);
//   - "New function: type a name, Enter". The first function of a state
//     is its head of state (inferred: the ruler is usually the first one
//     a worldbuilder writes down); the box beside each function moves it.
// Every button is its own command and undo step, like the rest of the window.

using System;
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
    private Control MakeFunctionsArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(new TextBlock { Text = "Functions and their holders:", FontWeight = FontWeight.SemiBold });
        CharacterBook book = session.Editor.Characters;
        List<StateFunction> functions = book.FunctionsOf(state.Id);
        if (functions.Count == 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = "None yet. The first function you add is the head of state (the ruler), for example \"King of " + state.Name + "\".",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75,
            });
        }

        foreach (StateFunction function in functions)
        {
            area.Children.Add(MakeFunctionBlock(function, book));
        }

        TextBox newFunction = new TextBox { PlaceholderText = "New function: type a name, Enter" };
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

    // One function: its fields, its holders, "Add holder...".
    private Control MakeFunctionBlock(StateFunction function, CharacterBook book)
    {
        StackPanel block = new StackPanel { Spacing = 4 };
        TextBox name = new TextBox { Text = function.Name, PlaceholderText = "Name", Width = 170 };
        TextBox seats = new TextBox { Text = function.Seats.ToString(System.Globalization.CultureInfo.InvariantCulture), Width = 44 };
        ToolTip.SetTip(seats, "Seats: how many people may hold it at the same time (2 for co-rulers, 12 for a council).");
        StackPanel fields = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        fields.Children.Add(name);
        fields.Children.Add(seats);
        fields.Children.Add(new TextBlock { Text = "seats", VerticalAlignment = VerticalAlignment.Center });
        block.Children.Add(fields);

        CheckBox head = new CheckBox { Content = "Head of state (its holders are the rulers)", IsChecked = function.IsHeadOfState };
        block.Children.Add(head);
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
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        buttons.Children.Add(save);
        buttons.Children.Add(remove);
        block.Children.Add(buttons);

        string? overfilled = SeatCheck.Problem(book, function.Id);
        if (overfilled != null)
        {
            block.Children.Add(new TextBlock { Text = overfilled, Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap });
        }

        foreach (Holding holding in HoldingsInOrder(book, function.Id))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder != null)
            {
                block.Children.Add(MakeHoldingRow(holding, holder));
            }
        }

        Button add = new Button { Content = "Add holder..." };
        ToolTip.SetTip(add, "Choose a person; they hold this function from the date shown on the map (change the numbers after).");
        add.Click += async (sender, e) => await AddHolderAsync(function);
        block.Children.Add(add);
        return new Avalonia.Controls.Border
        {
            Child = block,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
            CornerRadius = new CornerRadius(4),
        };
    }

    // One holder: the name (a click opens the family tree), then "from", "to", Save, Remove.
    private Control MakeHoldingRow(Holding holding, Character holder)
    {
        Button person = new Button
        {
            Content = holder.ShownName + "  " + holder.YearsText,
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
        };
        ToolTip.SetTip(person, "Open the family tree on this person");
        person.Click += async (sender, e) =>
        {
            await FamilyTreeWindow.ShowAsync(this, session, holder.Id);
            ShowDetails();  // the tree may have changed people (a death changes who holds what)
        };

        TextBox start = NumberBox(holding.Start, "start");
        TextBox end = NumberBox(holding.End, "end");
        Button save = new Button { Content = "Save", Padding = new Thickness(6, 0) };
        save.Click += (sender, e) =>
        {
            if (!CharacterDate.TryReadNumber(start.Text ?? "", out double? from) || !CharacterDate.TryReadNumber(end.Text ?? "", out double? to))
            {
                ShowProblem("Type numbers on the history's scale, for example 1032, or leave a box empty.");
                return;
            }

            Run(new ChangeHoldingCommand(holding with { Start = from, End = to }));
        };
        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 0) };
        remove.Click += (sender, e) => Run(new RemoveHoldingCommand(holding.Id));

        StackPanel numbers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        numbers.Children.Add(new TextBlock { Text = "from", VerticalAlignment = VerticalAlignment.Center });
        numbers.Children.Add(start);
        numbers.Children.Add(new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center });
        numbers.Children.Add(end);
        numbers.Children.Add(save);
        numbers.Children.Add(remove);
        StackPanel row = new StackPanel { Spacing = 2, Margin = new Thickness(8, 2, 0, 2) };
        row.Children.Add(person);
        row.Children.Add(numbers);
        return row;
    }

    private static TextBox NumberBox(double? number, string placeholder)
    {
        TextBox box = new TextBox
        {
            Text = number == null ? "" : CharacterDate.NumberText(number.Value),
            PlaceholderText = placeholder,
            Width = 70,
        };
        ToolTip.SetTip(box, "A number on the history dates' scale; empty when not known. The end is excluded: a holding to 1050 ends as the next one starts at 1050.");
        return box;
    }

    // "Add holder...": choose a person; the holding starts at the date shown.
    private async System.Threading.Tasks.Task AddHolderAsync(StateFunction function)
    {
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        List<CharacterRow> rows = CharacterListing.RowsOf(session.Editor.Characters, shown);
        if (rows.Count == 0)
        {
            ShowProblem("This map has no characters yet: add some with Map > Characters...");
            return;
        }

        string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Who holds " + function.ShownName + "?", rows);
        if (chosen != null)
        {
            Run(new AddHoldingCommand(new Holding(StableIds.NewHoldingId(), chosen, function.Id) { Start = shown }));
        }
    }

    // A function's holdings, earliest start first (no start = first), then in the order they were made.
    private static List<Holding> HoldingsInOrder(CharacterBook book, string functionId)
    {
        List<Holding> list = book.HoldingsOf(functionId);
        List<Holding> sorted = new List<Holding>(list);
        sorted.Sort((a, b) =>
        {
            double first = a.Start ?? double.NegativeInfinity;
            double second = b.Start ?? double.NegativeInfinity;
            return first != second ? first.CompareTo(second) : list.IndexOf(a).CompareTo(list.IndexOf(b));
        });
        return sorted;
    }
}
