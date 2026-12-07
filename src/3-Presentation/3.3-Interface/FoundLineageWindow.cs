// FoundLineageWindow.cs (subset 3.3 Interface)
//
// WHAT: the window of "Found a new lineage from these two" (spec 1.4),
// opened from a lineage in the Lineages window:
//   - the new lineage's name and label ("House" unless changed);
//   - its older lineages: the lineage it was opened from, and an optional
//     second one ("Choose..."); with only the first, the new lineage is a
//     branch, with both, a house born of two lineages;
//   - the people who move into it: "Add person...", "Add person and their
//     descendants..." (children by birth, at any depth: a new house usually
//     takes its founder's whole family; descendants in another lineage, such
//     as a daughter's children in their father's house, are left out), and
//     "Remove" for each.
// "Found" gives the command (one undo step); "Cancel" gives nothing.
//
// WHY A SMALL WINDOW: the founding needs several answers at once (a name,
// a second lineage, people), and nothing may change before all are given.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Asks how to found a new lineage (see the file header).</summary>
public sealed class FoundLineageWindow : Window
{
    private readonly EditingSession session;
    private readonly Lineage first;
    private readonly TextBox nameBox = new TextBox { PlaceholderText = "Name of the new lineage" };
    private readonly TextBox labelBox = new TextBox { Text = "House", Width = 200 };
    private readonly StackPanel secondLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly StackPanel peopleList = new StackPanel { Spacing = 2 };
    private readonly TextBlock problemText = new TextBlock { Foreground = Brushes.DarkRed, TextWrapping = TextWrapping.Wrap };
    private readonly List<string> memberIds = new List<string>();
    private string? secondId;
    private FoundLineageCommand? result;

