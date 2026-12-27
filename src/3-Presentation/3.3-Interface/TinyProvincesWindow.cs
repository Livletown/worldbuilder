// TinyProvincesWindow.cs (subset 3.3 Interface)
//
// WHAT: the window "Merge tiny provinces" (Edit menu, 0.81.0). One number
// says what "tiny" means: a share of the typical province's area. The
// provinces found are selected on the map at once; the user may take some
// out of the selection (Shift+click) to keep them, look at them one by one
// ("Show next"), and then merges those still selected with "Merge".
//
// WHY A WINDOW BESIDE THE MAP and not a command that merges at once: a small
// province can be wanted (a city state, an islet). The project owner asked
// for a choice, not something automatic, so what will go is shown first.
//
// WHY THE SELECTION IS THE LIST: it is already drawn on the map, and the user
// already knows how to add and remove a province there.
//
// Built in code (no .axaml file): a number, two lines of text, four buttons.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Finds tiny provinces and merges them with their neighbours (see the file header).</summary>
public sealed class TinyProvincesWindow : Window
{
    private readonly EditingSession session;
    private readonly Action pickSelectTool;
    private readonly NumericUpDown percentBox = new NumericUpDown
    {
        Minimum = 0.1m, Maximum = 50, Increment = 1, FormatString = "0.##", Width = 120, Value = (decimal)TinyProvinces.UsualPercent,
    };

    private readonly TextBlock countText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock resultText = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly Button nextButton = new Button { Content = "Show next" };
    private readonly Button selectButton = new Button { Content = "Select them again" };

    // Not the default button: Enter in the number box must not merge before the user has looked.
    private readonly Button mergeButton = new Button { Content = "Merge" };
    private List<string> found = new List<string>();
    private string? shownId;  // the province "Show next" showed last
    private long changesAtResult;  // the map's change counter when the result was written

    /// <summary>Makes the window and selects the tiny provinces (show it with ToolWindows.ShowBeside).</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="pickSelectTool">Puts the Select tool in hand: only with it is the selection drawn and changed by clicks.</param>
    public TinyProvincesWindow(EditingSession session, Action pickSelectTool)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(pickSelectTool);
        this.session = session;
        this.pickSelectTool = pickSelectTool;
        Title = "Merge tiny provinces";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeContent();

        percentBox.ValueChanged += (sender, e) => FindAndSelect();
        nextButton.Click += (sender, e) => ShowNext();
        selectButton.Click += (sender, e) => FindAndSelect();
        mergeButton.Click += (sender, e) => Merge();
        session.Selection.SelectionChanged += OnSelectionChanged;
        Closed += (sender, e) => session.Selection.SelectionChanged -= OnSelectionChanged;
        ToolWindows.FollowChanges(this, session.Editor, FindAgain);
        FindAndSelect();
    }

    /// <summary>The box with the share, in percent (for tests).</summary>
    internal NumericUpDown PercentBox
    {
        get { return percentBox; }
    }

    /// <summary>The sentence that counts what was found and selected (for tests).</summary>
    internal string CountShown
    {
        get { return countText.Text ?? ""; }
    }

    /// <summary>What the last merge did, in words (for tests).</summary>
    internal string ResultShown
    {
        get { return resultText.Text ?? ""; }
    }

    /// <summary>Merges the tiny provinces that are still selected (what "Merge" does).</summary>
    public void Merge()
    {
        List<string> chosen = ChosenOnes();
        if (chosen.Count == 0)
        {
            return;
        }

        string result = session.MergeTinyProvinces(chosen);
        FindAgain();
        resultText.Text = result;  // after FindAgain, which may empty it
        changesAtResult = session.Editor.ChangeCount;
    }

    /// <summary>Zooms to the next of the tiny provinces still selected, and to the first one after the last (what "Show next" does).</summary>
    public void ShowNext()
    {
        List<string> chosen = ChosenOnes();
        if (chosen.Count == 0)
        {
            return;
        }

        // The place is counted in "found", which still holds a province the
        // user has just taken out of the selection: the tour goes on after it.
        int place = shownId == null ? -1 : found.IndexOf(shownId);
        do
        {
            place = (place + 1) % found.Count;
        }
        while (!chosen.Contains(found[place]));

        shownId = found[place];
        session.ShowProvince(shownId);
    }

    /// <summary>Finds the tiny provinces for the share in the box and selects them on the map (what "Select them again" does).</summary>
    public void FindAndSelect()
    {
        pickSelectTool();
        found = FindNow();
        resultText.Text = "";
        shownId = null;
        session.Selection.SelectOnly(found);  // raises SelectionChanged, which writes the counts
    }

    // The map changed (a merge, an undo, a new river): what is tiny is worked
    // out again, but the selection is left as the user has it.
    private void FindAgain()
    {
        found = FindNow();
        if (session.Editor.ChangeCount != changesAtResult)
        {
            resultText.Text = "";  // the merge was undone, or something else was done since
        }

        ShowCounts();
    }

    private List<string> FindNow()
    {
        double percent = (double)(percentBox.Value ?? (decimal)TinyProvinces.UsualPercent);  // an emptied box: the usual share
        return TinyProvinces.Find(session.Editor.Map, percent);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        ShowCounts();
    }

    // The tiny provinces that are selected, smallest first. Other selected provinces do not count.
    private List<string> ChosenOnes()
    {
        HashSet<string> selected = new HashSet<string>(session.Selection.Selected, StringComparer.Ordinal);
        return found.FindAll(selected.Contains);
    }

    private void ShowCounts()
    {
        int chosen = ChosenOnes().Count;
        countText.Text = found.Count == 0
            ? "No province is that small."
            : CountWords.Of(found.Count, "tiny province") + " found, " + chosen + " selected on the map.";
        mergeButton.IsEnabled = chosen > 0;
        nextButton.IsEnabled = chosen > 0;
        selectButton.IsEnabled = chosen < found.Count;
    }

    private Control MakeContent()
    {
        StackPanel share = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        share.Children.Add(new TextBlock { Text = "Smaller than", VerticalAlignment = VerticalAlignment.Center });
        share.Children.Add(percentBox);
        share.Children.Add(InfoButton.Line("% of a typical province",
            "The typical province is the one in the middle when all are sorted by area: half are smaller, half are larger. Slivers do not count for it."));

        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        content.Children.Add(share);
        content.Children.Add(countText);
        content.Children.Add(InfoButton.Line("Shift+click a province on the map to keep it",
            "Only the tiny provinces that are selected are merged. Each one joins a neighbour, which keeps its name and its values. "
            + "A neighbour on the same side of a river comes first, then one that is not tiny, then the one with the longest shared border. "
            + "A province that touches no other, such as an islet, stays. One Undo brings them all back."));
        content.Children.Add(resultText);

        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();
        StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        left.Children.Add(nextButton);
        left.Children.Add(selectButton);
        StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        right.Children.Add(mergeButton);
        right.Children.Add(close);
        DockPanel buttons = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(right, Dock.Right);
        buttons.Children.Add(left);
        buttons.Children.Add(right);
        content.Children.Add(buttons);
        return content;
    }
}
