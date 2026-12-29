// ConquestsWindowChoices.cs (subset 3.3 Interface)
//
// WHAT: another part of the ConquestsWindow class ("partial class"): lays out
// the window, and holds its choices: the colours, the kinds of change, the
// fronts and arrows, and which relations between states are wars.
//
// WHY WARS ARE ASKED FOR: the kinds of relation are the user's own words
// ("War", "Guerre", "Feud"...). The app ticks those whose name looks like a war
// (WarList.GuessWarKinds, subset 1.27); a wrong guess is corrected by a tick.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The layout and the choices of the Conquests window (see the file header).</summary>
public sealed partial class ConquestsWindow
{
    private const string ColoursHelp =
        "Who gained it: the colour of the state that gained the land, with stripes of the one that lost it. A new vassal has stripes of its own colour in its overlord's.\n"
        + "How: one colour per kind of change.\n"
        + "When: from pale yellow for the first changes to dark red for the last ones.\n"
        + "Land without a change stays pale.";

    private const string KindsHelp =
        "Conquered in a war: since the date before, a war was fought with its owner, or with its owner's overlord (written in the relations of states).\n"
        + "Annexed whole: taken with everything its state still had; that state has no land left.\n"
        + "Gained without a war: no war was written. Sold, inherited, or a war missing from the relations.\n"
        + "Became a vassal, changed overlord: the land keeps its holder, whose overlord changed.\n"
        + "Became independent: left its overlord, or broke away as a state of its own.\n"
        + "Replaced by a new state: the state before vanished and a new one holds the land.";

    private const string FrontsHelp =
        "The thick line is the border between two enemies at the second date, or at the last date of their war; its teeth point where the attacker went. "
        + "The dashed line is their border before the war, or at the first date when the war was already going on. The arrows go from one to the other.\n"
        + "All is worked out from the dates of the map: land taken in a war must be given at a date of that war, or at the next one.\n"
        + "Each date between: the thin dashed lines are the border at every date in between.\n"
        + "Without a war too: also a front between states that took land from each other with no war written.";

    private const string WarsHelp =
        "A front needs a war between the two states: World > States... > Relations. Tick here the kinds of relation that are wars; those whose name looks like one are ticked already.";