    private FoundLineageWindow(EditingSession session, Lineage first)
    {
        this.session = session;
        this.first = first;
        Title = "Found a new lineage from " + first.FullName;
        Width = 560;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        StackPanel form = new StackPanel { Spacing = 6 };
        form.Children.Add(nameBox);
        form.Children.Add(Line("Label", labelBox));
        form.Children.Add(Line("Comes from", new TextBlock { Text = first.FullName, VerticalAlignment = VerticalAlignment.Center }));
        form.Children.Add(secondLine);
        form.Children.Add(new TextBlock { Text = "People who move into it", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        form.Children.Add(peopleList);
        form.Children.Add(MakePeopleButtons());
        form.Children.Add(problemText);

        Button found = new Button { Content = "Found", IsDefault = true };
        found.Click += (sender, e) => Found();
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(found);
        buttons.Children.Add(cancel);
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        content.Children.Add(buttons);
        content.Children.Add(new ScrollViewer { Content = form });
        Content = content;
        Opened += (sender, e) => nameBox.Focus();
        ShowSecond();
        ShowPeople();
    }

    /// <summary>The people chosen so far, in the order they were added (for the tests).</summary>
    public IReadOnlyList<string> MemberIds
    {
        get { return memberIds; }
    }

    /// <summary>Opens the window and waits for an answer.</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="firstId">The lineage the new one comes from.</param>
    /// <returns>The command to run, or null when cancelled (or the lineage no longer exists).</returns>
    public static async Task<FoundLineageCommand?> AskAsync(Window owner, EditingSession session, string firstId)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        Lineage? first = session.Editor.Characters.FindLineage(firstId);
        if (first == null)
        {
            return null;
        }

        FoundLineageWindow window = new FoundLineageWindow(session, first);
        await ToolWindows.AskAsync(window, owner);
        return window.result;
    }

    /// <summary>
    /// Adds a person, and when asked their descendants by birth at any depth
    /// (each person once). Only descendants in the person's own lineage, or
    /// in none, are taken: a daughter's children who belong to their
    /// father's house stay in it (review finding). Public for the tests.
    /// </summary>
    /// <param name="characterId">The person.</param>
    /// <param name="withDescendants">True to add their children, grandchildren... too.</param>
    public void AddPeople(string characterId, bool withDescendants)
    {
        CharacterBook book = session.Editor.Characters;
        string? foundersLineage = book.Find(characterId)?.LineageId;
        Queue<string> waiting = new Queue<string>();
        waiting.Enqueue(characterId);
        while (waiting.Count > 0)
        {
            string id = waiting.Dequeue();
            if (memberIds.Contains(id) || book.Find(id) == null)
            {
                continue;
            }

            memberIds.Add(id);
            if (withDescendants)
            {
                foreach (Character child in book.ChildrenOf(id, false))
                {
                    if (child.LineageId == null || child.LineageId == foundersLineage)
                    {
                        waiting.Enqueue(child.Id);
                    }
                }
            }
        }

        ShowPeople();
    }

    /// <summary>Sets the second older lineage, or null for none (public for the tests).</summary>
    /// <param name="lineageId">The lineage's ID, or null.</param>
    public void SetSecond(string? lineageId)
    {
        secondId = lineageId;
        ShowSecond();
    }

    /// <summary>Checks the answers and, when they are right, keeps the command and closes (public for the tests).</summary>
    /// <param name="name">The name to use instead of the box's text, or null for the box's.</param>
    public void Found(string? name = null)
    {
        string chosenName = (name ?? nameBox.Text ?? "").Trim();
        if (chosenName.Length == 0)
        {
            problemText.Text = "Give the new lineage a name.";
            return;
        }

        Lineage lineage = new Lineage(StableIds.NewLineageId(), chosenName, LineagesWindow.NewColour(session.Editor.Characters))
        {
            Label = labelBox.Text ?? "",
            FirstParentId = first.Id,
            SecondParentId = secondId,
            Rule = first.Rule,
        };
        result = new FoundLineageCommand(lineage, memberIds);
        Close();
    }

    // "Second: Iso [Choose...] [None]".
    private void ShowSecond()
    {
        secondLine.Children.Clear();
        secondLine.Children.Add(new TextBlock { Text = "and from", Width = 90, VerticalAlignment = VerticalAlignment.Center });
        Lineage? second = session.Editor.Characters.FindLineage(secondId);
        secondLine.Children.Add(new TextBlock { Text = second?.FullName ?? "no second lineage (a branch)", Opacity = second == null ? 0.6 : 1, VerticalAlignment = VerticalAlignment.Center });
        Button choose = new Button { Content = "Choose..." };
        choose.Click += async (sender, e) =>
        {
            List<CharacterRow> rows = LineageListing.RowsWithout(session.Editor.Characters, first.Id);
            string? chosen = await CharacterChooserWindow.ChooseAsync(this, "The second lineage the new one comes from", rows, "lineage");
            if (chosen != null)
            {
                SetSecond(chosen);
            }
        };
        secondLine.Children.Add(choose);
        if (second != null)
        {
            Button none = new Button { Content = "None" };
            none.Click += (sender, e) => SetSecond(null);
            secondLine.Children.Add(none);
        }
    }

    private Control MakePeopleButtons()
    {
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Button one = new Button { Content = "Add person..." };
        one.Click += async (sender, e) => await ChoosePerson(false);
        Button family = new Button { Content = "Add person and their descendants..." };
        family.Click += async (sender, e) => await ChoosePerson(true);
        buttons.Children.Add(one);
        buttons.Children.Add(family);
        return buttons;
    }

    private async Task ChoosePerson(bool withDescendants)
    {
        List<CharacterRow> rows = CharacterListing.RowsOf(session.Editor.Characters, CharactersWindow.ShownNumber(session.Editor));
        rows.RemoveAll(row => memberIds.Contains(row.Id));
        string? chosen = await CharacterChooserWindow.ChooseAsync(this, withDescendants ? "Who founds the new lineage (with their descendants)?" : "Who moves into the new lineage?", rows);
        if (chosen != null)
        {
            AddPeople(chosen, withDescendants);
        }
    }

    // One line per person chosen, with "Remove".
    private void ShowPeople()
    {
        peopleList.Children.Clear();
        if (memberIds.Count == 0)
        {
            peopleList.Children.Add(new TextBlock { Text = "nobody yet (people can also join later)", Opacity = 0.6 });
        }

        foreach (string id in memberIds)
        {
            Character? person = session.Editor.Characters.Find(id);
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(new TextBlock { Text = person == null ? id : person.ShownName + (person.YearsText.Length > 0 ? " (" + person.YearsText + ")" : ""), VerticalAlignment = VerticalAlignment.Center });
            Button remove = new Button { Content = "Remove" };
            remove.Click += (sender, e) =>
            {
                memberIds.Remove(id);
                Avalonia.Threading.Dispatcher.UIThread.Post(ShowPeople);
            };
            line.Children.Add(remove);
            peopleList.Children.Add(line);
        }
    }

    private static Control Line(string label, Control control)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 90, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(control);
        return line;
    }
}
