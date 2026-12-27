// SuccessionRisksWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Succession risks" window (World menu, 0.85.0, the project owner's
// request): among the successions that are on the map, those of people who already
// held an office in another state (shown first, his main use: 0.89.0), the
// foreign inheritances and the succession crises.
//   - at the top, which offices and warnings, and the law of the offices that
//     have none of their own (SuccessionRisksWindowChoices.cs);
//   - the list: one box per succession with a warning, each warning a line;
//   - under it, the law and the line of succession of the one selected, and
//     three buttons for its office: the family tree of its holders, the
//     Offices window, and its succession law (SuccessionRisksWindowSelected.cs).
// The finding is done by SuccessionCheck.cs (subset 1.17).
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
using Worldbuilder.Model.MapDocument;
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
    private sealed record Question(CharacterBook Book, TimedAttributes Timed, CheckChoices Choices)
    {
        // True when the answer would be the same: painting provinces, for example, changes nothing here.
        public bool HasSameAnswerAs(Question other)
        {
            return ReferenceEquals(Book, other.Book) && Choices == other.Choices && Realms.AreSame(Timed, other.Timed);
        }
    }

    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly TextBlock countText = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    private readonly ListBox list = new ListBox();
    private readonly TextBlock lineText = new TextBlock { TextWrapping = TextWrapping.Wrap, MinHeight = 40 };
    private readonly Button treeButton = new Button { Content = "See succession", IsEnabled = false };
    private readonly Button officesButton = new Button { Content = "Offices...", IsEnabled = false };
    private readonly Button lawButton = new Button { Content = "Succession law...", IsEnabled = false };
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
        lawButton.Click += async (sender, e) => await SetLawAsync();
        UndoKeys.Listen(this, session, status);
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
        Question question = new Question(session.Editor.Characters, session.Editor.Timed, ChoicesNow());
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
            result = await Task.Run(() => SuccessionCheck.Of(question.Book, question.Timed, question.Choices, stop), stop);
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
        int second = found.FindAll(one => one.SecondOffices.Count > 0).Count;
        int foreign = found.FindAll(one => Has(one, foreign: true)).Count;
        int crises = found.FindAll(one => Has(one, foreign: false)).Count;
        countText.Text = found.Count == 0
            ? NothingToLookAt(question)
            : CountWords.Of(found.Count, "succession") + " looked at: " + second + " by someone who already held an office in another state, "
                + foreign + " with a foreign inheritance, " + crises + " with a crisis.";
    }

    // Fills the list with the successions that have a warning of the kind wanted.
    // "Look for" calls it alone: a search under way keeps its "Looking...".
    private void ShowList()
    {
        Succession? before = list.SelectedItem as Succession;
        List<Succession> shown = found.FindAll(one => WarningsWanted(one).Count > 0);
        list.ItemsSource = shown;
        list.SelectedIndex = before == null ? -1 : shown.FindIndex(one => one.Office.Id == before.Office.Id && one.Seat.Before.Id == before.Seat.Before.Id
            && one.Seat.At == before.Seat.At);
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
        return "No " + who + " has followed another one yet. Offices and their holders are in World > States...";
    }

    // One succession: the office, who leaves and who inherits, then its warnings.
    private Control MakeBox(Succession one)
    {
        CharacterBook book = BookShown;
        StackPanel box = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4) };
        box.Children.Add(new TextBlock
        {
            Text = CharacterDate.NumberText(one.TakenAt) + ", " + one.State.Name + ", " + one.Office.ShownName + ": "
                + book.WholeNameOf(one.Taker, one.Office.Id) + " after " + book.WholeNameOf(one.Seat.Before, one.Office.Id),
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
        left.Children.Add(lawButton);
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
