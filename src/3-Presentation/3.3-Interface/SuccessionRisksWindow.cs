// SuccessionRisksWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Succession risks" window (World menu, 0.85.0, the project owner's
// request): the foreign inheritances and succession crises of the whole map.
//   - at the top, which successions to look at and under which law
//     (SuccessionRisksWindowChoices.cs);
//   - the list: one box per succession with a warning, each warning a line;
//   - under it, the line of succession of the one selected, and two buttons to
//     see its office: the family tree of its holders, or the Offices window.
// The finding is done by SuccessionCheck.cs (subset 1.17). This window only
// shows: it changes nothing on the map, so it needs no undo keys.
//
// WHY THE SEARCH RUNS BESIDE THE APP (Task.Run): a history of 2,000 reigns in one
// family of 4,000 people takes about 16 s, and the window looks again after
// every change of the people. The map and the characters it reads are never
// changed in place (each command makes new ones), so reading them there is safe.
// A search whose result is no longer wanted is stopped.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Succession risks window (see the file header).</summary>
public sealed partial class SuccessionRisksWindow : Window
{
    // How many people of a line of succession are written under the list.
    private const int MostHeirs = 5;

    // What a search reads.
    private sealed record Question(CharacterBook Book, TimedAttributes Timed, CheckChoices Choices, double? Year)
    {
        // True when the answer would be the same: painting provinces, for example, changes nothing here.
        public bool HasSameAnswerAs(Question other)
        {
            return ReferenceEquals(Book, other.Book) && Choices == other.Choices && Year == other.Year && Realms.AreSame(Timed, other.Timed);
        }
    }

    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly TextBlock countText = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    private readonly ListBox list = new ListBox();
    private readonly TextBlock lineText = new TextBlock { TextWrapping = TextWrapping.Wrap, MinHeight = 40 };
    private readonly Button treeButton = new Button { Content = "See succession", IsEnabled = false };
    private readonly Button officesButton = new Button { Content = "Offices...", IsEnabled = false };
    private List<Succession> found = new List<Succession>();
    private Question? answered;  // the question whose result is shown
    private Question? asked;     // the question of the search under way, or of the last one
    private CancellationTokenSource? running;

    private SuccessionRisksWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Succession risks";
        Width = 860;
        Height = 680;
        MinWidth = 640;
        MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        list.ItemTemplate = new FuncDataTemplate<Succession>((one, scope) => one == null ? null : MakeBox(one));  // null: Avalonia empties a line it takes away
        Content = MakeContent();
        list.SelectionChanged += (sender, e) => ShowSelected();
        treeButton.Click += (sender, e) => SeeSuccession();
        officesButton.Click += (sender, e) => OpenOffices();
        Closed += (sender, e) => running?.Cancel();
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown.</returns>
    public static SuccessionRisksWindow Open(Window main, EditingSession session, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(session);
        SuccessionRisksWindow? open = ToolWindows.FindOpen<SuccessionRisksWindow>(main, window => window.session == session);
        if (open != null)
        {
            open.Activate();
            return open;
        }

        SuccessionRisksWindow opened = new SuccessionRisksWindow(session, status);
        opened.Refresh();
        ToolWindows.FollowChanges(opened, session.Editor, opened.Refresh);
        _ = ToolWindows.ShowBeside(opened, main);  // nothing to read when it closes
        return opened;
    }

    // The people as they were for the result shown.
    private CharacterBook BookShown
    {
        get { return answered?.Book ?? CharacterBook.Empty; }
    }

    /// <summary>The search under way, or the last one (tests wait for it).</summary>
    internal Task Search { get; private set; } = Task.CompletedTask;

    /// <summary>The list of successions (for tests).</summary>
    internal ListBox List
    {
        get { return list; }
    }

    /// <summary>The count above the list and the line of succession under it (for tests).</summary>
    internal string TextShown
    {
        get { return countText.Text + "\n" + lineText.Text; }
    }

    // Looks again, unless nothing that counts has changed.
    private void Refresh()
    {
        FollowDateShown();  // SuccessionRisksWindowChoices.cs
        Question question = new Question(session.Editor.Characters, session.Editor.Timed, ChoicesNow(), YearChosen());
        if (asked != null && question.HasSameAnswerAs(asked))
        {
            return;
        }

        asked = question;
        running?.Cancel();
        running = new CancellationTokenSource();
        countText.Text = "Looking...";
        Search = SearchAsync(question, running.Token);
    }

    private async Task SearchAsync(Question question, CancellationToken stop)
    {
        List<Succession> result;
        try
        {
            result = await Task.Run(() => question.Year == null
                ? SuccessionCheck.InHistory(question.Book, question.Timed, question.Choices, stop)
                : SuccessionCheck.InYear(question.Book, question.Timed, question.Choices, question.Year.Value, stop), stop);
        }
        catch (OperationCanceledException)
        {
            return;  // a newer search took its place, or the window was closed
        }
        catch (Exception problem) when (!stop.IsCancellationRequested)
        {
            // Without this, the window would say "Looking..." for ever.
            asked = null;  // the next change tries again
            countText.Text = "The search failed: " + problem.Message;
            return;
        }

        if (!stop.IsCancellationRequested)
        {
            found = result;
            answered = question;
            ShowCount(question);
            ShowList();
        }
    }

