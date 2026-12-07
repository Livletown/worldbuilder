// StatesWindowLeagues.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): the
// selected state's LEAGUES (format 1.19, spec 2.5: "a named relation
// joining many states; members join and leave at dates"):
//   - for each league the state was ever in, its name, kind and number of
//     members at the date shown, with "Remove league"; then one line per
//     stay of this state: "member 1210 to 1230" with "Remove", and for a
//     stay still going, a box and "Leave" to give it an end;
//   - a "Join" row: a league it has no stay still going in, the number it
//     joins at (a stay that overlaps an older one is refused by the book);
//   - a "New league" row: a name, a kind, the number this state joins at,
//     "Create league" (the state is its first member).
// Each button is one undo step (LeagueCommands.cs, subset 1.5); the book
// refuses a state twice in one league at once, and the refusal is shown.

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

/// <summary>The leagues part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    private Control MakeLeaguesArea(PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Leagues:", Opacity = 0.8 });
        CharacterBook book = session.Editor.Characters;
        double? shown = CharactersWindow.ShownNumber(session.Editor);
        foreach (League league in book.LeaguesOf(state.Id))
        {
            area.Children.Add(MakeLeagueHeader(league, book, shown));
            for (int i = 0; i < league.Members.Count; i++)
            {
                if (league.Members[i].StateId == state.Id)
                {
                    area.Children.Add(MakeStayLine(league, i, shown));
                }
            }
        }

        if (book.Leagues.Count > 0)
        {
            area.Children.Add(MakeJoinRow(state, book));
        }

        if (book.RelationKinds.Count > 0)
        {
            area.Children.Add(MakeNewLeagueRow(state, book));
        }

        return area;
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
        string count = shown == null ? "" : ": " + league.MembersAt(shown.Value).Count + " member(s) at the date shown";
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
            leave.Click += (sender, e) => LeaveLeague(league, index, leaveBox.Text);
            line.Children.Add(leaveBox);
            line.Children.Add(leave);
        }

        Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 1), Margin = new Thickness(0, 0, 0, 4) };
        ToolTip.SetTip(remove, "Removes this stay from the league's history (not the league).");
        remove.Click += (sender, e) => Run(new ChangeLeagueCommand(league.WithMemberAt(index, null), "Remove from league"));
        line.Children.Add(remove);
        return line;
    }

    private void LeaveLeague(League league, int index, string? leaveText)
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

        LeagueMember stay = league.Members[index];
        LeagueMember ended = new LeagueMember(stay.StateId) { Span = new DatedSpan(stay.Span.Start, left), Extras = stay.Extras };
        Run(new ChangeLeagueCommand(league.WithMemberAt(index, ended), "Leave league"));
    }

    // Join [Northern League v] from [    ] [Join]
    private Control MakeJoinRow(PoliticalState state, CharacterBook book)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
        // Leagues it has no stay still going in: it cannot join one it is still in.
        List<League> leagues = book.Leagues.Count == 0 ? new List<League>() : new List<League>(book.Leagues).FindAll(league => !IsStillIn(league, state.Id));
        if (leagues.Count == 0)
        {
            return row;
        }

        ComboBox leagueBox = new ComboBox
        {
            ItemsSource = leagues.ConvertAll(league => league.ShownName),
            MinWidth = 120,
            PlaceholderText = "(choose a league)",
            Margin = new Thickness(0, 0, 6, 4),
        };
        TextBox fromBox = new TextBox { PlaceholderText = "joins at (empty: unknown)", Width = 130, Margin = new Thickness(0, 0, 6, 4) };
        Button join = new Button { Content = "Join", Margin = new Thickness(0, 0, 0, 4) };
        join.Click += (sender, e) =>
        {
            League? league = leagueBox.SelectedIndex >= 0 ? leagues[leagueBox.SelectedIndex] : null;
            if (league == null)
            {
                ShowProblem("Choose a league first.");
                return;
            }

            if (Current()?.FindState(state.Id) == null)
            {
                ShowProblem("This state no longer exists.");
                return;
            }

            if (TryReadOptionalNumber(fromBox.Text, "joins at", out double? from))
            {
                Run(new ChangeLeagueCommand(league.WithMember(new LeagueMember(state.Id) { Span = new DatedSpan(from, null) }), "Join league"));
            }
        };
        row.Children.Add(new TextBlock { Text = "Join", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) });
        row.Children.Add(leagueBox);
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
            Run(new AddLeagueCommand(league));
        };
        row.Children.Add(name);
        row.Children.Add(kindBox);
        row.Children.Add(fromBox);
        row.Children.Add(create);
        return row;
    }
}
