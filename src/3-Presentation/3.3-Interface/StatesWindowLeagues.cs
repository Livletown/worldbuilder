// StatesWindowLeagues.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the
// LEAGUES (format 1.19, spec 2.5: "a named relation joining many states;
// members join and leave at dates") in the details of a state:
//   - every league of the map in the common list (LeagueList.cs, 0.59.0),
//     this state's first, with the dates it was a member;
//   - under it, the league selected: its kind and number of members at the
//     date shown, with "Remove league"; one line per stay of this state,
//     "member 1210 to 1230" with "Remove", and for a stay still going, a box
//     and "Leave" to give it an end; else "Join" with the number it joins at
//     (a stay that overlaps an older one is refused by the book). Several
//     selected: how many, and one button that removes them;
//   - a "New league" row: a name, a kind, the number this state joins at,
//     "Create league" (the state is its first member).
// Each button is one undo step (LeagueCommands.cs, subset 1.5); the book
// refuses a state twice in one league at once, and the refusal is shown.
//
// THE LIST IS MADE ONCE and put back each time the details are rebuilt, so
// that the search, the selection and the unfolded choices stay. A league
// stays selected from one state to the next: several states can join it
// one after the other.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The leagues part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    private ObjectBrowser? leagueBrowser;  // made the first time a league is shown
    private readonly StackPanel leagueDetails = new StackPanel { Spacing = 4 };
    private readonly Decorator leagueArea = new Decorator();  // holds the list
    private string leagueStateId = "";     // the state whose details are shown
    private string? leagueToSelect;        // the league to select at the next refresh, or null

    private Control MakeLeaguesArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(InfoButton.Line("Leagues:", "Every league of the map, this state's first. Pick one to join it, leave it or remove it.", 0.8));
        CharacterBook book = session.Editor.Characters;
        bool otherState = leagueStateId != state.Id;
        leagueStateId = state.Id;
        if (book.Leagues.Count > 0)
        {
            ObjectBrowser list = LeagueBrowser();
            (leagueArea.Parent as Panel)?.Children.Remove(leagueArea);
            (leagueDetails.Parent as Panel)?.Children.Remove(leagueDetails);
            area.Children.Add(leagueArea);
            area.Children.Add(leagueDetails);
            list.Reload(leagueToSelect);
            leagueToSelect = null;
            if (otherState && !list.HasSelection)
            {
                SelectOwnLeague(list, book.LeaguesOf(state.Id));
            }

            ShowLeague();
        }

        if (book.RelationKinds.Count > 0)
        {
            area.Children.Add(MakeNewLeagueRow(state, book));
        }

        return area;
    }

    // Selects the state's first league that has a line on the list: one kept
    // off it by the search or a hidden folder is left there.
    private static void SelectOwnLeague(ObjectBrowser list, IReadOnlyList<League> own)
    {
        foreach (League league in own)
        {
            if (list.IsShown(league.Id))
            {
                list.Reload(league.Id);
                return;
            }
        }
    }

    // The list, made the first time.
    private ObjectBrowser LeagueBrowser()
    {
        if (leagueBrowser != null)
        {
            return leagueBrowser;
        }

        leagueBrowser = LeagueList.Make(session, () => leagueStateId, status, () => Dispatcher.UIThread.Post(() => ShowDetails()));
        leagueBrowser.SelectionChanged += (sender, e) => ShowLeague();
        leagueArea.Child = leagueBrowser;

        // Searching or selecting in this list is not typing in the state's
        // details (detailsEdited, StatesWindowOpen.cs): the window is not told.
        leagueArea.AddHandler(TextBox.TextChangedEvent, (sender, e) => e.Handled = true);
        leagueArea.AddHandler(SelectingItemsControl.SelectionChangedEvent, (sender, e) => e.Handled = true);
        leagueArea.AddHandler(ToggleButton.IsCheckedChangedEvent, (sender, e) => e.Handled = true);
        return leagueBrowser;
    }

    // What stands under the list: the league selected (see the file header).
    private void ShowLeague()
    {
        leagueDetails.Children.Clear();
        CharacterBook book = session.Editor.Characters;
        IReadOnlyList<string> ids = LeagueBrowser().SelectedIds;
        if (ids.Count > 1)
        {
            Button remove = new Button { Content = "Remove these " + CountWords.Of(ids.Count, "league") };
            ToolTip.SetTip(remove, "Removes them for every member, in one step. Ctrl+Z brings them all back.");
            remove.Click += (sender, e) => Run(new RemoveLeaguesCommand(ids));
            leagueDetails.Children.Add(remove);
            return;
        }

        League? league = ids.Count == 0 ? null : book.FindLeague(ids[0]);
        if (league == null)
        {
            leagueDetails.Children.Add(new TextBlock { Text = "Pick a league.", Opacity = 0.75 });
            return;
        }

        double? shown = CharactersWindow.ShownNumber(session.Editor);
        leagueDetails.Children.Add(MakeLeagueHeader(league, book, shown));
        for (int i = 0; i < league.Members.Count; i++)
        {
            if (league.Members[i].StateId == leagueStateId)
            {
                leagueDetails.Children.Add(MakeStayLine(league, i, shown));
            }
        }

        if (!IsStillIn(league, leagueStateId))
        {
            leagueDetails.Children.Add(MakeJoinRow(league, leagueStateId));
        }
    }

    // "Northern League (Alliance): 3 members at the date shown  [Remove league]".
    private Control MakeLeagueHeader(League league, CharacterBook book, double? shown)
    {
        DockPanel line = new DockPanel();
        Button remove = new Button { Content = "Remove league", Padding = new Thickness(6, 1) };
        ToolTip.SetTip(remove, "Removes the league for every member. Ctrl+Z brings it back.");
        remove.Click += (sender, e) => Run(new RemoveLeagueCommand(league.Id));
        DockPanel.SetDock(remove, Dock.Right);
        line.Children.Add(remove);
        string kind = book.FindRelationKind(league.KindId)?.ShownName ?? "(unknown kind)";
        string count = shown == null ? "" : ": " + CountWords.Of(league.MembersAt(shown.Value).Count, "member") + " at the date shown";
        line.Children.Add(new TextBlock
        {
            Text = league.ShownName + " (" + kind + ")" + count,
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        });
        return line;
    }

    // "member from 1210 (at the date shown) [leave at] [Leave] [Remove]".
    private Control MakeStayLine(League league, int index, double? shown)
    {
        LeagueMember stay = league.Members[index];
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
        bool marked = shown != null && stay.Span.Covers(shown.Value);
        line.Children.Add(new TextBlock
        {
            Text = "member " + stay.Span.InWords + (marked ? " (at the date shown)" : ""),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 4),
        });
        if (stay.Span.End == null)
        {
            TextBox leaveBox = new TextBox { PlaceholderText = "leaves at", Width = 90, Margin = new Thickness(0, 0, 6, 4) };
            Button leave = new Button { Content = "Leave", Padding = new Thickness(6, 1), Margin = new Thickness(0, 0, 6, 4) };
            ToolTip.SetTip(leave, "The first number at which it is no longer a member.");
            leave.Click += (sender, e) => LeaveLeague(league.Id, stay, leaveBox.Text);
            line.Children.Add(leaveBox);
            line.Children.Add(leave);
        }

        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1), Margin = new Thickness(0, 0, 0, 4) };
        ToolTip.SetTip(remove, "Removes this stay from the league's history (not the league).");
        remove.Click += (sender, e) => ChangeStay(league.Id, stay, null, "Remove from league");
        line.Children.Add(remove);
        return line;
    }

    private void LeaveLeague(string leagueId, LeagueMember stay, string? leaveText)
    {
        if (!TryReadOptionalNumber(leaveText, "leaves at", out double? left))
        {
            return;
        }

        if (left == null)
        {
            ShowProblem("Type the number at which it leaves, for example 1250.");
            return;
        }

        LeagueMember ended = new LeagueMember(stay.StateId) { Span = new DatedSpan(stay.Span.Start, left), Extras = stay.Extras };
        ChangeStay(leagueId, stay, ended, "Leave league");
    }

    // Changes one stay (null removes it) in the league as it is NOW: the
    // league may have changed elsewhere since the line was drawn.
    private void ChangeStay(string leagueId, LeagueMember stay, LeagueMember? changed, string name)
    {
        League? league = session.Editor.Characters.FindLeague(leagueId);
        int index = league == null ? -1 : new List<LeagueMember>(league.Members).IndexOf(stay);
        if (league == null || index < 0)
        {
            ShowProblem("This stay was changed elsewhere.");
            return;
        }

        Run(new ChangeLeagueCommand(league.WithMemberAt(index, changed), name));
    }

    // Joins it at [    ] [Join]
    private Control MakeJoinRow(League league, string stateId)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
        TextBox fromBox = new TextBox { PlaceholderText = "joins at (empty: unknown)", Width = 190, Margin = new Thickness(0, 0, 6, 4) };
        Button join = new Button { Content = "Join", Margin = new Thickness(0, 0, 0, 4) };
        join.Click += (sender, e) =>
        {
            if (Current()?.FindState(stateId) == null)
            {
                ShowProblem("This state no longer exists.");
                return;
            }

            League? now = session.Editor.Characters.FindLeague(league.Id);  // as it is now, see ChangeStay
            if (now == null)
            {
                ShowProblem("This league no longer exists.");
                return;
            }

            if (TryReadOptionalNumber(fromBox.Text, "joins at", out double? from))
            {
                Run(new ChangeLeagueCommand(now.WithMember(new LeagueMember(stateId) { Span = new DatedSpan(from, null) }), "Join league"));
            }
        };
        row.Children.Add(fromBox);
        row.Children.Add(join);
        return row;
    }

    // True when the state has a stay in the league with no end (it is still a member).
    private static bool IsStillIn(League league, string stateId)
    {
        foreach (LeagueMember member in league.Members)
        {
            if (member.StateId == stateId && member.Span.End == null)
            {
                return true;
            }
        }

        return false;
    }

    // New league: [name] [Alliance v] joined from [    ] [Create league]
    private Control MakeNewLeagueRow(PoliticalState state, CharacterBook book)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        TextBox name = new TextBox { PlaceholderText = "New league's name", Width = 150, Margin = new Thickness(0, 0, 6, 4) };
        List<RelationKind> kinds = new List<RelationKind>(book.RelationKinds);
        ComboBox kindBox = new ComboBox { ItemsSource = kinds.ConvertAll(kind => kind.ShownName), MinWidth = 100, SelectedIndex = 0, Margin = new Thickness(0, 0, 6, 4) };
        TextBox fromBox = new TextBox { PlaceholderText = "joined from", Width = 100, Margin = new Thickness(0, 0, 6, 4) };
        Button create = new Button { Content = "Create league", Margin = new Thickness(0, 0, 0, 4) };
        ToolTip.SetTip(create, "Makes a new league with this state as its first member; other states join it from their own page.");
        create.Click += (sender, e) =>
        {
            if (Current()?.FindState(state.Id) == null)
            {
                ShowProblem("This state no longer exists.");
                return;
            }

            if (kindBox.SelectedIndex < 0 || !TryReadOptionalNumber(fromBox.Text, "joined from", out double? from))
            {
                return;
            }

            LeagueMember first = new LeagueMember(state.Id) { Span = new DatedSpan(from, null) };
            League league = new League(StableIds.NewLeagueId(), (name.Text ?? "").Trim(), kinds[kindBox.SelectedIndex].Id, new[] { first });
            leagueToSelect = league.Id;
            Run(new AddLeagueCommand(league));
        };
        row.Children.Add(name);
        row.Children.Add(kindBox);
        row.Children.Add(fromBox);
        row.Children.Add(create);
        return row;
    }
}