    private readonly TextBlock statesLabel = new TextBlock { Text = "States of", VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox colourBox = new ComboBox
    {
        ItemsSource = new[] { "Who gained it", "How", "When" }, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    private readonly StackPanel kindsArea = new StackPanel { Spacing = 2 };
    private readonly CheckBox frontCheck = new CheckBox { Content = "Front lines", IsChecked = true };
    private readonly CheckBox arrowCheck = new CheckBox { Content = "Arrows", IsChecked = true };
    private readonly CheckBox stepsCheck = new CheckBox { Content = "Each date between" };
    private readonly CheckBox withoutWarCheck = new CheckBox { Content = "Without a war too" };
    private readonly WrapPanel warKindsArea = new WrapPanel();
    private readonly HashSet<LandChangeKind> hiddenKinds = new HashSet<LandChangeKind>();
    private readonly HashSet<string> warKinds = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> knownRelationKinds = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>The list "Colours" (for tests).</summary>
    internal ComboBox ColourBox
    {
        get { return colourBox; }
    }

    /// <summary>The ticks of the fronts: front lines, arrows, each date between, without a war too (for tests).</summary>
    internal IReadOnlyList<CheckBox> FrontChecks
    {
        get { return new[] { frontCheck, arrowCheck, stepsCheck, withoutWarCheck }; }
    }

    /// <summary>One tick per kind of change found (for tests).</summary>
    internal StackPanel KindsArea
    {
        get { return kindsArea; }
    }

    /// <summary>One tick per kind of relation (for tests).</summary>
    internal WrapPanel WarKindsArea
    {
        get { return warKindsArea; }
    }

    private void ConnectChoices()
    {
        colourBox.SelectionChanged += (sender, e) => RefreshUnlessFilling();
        foreach (CheckBox check in FrontChecks)
        {
            check.IsCheckedChanged += (sender, e) => RefreshUnlessFilling();
        }
    }

    private void RefreshUnlessFilling()
    {
        if (!filling)
        {
            Refresh();
        }
    }

    private ConquestChoices ChoicesNow()
    {
        return new ConquestChoices(statesId, fromDateId)
        {
            ColourBy = (ConquestColours)colourBox.SelectedIndex,  // the box lists them in the order of the enum
            FocusStateId = focusStateId,
            HiddenKinds = new List<LandChangeKind>(hiddenKinds),
            WarKindIds = new List<string>(warKinds),
            ShowFronts = frontCheck.IsChecked == true,
            ShowArrows = arrowCheck.IsChecked == true,
            ShowSteps = frontCheck.IsChecked == true && stepsCheck.IsChecked == true,
            FrontsWithoutWar = withoutWarCheck.IsChecked == true,
        };
    }

    // One tick per kind of change found between the two dates, with its colour and its number of provinces.
    private void FillKinds()
    {
        kindsArea.Children.Clear();
        foreach (LandChangeKind kind in LandChangeKinds.All)
        {
            int count = 0;
            foreach (LandChange change in View?.Changes ?? Array.Empty<LandChange>())
            {
                count += change.Kind == kind ? 1 : 0;
            }

            if (count > 0 || hiddenKinds.Contains(kind))
            {
                kindsArea.Children.Add(MakeKindCheck(kind, count));
            }
        }
    }

    private CheckBox MakeKindCheck(LandChangeKind kind, int count)
    {
        StackPanel words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        words.Children.Add(LegendBox.ColourSquare(LandChangeKinds.ColourOf(kind)));
        words.Children.Add(new TextBlock { Text = LandChangeKinds.NameOf(kind) + " (" + count + ")" });
        CheckBox check = new CheckBox { Content = words, IsChecked = !hiddenKinds.Contains(kind), MinHeight = 0 };
        check.IsCheckedChanged += (sender, e) =>
        {
            if (check.IsChecked == true)
            {
                hiddenKinds.Remove(kind);
            }
            else
            {
                hiddenKinds.Add(kind);
            }

            RefreshLater();
        };
        return check;
    }

    // One tick per kind of relation. A kind met for the first time is ticked when its name looks like a war.
    private void FillWarKinds()
    {
        CharacterBook book = session.Editor.Characters;
        List<string> guessed = WarList.GuessWarKinds(book);
        warKindsArea.Children.Clear();
        foreach (RelationKind kind in book.RelationKinds)
        {
            if (knownRelationKinds.Add(kind.Id) && guessed.Contains(kind.Id))
            {
                warKinds.Add(kind.Id);
            }

            warKindsArea.Children.Add(MakeWarKindCheck(kind));
        }

        if (book.RelationKinds.Count == 0)
        {
            warKindsArea.Children.Add(new TextBlock { Text = "No relation between states yet.", Opacity = 0.75 });
        }
    }

    private CheckBox MakeWarKindCheck(RelationKind kind)
    {
        // A text block, not a plain text: in a plain text, "_" would mark a shortcut letter.
        CheckBox check = new CheckBox
        {
            Content = new TextBlock { Text = kind.Name.Length > 0 ? kind.Name : "(no name)" },
            IsChecked = warKinds.Contains(kind.Id), Margin = new Thickness(0, 0, 14, 0),
        };
        check.IsCheckedChanged += (sender, e) =>
        {
            if (check.IsChecked == true)
            {
                warKinds.Add(kind.Id);
            }
            else
            {
                warKinds.Remove(kind.Id);
            }

            RefreshLater();
        };
        return check;
    }

    // The ticks above are made again at each refresh: a box must not be thrown away while it handles its own click.
    private void RefreshLater()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (IsVisible)
            {
                Refresh();
            }
        });
    }

    private Control MakeContent()
    {
        StackPanel all = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 14, 0) };  // room for the scroll bar
        all.Children.Add(MakeTopGrid());
        all.Children.Add(problemText);
        all.Children.Add(Heading("States", "What each state gained and lost, in provinces. Vassals: the land of states that came under it, or left it. A click on a state shows its changes alone, over its land of before."));
        all.Children.Add(stateList);
        all.Children.Add(Heading("Kinds of change", KindsHelp));
        all.Children.Add(kindsArea);
        all.Children.Add(Heading("Fronts", FrontsHelp));
        WrapPanel fronts = new WrapPanel();
        foreach (CheckBox check in FrontChecks)
        {
            check.Margin = new Thickness(0, 0, 14, 0);
            fronts.Children.Add(check);
        }

        all.Children.Add(fronts);
        all.Children.Add(InfoButton.Line("Relations that are wars", WarsHelp));
        all.Children.Add(warKindsArea);
        all.Children.Add(Heading("In words", ""));
        all.Children.Add(detailsText);  // ConquestsWindowDetails.cs

        Button close = new Button { Content = "Close", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        close.Click += (sender, e) => Close();
        ToolTip.SetTip(close, "Back to the ordinary map mode");
        DockPanel content = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(close, Dock.Bottom);
        content.Children.Add(close);
        content.Children.Add(new ScrollViewer { Content = all });
        return content;
    }

    // The boxes at the top, each with its label on the left and its "i" on the right.
    private Grid MakeTopGrid()
    {
        Grid grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), RowSpacing = 6, ColumnSpacing = 8 };
        AddRow(grid, new TextBlock { Text = "From", VerticalAlignment = VerticalAlignment.Center }, fromBox, "");
        AddRow(grid, new TextBlock { Text = "To", VerticalAlignment = VerticalAlignment.Center }, toBox, DatesHelp);
        AddRow(grid, new TextBlock { Text = "Colours", VerticalAlignment = VerticalAlignment.Center }, colourBox, ColoursHelp);
        AddRow(grid, statesLabel, statesBox, "");
        return grid;
    }

    private static void AddRow(Grid grid, Control label, Control box, string info)
    {
        int row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Control[] cells = { label, box, new InfoButton(info) };  // without an explanation, the "i" hides itself
        for (int column = 0; column < cells.Length; column++)
        {
            Grid.SetRow(cells[column], row);
            Grid.SetColumn(cells[column], column);
            grid.Children.Add(cells[column]);
        }
    }

    private static Control Heading(string words, string info)
    {
        return InfoButton.Beside(new TextBlock { Text = words, Classes = { "heading" } }, info);
    }
}
