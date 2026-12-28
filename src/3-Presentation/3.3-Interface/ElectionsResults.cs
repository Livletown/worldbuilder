// ElectionsResults.cs (subset 3.3 Interface)
//
// WHAT: the right half of the Elections window, always in view: the chart over
// the years, and under it one election of that history (OutcomeView.cs). It
// follows every change made on the left at once.
//
// WHY ALWAYS IN VIEW: the settings only mean something by what they do. Moving
// "Surprises" and seeing the lines jump explains it better than any text.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The results of the simulation (see the file header).</summary>
internal sealed class ElectionsResults : UserControl
{
    private readonly ElectionDesk desk;
    private readonly WrapPanel elections = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox viewBox = new ComboBox { Name = "ViewBox", MinHeight = 28 };
    private readonly CheckBox pollsBox = new CheckBox { Name = "PollsBox", Content = "Published polls", IsChecked = true };
    private readonly ElectionChart chart = new ElectionChart();
    private readonly ContentControl result = new ContentControl();
    private readonly Border working = new Border
    {
        Name = "Working", IsVisible = false, IsHitTestVisible = false, Padding = new Thickness(10, 4), CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = "Working out the elections..." },
    };

    private readonly TextBlock problem = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12), IsVisible = false };
    private readonly Button before = new Button { Content = UiIcon.Small("Previous") };
    private readonly Button after = new Button { Content = UiIcon.Small("Next") };
    private readonly Button onMap = new Button { Name = "OnMapButton", Content = "Put on the map...", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock title = new TextBlock { Classes = { "name" }, VerticalAlignment = VerticalAlignment.Center };
    private string? electionId;
    private double year = double.NaN;  // the year of the election shown: it is found again after a change
    private List<string> views = new List<string>();
    private string? votesBy;  // the trait chosen in "who voted what"
    private bool filling;

    /// <summary>Creates the results, empty until the first history.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsResults(ElectionDesk desk)
    {
        this.desk = desk;
        Content = MakeContent();
        desk.HistoryChanged += (sender, e) =>
        {
            working.IsVisible = false;
            ShowAll();
        };
        desk.RunBegan += (sender, e) => DispatcherTimer.RunOnce(() => working.IsVisible = !desk.Run.IsCompleted, TimeSpan.FromSeconds(0.6));  // a short run says nothing: it would only blink
        UiColours.Paint(working, Border.BackgroundProperty, UiColours.CardBrush);
        desk.Opened += (sender, e) =>
        {
            year = double.NaN;
            votesBy = null;
        };
        viewBox.SelectionChanged += (sender, e) => ShowUnlessFilling();
        pollsBox.IsCheckedChanged += (sender, e) => ShowUnlessFilling();
        chart.ElectionClicked += (sender, cycle) => ShowElectionAt(cycle);
        before.Click += (sender, e) => Step(-1);
        after.Click += (sender, e) => Step(1);
        AutomationProperties.SetName(before, "Election before");
        AutomationProperties.SetName(after, "Next election");
    }

    /// <summary>Raised when the user chooses an election: its laws are then opened on the left.</summary>
    public event EventHandler<string>? ElectionChosen;

    /// <summary>The election looked at; null when there is none.</summary>
    public string? ElectionId
    {
        get { return electionId; }
    }

    /// <summary>The chart (for tests).</summary>
    internal ElectionChart Chart
    {
        get { return chart; }
    }

    /// <summary>What the chart shows (for tests).</summary>
    internal ComboBox ViewBox
    {
        get { return viewBox; }
    }

    /// <summary>The result shown under the chart; null when there is none (for tests).</summary>
    internal OutcomeView? Outcome
    {
        get { return result.Content as OutcomeView; }
    }

    /// <summary>Looks at an election.</summary>
    /// <param name="id">Its ID.</param>
    public void Look(string id)
    {
        if (electionId != id)
        {
            electionId = id;
            ShowAll();
        }
    }

    private Control MakeContent()
    {
        InfoButton info = new InfoButton("The lines are the true opinion: how people would really vote if there were an election at that time. Nobody in the country knows it.\n\n"
            + "The pale dots are the polls the institutes publish: they are near the lines, but never on them.\n\nThe upright lines are the elections: click on one to see its result below. "
            + "The small triangles are the events you wrote. Point at a year to read its numbers.");
        WrapPanel top = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 10, LineSpacing = 4 };
        top.Children.Add(elections);
        top.Children.Add(viewBox);
        top.Children.Add(pollsBox);
        top.Children.Add(info);
        foreach (Control one in top.Children)
        {
            one.VerticalAlignment = VerticalAlignment.Center;
        }

        StackPanel steps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4) };
        steps.Children.Add(before);
        steps.Children.Add(after);
        steps.Children.Add(title);
        onMap.Click += (sender, e) => PutOnMap();
        DockPanel line = new DockPanel();
        DockPanel.SetDock(onMap, Dock.Right);
        line.Children.Add(onMap);
        line.Children.Add(steps);

        Grid content = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,0.85*,Auto,*") };
        Control[] rows = { top, problem, chart, line, new ScrollViewer { Content = result } };
        for (int i = 0; i < rows.Length; i++)
        {
            Grid.SetRow(rows[i], i);
            content.Children.Add(rows[i]);
        }

        Grid.SetRow(working, 2);  // over the chart
        content.Children.Add(working);

        return content;
    }

    private void ShowUnlessFilling()
    {
        if (!filling)
        {
            ShowAll();
        }
    }

    // Shows the last history: the choices, the chart, and one election.
    private void ShowAll()
    {
        ElectionHistory? history = desk.History;
        problem.Text = desk.Problem;
        problem.IsVisible = desk.Problem.Length > 0;
        ElectionTrack? track = history == null ? null : TrackShown(history);
        if (history == null || track == null)
        {
            chart.Show(ElectionChartContent.Nothing, -1);
            ShowOutcome(null, null, -1);
            return;
        }

        FillChoices(history);
        string view = views[Math.Max(0, viewBox.SelectedIndex)];
        pollsBox.IsVisible = view == ElectionChartContent.UsualViews[0];
        int index = IndexShown(track);
        chart.Show(ElectionChartContent.Of(history, track, view, pollsBox.IsChecked == true), index < 0 ? -1 : track.Outcomes[index].Cycle);
        ShowOutcome(history, track, index);
    }

    private ElectionTrack? TrackShown(ElectionHistory history)
    {
        ElectionTrack? track = history.TrackOf(electionId) ?? (history.Elections.Count > 0 ? history.Elections[0] : null);
        electionId = track?.ElectionId;
        return track;
    }

    // The election shown before, or the nearest in time; the last one at first.
    private int IndexShown(ElectionTrack track)
    {
        int index = track.Outcomes.Count - 1;
        for (int i = 0; i < track.Outcomes.Count && !double.IsNaN(year); i++)
        {
            if (Math.Abs(track.Outcomes[i].Year - year) < Math.Abs(track.Outcomes[index].Year - year))
            {
                index = i;
            }
        }

        return index;
    }

    private void ShowOutcome(ElectionHistory? history, ElectionTrack? track, int index)
    {
        before.IsVisible = after.IsVisible = title.IsVisible = onMap.IsVisible = index >= 0;
        if (history == null || track == null || index < 0)
        {
            result.Content = track == null ? null : new TextBlock { Text = "The history ends before the first election: the first one is held after one whole term.", TextWrapping = TextWrapping.Wrap };
            return;
        }

        before.IsEnabled = index > 0;
        after.IsEnabled = index < track.Outcomes.Count - 1;
        title.Text = history.Society.FindElection(track.ElectionId)!.Name + ", " + NumberField.Write(track.Outcomes[index].Year);
        result.Content = new OutcomeView(history, track, index, votesBy, trait => votesBy = trait);
    }

    /// <summary>Opens the panel "Put on the map" for the election shown.</summary>
    /// <returns>The panel (for tests); null when there is no election to put there.</returns>
    internal ResultsOnMapPanel? PutOnMap()
    {
        if (!desk.Run.IsCompleted)
        {
            desk.Say("The elections are still being worked out: try again in a moment.");  // the results shown are those before the last change
            return null;
        }

        ElectionTrack? track = desk.History?.TrackOf(electionId);
        if (desk.History is ElectionHistory history && track != null && track.Outcomes.Count > 0)
        {
            ResultsOnMapPanel panel = new ResultsOnMapPanel(desk, history, track, track.Outcomes[IndexShown(track)].Year);
            panel.ShowAt(onMap);
            return panel;
        }

        return null;
    }

    private void ShowElectionAt(int cycle)
    {
        ElectionTrack? track = desk.History?.TrackOf(electionId);
        ElectionOutcome? outcome = track == null ? null : new List<ElectionOutcome>(track.Outcomes).Find(one => one.Cycle == cycle);
        if (outcome != null)
        {
            year = outcome.Year;
            ShowAll();
        }
    }

    private void Step(int by)
    {
        ElectionTrack? track = desk.History?.TrackOf(electionId);
        if (track != null && IndexShown(track) + by is int index && index >= 0 && index < track.Outcomes.Count)
        {
            year = track.Outcomes[index].Year;
            ShowAll();
        }
    }

    // One button for each election (none when there is only one), and what the chart can show.
    private void FillChoices(ElectionHistory history)
    {
        filling = true;
        elections.Children.Clear();
        elections.IsVisible = history.Society.Elections.Count > 1;
        foreach (OfficeElection election in history.Society.Elections)
        {
            RadioButton button = new RadioButton { Content = election.Name, GroupName = "Elections", Classes = { "tool" }, IsChecked = election.Id == electionId, Margin = new Thickness(0, 0, 4, 0) };
            button.Click += (sender, e) =>
            {
                Look(election.Id);
                ElectionChosen?.Invoke(this, election.Id);
            };
            elections.Children.Add(button);
        }

        string? chosen = viewBox.SelectedIndex < 0 ? null : views[viewBox.SelectedIndex];
        List<string> names = new List<string>(ElectionChartContent.UsualViews);
        List<string> keys = new List<string>(ElectionChartContent.UsualViews);
        foreach (Trait trait in history.Society.Traits)
        {
            names.Add("People: " + trait.Name);
            keys.Add(trait.Id);
        }

        views = keys;
        viewBox.ItemsSource = names;
        viewBox.SelectedIndex = Math.Max(0, chosen == null ? 0 : keys.IndexOf(chosen));
        filling = false;
    }
}
