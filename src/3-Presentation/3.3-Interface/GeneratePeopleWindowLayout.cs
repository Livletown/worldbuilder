// GeneratePeopleWindowLayout.cs (subset 3.3 Interface)
//
// WHAT: another part of the GeneratePeopleWindow class ("partial class"): where
// everything stands.
//   ┌ What do you start from?  [A throne] [Houses] [People] [Two people] ┐
//   │ Make [...]              │                             │
//   │ part|part|Spouses|Lives|Names │   the picture         │
//   │ the boxes of the part   │                             │
//   ├─────────────────────────┤                             │
//   │ Seed [   ] Generate  Try again                        │
//   └ message                                  Keep  Cancel ┘
//
// WHY THE PARTS ARE MADE AGAIN FOR EACH MAKER while their boxes are not: only
// the names in the row change; what was typed stays in the boxes.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The layout of the Generate people window (see the file header).</summary>
public sealed partial class GeneratePeopleWindow
{
    private const double LeftWidth = 470;

    private readonly TextBox seedBox = new TextBox { PlaceholderText = "Seed", Width = 120 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.85, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
    private readonly Button keepButton = new Button { Content = "Keep", IsEnabled = false };  // not the Enter button: adding people must be a click
    private readonly StackPanel wayLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 0, 8) };
    private readonly InfoButton wayInfo = new InfoButton();

    private Control MakeLayout()
    {
        typing.Tick += (sender, e) => GenerateFromSeedBox();
        wayLine.Children.Add(new TextBlock { Text = "Make", Width = 60, VerticalAlignment = VerticalAlignment.Center });
        wayLine.Children.Add(wayBox);
        wayLine.Children.Add(wayInfo);
        wayBox.SelectionChanged += (sender, e) =>
        {
            if (!filling && wayBox.SelectedIndex >= 0)
            {
                ChooseWay(wayBox.SelectedIndex == 1);
            }
        };

        DockPanel left = new DockPanel { Width = LeftWidth, Margin = new Thickness(0, 0, 16, 0) };
        Control seedLine = MakeSeedLine();
        DockPanel.SetDock(seedLine, Dock.Bottom);  // always in sight, below the boxes that scroll
        DockPanel.SetDock(wayLine, Dock.Top);
        left.Children.Add(seedLine);
        left.Children.Add(wayLine);
        left.Children.Add(partsHolder);  // its parts scroll, under the row of their names (SectionTabs.cs)

        // Whatever is typed or picked on the left makes the people again.
        ToolWindows.WatchEdits(partsHolder, Restart);
        session.Names.Changed += OnNamesChanged;
        Closed += (sender, e) => session.Names.Changed -= OnNamesChanged;

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        Control top = MakeStartLine();
        Control bottom = MakeBottomLine();
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        DockPanel.SetDock(left, Dock.Left);
        content.Children.Add(top);
        content.Children.Add(bottom);
        content.Children.Add(left);
        content.Children.Add(previewHolder);
        return content;
    }

    private void OnNamesChanged(object? sender, System.EventArgs e)
    {
        Restart();
    }

    // The four starts, each with its name and a few words.
    private Control MakeStartLine()
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 10) };
        line.Children.Add(new TextBlock { Text = "Start from", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        AddStart(line, GeneratorStart.Throne, "A throne", "Rulers and events between two years");
        AddStart(line, GeneratorStart.Houses, "Houses", "Dynasties, and who marries whom");
        AddStart(line, GeneratorStart.People, "People", "The relatives of people you pick");
        AddStart(line, GeneratorStart.TwoPeople, "Two people", "The ways to link them");
        return line;
    }

    private void AddStart(StackPanel line, GeneratorStart one, string name, string words)
    {
        StackPanel text = new StackPanel { Margin = new Thickness(6, 0) };
        text.Children.Add(new TextBlock { Text = name, FontWeight = FontWeight.SemiBold });
        text.Children.Add(new TextBlock { Text = words, Opacity = 0.8, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize) });
        RadioButton button = new RadioButton { Content = text, GroupName = "GeneratorStart", IsChecked = one == start };
        button.Classes.Add("tool");
        button.IsCheckedChanged += (sender, e) =>
        {
            if (button.IsChecked == true)
            {
                StartFrom(one);
            }
        };
        startButtons.Add(one, button);
        line.Children.Add(button);
    }

    // Puts the maker's parts and picture in the window.
    private void ShowMaker()
    {
        filling = true;
        startButtons[start].IsChecked = true;
        wayLine.IsVisible = start == GeneratorStart.Houses || start == GeneratorStart.People;
        wayBox.ItemsSource = start == GeneratorStart.Houses ? HouseWays : PeopleWays;
        wayBox.SelectedIndex = SecondWay ? 1 : 0;
        wayInfo.Info = start == GeneratorStart.Houses
            ? "The houses I define: you list the houses, their years and their weddings; the app makes the people. Families married at random: only how many families and how much they marry each other."
            : "The family around them: brothers, cousins, children... of each person, a few at a time. Their descendants: several generations; with two people or more, their descendants marry each other.";

        ReleaseShared();
        SectionTabs parts = new SectionTabs(shownPart, scrolls: true);
        foreach ((string name, Control[] content) in maker.Parts)
        {
            parts.Add(name, Released(content));
        }

        spouses.OfferPeopleOfTheMap(maker is not FamiliesMakerPart);
        spouses.OfferChildrenOfQueens(maker is ThroneMakerPart);
        parts.Add("Spouses", spouses);
        numbers.ShowGenerations(maker is FamiliesMakerPart);
        parts.Add("Lives", numbers);
        parts.Add("Names", LineageNumbersPanel.Line("Title of new dynasties", labelBox, "The word before their names, such as House."), nameLists);
        partsHolder.Content = parts;
        previewHolder.Content = maker.Preview;
        filling = false;
    }

    private void ReleaseShared()
    {
        Released(new Control[] { spouses, numbers, labelBox, nameLists });
    }

    // Takes controls out of the panel they were shown in: a control can only be in one.
    private static Control[] Released(Control[] controls)
    {
        foreach (Control control in controls)
        {
            (control.Parent as Panel)?.Children.Remove(control);
        }

        return controls;
    }

    private Control MakeSeedLine()
    {
        Button generate = new Button { Content = "Generate" };
        ToolTip.SetTip(generate, "Make the people of the seed in the box.");
        generate.Click += (sender, e) => GenerateFromSeedBox();
        Button again = new Button { Content = UiIcon.WithWords("Dice", "Try again") };
        ToolTip.SetTip(again, "Other people for the same choices.");
        again.Click += (sender, e) => TryAgain();
        seedBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;  // Enter in the seed box generates; it never keeps
                GenerateFromSeedBox();
            }
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        line.Children.Add(again);
        line.Children.Add(InfoButton.Beside(new TextBlock { Text = "Seed", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) },
            "A number that draws the people. The same seed with the same choices gives the same people again, unless the map's characters changed."));
        line.Children.Add(seedBox);
        line.Children.Add(generate);
        return line;
    }

    private Control MakeBottomLine()
    {
        ToolTip.SetTip(keepButton, "Add these people to the map, as one step (Ctrl+Z takes them all away).");
        keepButton.Click += async (sender, e) => await AskAndKeepAsync();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(keepButton);
        buttons.Children.Add(cancel);
        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Right);
        bottom.Children.Add(buttons);
        bottom.Children.Add(statusText);
        return bottom;
    }
}