    // The sentence above the list.
    private void ShowCount(Question question)
    {
        int foreign = found.FindAll(one => Has(one, foreign: true)).Count;
        int crises = found.FindAll(one => Has(one, foreign: false)).Count;
        countText.Text = found.Count == 0
            ? NothingToLookAt(question)
            : CountWords.Of(found.Count, "succession") + " looked at: " + foreign + " with a foreign inheritance, " + crises + " with a crisis.";
    }

    // Fills the list with the successions that have a warning of the kind wanted.
    // "Look for" calls it alone: a search under way keeps its "Looking...".
    private void ShowList()
    {
        Succession? before = list.SelectedItem as Succession;
        List<Succession> shown = found.FindAll(one => WarningsWanted(one).Count > 0);
        list.ItemsSource = shown;
        list.SelectedIndex = before == null ? -1 : shown.FindIndex(one => one.Office.Id == before.Office.Id && one.Seat.Before.Id == before.Seat.Before.Id
            && (answered?.Year != null || one.Seat.At == before.Seat.At));
        ShowSelected();
    }

    private static bool Has(Succession one, bool foreign)
    {
        foreach (SuccessionWarning warning in one.Warnings)
        {
            if (warning.IsForeign == foreign)
            {
                return true;
            }
        }

        return false;
    }

    private static string NothingToLookAt(Question question)
    {
        string who = question.Choices.RulersOnly ? "head of state" : "office holder";
        return question.Year == null
            ? "No " + who + " has left office yet: a reign needs a last year, or its holder a year of death."
            : "There is no " + who + " in that year. Offices and their holders are in World > States...";
    }

    // One succession: the office, who leaves and who inherits, then its warnings.
    private Control MakeBox(Succession one)
    {
        CharacterBook book = BookShown;
        StackPanel box = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4) };
        box.Children.Add(new TextBlock
        {
            Text = one.State.Name + ", " + one.Office.ShownName + ": after " + book.WholeNameOf(one.Seat.Before) + ", " + CharacterDate.NumberText(one.Seat.At),
            FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap,
        });
        foreach (SuccessionWarning warning in WarningsWanted(one))
        {
            DockPanel row = new DockPanel();
            TextBlock title = new TextBlock { Text = warning.Title, Width = 150, Classes = { "problem" } };
            DockPanel.SetDock(title, Dock.Left);
            row.Children.Add(title);
            row.Children.Add(new TextBlock { Text = warning.Text, TextWrapping = TextWrapping.Wrap });
            box.Children.Add(row);
        }

        return box;
    }

    // The line of succession of the one selected, and what its buttons can do.
    private void ShowSelected()
    {
        Succession? one = list.SelectedItem as Succession;
        treeButton.IsEnabled = one != null;
        officesButton.IsEnabled = one != null;
        if (one == null)
        {
            lineText.Text = list.ItemCount == 0 ? "" : "Select a succession to see who is in line.";
            return;
        }

        List<string> people = new List<string>();
        for (int i = 0; i < one.Line.Count && i < MostHeirs; i++)
        {
            people.Add((i + 1) + ". " + KinWords.Describe(BookShown, one.Line[i], one.Seat.Before, one.Seat.At));
        }

        string more = one.Line.Count > MostHeirs ? "; and " + (one.Line.Count - MostHeirs) + " more" : "";
        string taker = one.Taker == null ? "" : "\nTook office: " + BookShown.WholeNameOf(one.Taker) + ".";
        lineText.Text = (people.Count == 0 ? "Nobody is in line." : "In line: " + string.Join("; ", people) + more + ".") + taker;
    }

    // "See succession": every holder of the office in the family tree window.
    private void SeeSuccession()
    {
        if (list.SelectedItem is Succession one)
        {
            FamilyTreeWindow.OpenSuccession(this, session, one.Office.Id);
        }
    }

    // "Offices...": the Offices window of the state, on this office.
    private void OpenOffices()
    {
        if (list.SelectedItem is not Succession one)
        {
            return;
        }

        foreach (Window owned in OwnedWindows)
        {
            if (owned is FunctionsWindow open && open.StateId == one.State.Id)
            {
                open.ShowFunctionOf(one.Office.Id);
                open.Activate();
                return;
            }
        }

        FunctionsWindow.Open(this, session, one.State.Id, one.State.Name, one.Office.Id, status);
    }

    private Control MakeContent()
    {
        StackPanel top = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        top.Children.Add(MakeChoicesArea());  // SuccessionRisksWindowChoices.cs
        top.Children.Add(countText);

        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();
        StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        left.Children.Add(treeButton);
        left.Children.Add(officesButton);
        DockPanel buttons = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(close, Dock.Right);
        buttons.Children.Add(left);
        buttons.Children.Add(close);
        StackPanel bottom = new StackPanel { Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        bottom.Children.Add(lineText);
        bottom.Children.Add(buttons);

        DockPanel content = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        content.Children.Add(top);
        content.Children.Add(bottom);
        content.Children.Add(list);
        return content;
    }
}
