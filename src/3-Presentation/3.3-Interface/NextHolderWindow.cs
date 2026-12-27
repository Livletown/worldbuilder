// NextHolderWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Next holder" window (0.82.0, the project owner's request), opened
// from the Offices window: who takes an office after the one who left it.
//   - at the top, whose seat waits, and since when;
//   - the law of succession and what new people are made from
//     (NextHolderWindowLaw.cs);
//   - the line of succession: the living people who may take the seat, the
//     first in line selected, and at the end a new person, made up;
//   - "Appoint" gives the office to the one selected. "How many" goes on with
//     the holders after them; all is one step for Ctrl+Z
//     (NextHolderWindowAppoint.cs).
// After "Appoint" the window shows the next seat, so clicking again goes on.
// The finding and making is done by NextHolder.cs (subset 1.10).
//
// WHY THE WHOLE LINE and not only its first person: one sees why the rule
// chose them, and a usurper is one click away.
//
// The random numbers start from a seed kept until "Draw again" or "Appoint":
// a change made elsewhere on the map does not change who was drawn.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Next holder window (see the file header).</summary>
public sealed partial class NextHolderWindow : Window
{
    // More lines would not help to choose; the text under the list says how many are left out.
    private const int MostLines = 30;

    // One line of the list: a person of the map, or the new one.
    private sealed record Heir(Character Person, bool IsNew, string Words)
    {
        public override string ToString()
        {
            return Words;
        }
    }

    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly TextBlock seatText = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly ListBox line = new ListBox { Height = 230 };
    private readonly TextBlock noteText = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
    private readonly TextBlock resultText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly Button drawButton = new Button { Content = "Draw again" };
    private readonly Button appointButton = new Button { Content = "Appoint" };
    private readonly NumericUpDown countBox = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 1, Increment = 1, FormatString = "0", Width = 110 };
    private string officeId;
    private long seed = NewSeed();
    private long changesAtResult;  // the map's change counter when the result was written
    private Vacancy? shown;        // the seat whose line of succession is in the list

    private NextHolderWindow(EditingSession session, string officeId, Action<string> status)
    {
        this.session = session;
        this.officeId = officeId;
        this.status = status;
        Width = 620;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeContent();
        drawButton.Click += (sender, e) => DrawAgain();
        appointButton.Click += (sender, e) => Appoint();
        KeyDown += OnUndoKeys;               // NextHolderWindowAppoint.cs
        Activated += (sender, e) => ReadPresetNames();  // NextHolderWindowLaw.cs
        line.SelectionChanged += (sender, e) => appointButton.IsEnabled = line.SelectedItem != null;
    }

    /// <summary>Opens the window beside the others, or brings the open one to the front on another office.</summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="officeId">The office's ID (a StateFunction).</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown.</returns>
    public static NextHolderWindow Open(Window owner, EditingSession session, string officeId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrEmpty(officeId);
        Window main = ToolWindows.MainOf(owner);
        NextHolderWindow? open = ToolWindows.FindOpen<NextHolderWindow>(main, window => window.session == session);
        if (open != null)
        {
            open.officeId = officeId;
            open.resultText.Text = "";
            open.Refresh();
            open.Activate();
            return open;
        }

        NextHolderWindow opened = new NextHolderWindow(session, officeId, status);
        opened.Refresh();
        ToolWindows.FollowChanges(opened, session.Editor, opened.Refresh);
        _ = ToolWindows.ShowBeside(opened, main);  // nothing to read when it closes
        return opened;
    }

    /// <summary>The lines of the list, in words (for tests).</summary>
    internal IReadOnlyList<string> LineShown
    {
        get
        {
            List<string> words = new List<string>();
            foreach (object? item in line.Items)
            {
                words.Add(item?.ToString() ?? "");
            }

            return words;
        }
    }

    /// <summary>Selects a line of the list, as a click does (for tests).</summary>
    /// <param name="index">The line, 0 for the first.</param>
    internal void SelectLine(int index)
    {
        line.SelectedIndex = index;
    }

    /// <summary>The line selected, in words, or "" (for tests).</summary>
    internal string LineSelected
    {
        get { return line.SelectedItem?.ToString() ?? ""; }
    }

    /// <summary>The words about the seat, the note and the last result, joined (for tests).</summary>
    internal string TextShown
    {
        get { return seatText.Text + "\n" + noteText.Text + "\n" + resultText.Text; }
    }

    /// <summary>The box "How many" (for tests).</summary>
    internal NumericUpDown CountBox
    {
        get { return countBox; }
    }

    private static long NewSeed()
    {
        return Random.Shared.NextInt64(1, 1_000_000_000);
    }

    // "Draw again": another election, another new person.
    private void DrawAgain()
    {
        seed = NewSeed();
        line.SelectedItem = null;  // the first one drawn is selected, not the one before
        Refresh();
    }

    // Reads the map and the law again, and shows the line of succession.
    private void Refresh()
    {
        CharacterBook book = session.Editor.Characters;
        StateFunction? office = book.FindFunction(officeId);
        Title = "Next holder" + (office == null ? "" : ": " + office.ShownName);
        if (session.Editor.ChangeCount != changesAtResult)
        {
            resultText.Text = "";  // the appointment was undone, or something else was done since
        }

        // The first in line is selected by the app; only another line is the user's own choice, to keep.
        Heir? selected = line.SelectedIndex > 0 ? line.SelectedItem as Heir : null;
        line.ItemsSource = null;
        noteText.Text = "";
        (Vacancy? vacancy, string problem) = office == null ? (null, "This office is no longer on the map.") : Vacancy.Find(book, officeId);
        if (vacancy == null || shown == null || (vacancy.FunctionId, vacancy.Before.Id, vacancy.At) != (shown.FunctionId, shown.Before.Id, shown.At))
        {
            selected = null;  // another seat: whoever was chosen for the one before does not count here
        }

        shown = vacancy;
        drawButton.IsEnabled = vacancy != null;
        appointButton.IsEnabled = false;
        seatText.Text = vacancy == null ? problem : "After " + book.WholeNameOf(vacancy.Before) + ", from " + CharacterDate.NumberText(vacancy.At);
        if (vacancy == null)
        {
            return;
        }

        List<Heir> heirs = FindHeirs(book, vacancy);
        line.ItemsSource = heirs;
        int again = selected == null ? -1 : heirs.FindIndex(heir => heir.IsNew ? selected.IsNew : heir.Person.Id == selected.Person.Id);
        line.SelectedIndex = Math.Max(0, again);
    }

    // The people in line, then the new one.
    private List<Heir> FindHeirs(CharacterBook book, Vacancy vacancy)
    {
        SeededRandom random = new SeededRandom(seed);
        SuccessionLaw law = LawChosen();
        List<Character> people = NextHolder.LineOf(book, vacancy, law, random);
        List<Heir> heirs = new List<Heir>();
        for (int i = 0; i < people.Count && i < MostLines; i++)
        {
            heirs.Add(new Heir(people[i], false, (i + 1) + ". " + InWords(book, people[i], vacancy)));
        }

        // A seed of its own: the new person stays the same when somebody joins or leaves the line.
        (Character invented, string nameProblem) = NextHolder.Invent(book, vacancy, law, NewPeopleChosen(), new SeededRandom(seed));
        heirs.Add(new Heir(invented, true, "New person: " + InWords(book, invented, vacancy)));
        noteText.Text = people.Count > MostLines ? "Only the first " + MostLines + " of " + people.Count + " are shown. " : "";
        if (law.FollowsDynasty && vacancy.Before.LineageId == null)
        {
            noteText.Text += vacancy.Before.ShownName + " has no dynasty. ";
        }

        if (nameProblem.Length > 0)
        {
            noteText.Text += "The new person has no name: " + nameProblem;
        }

        return heirs;
    }

    // "Hugh, son, aged 23 (1027 – 1080)".
    private static string InWords(CharacterBook book, Character person, Vacancy vacancy)
    {
        string kin = KinWords.Of(book, person, vacancy.Before);
        if (kin.Length == 0)
        {
            bool sameDynasty = person.LineageId != null && person.LineageId == vacancy.Before.LineageId;
            kin = sameDynasty ? "of the same dynasty" : "no family tie";
        }

        double? age = LifeSpan.AgeAt(person, vacancy.At);
        return book.WholeNameOf(person) + ", " + kin
            + (age == null ? "" : ", aged " + CharacterDate.NumberText(Math.Floor(age.Value)))
            + (person.YearsText.Length == 0 ? "" : " (" + person.YearsText + ")");
    }

    private Control MakeContent()
    {
        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        content.Children.Add(seatText);
        content.Children.Add(MakeLawArea());  // NextHolderWindowLaw.cs
        content.Children.Add(InfoButton.Line("Line of succession",
            "Those who are alive that year and may take the office, the first in line first. The last line is always a new person, "
            + "made up when you appoint them: a child of the holder when the rule follows the family and the dates allow it, else a distant relative or a stranger. "
            + "They get the holder's culture and other values."));
        content.Children.Add(line);
        content.Children.Add(noteText);
        content.Children.Add(resultText);

        StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        left.Children.Add(drawButton);
        ToolTip.SetTip(drawButton, "Another new person, and another result of an election.");
        left.Children.Add(InfoButton.Line("How many",
            "1 gives the office to the person selected. With more, the holders after them follow at once: each time the first in line, or a new person when nobody is left. "
            + "It stops at someone without a year of death."));
        left.Children.Add(countBox);

        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();
        StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        right.Children.Add(appointButton);
        right.Children.Add(close);
        DockPanel buttons = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(right, Dock.Right);
        buttons.Children.Add(left);
        buttons.Children.Add(right);
        content.Children.Add(buttons);
        return content;
    }
}
