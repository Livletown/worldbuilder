// ThroneMakerPartEvents.cs (subset 3.3 Interface)
//
// WHAT: another part of the ThroneMakerPart class ("partial class"): the list of
// EVENTS, the unusual things that happen to the throne. Between them, the
// lawful heir always inherits (the project owner's decision).
//   - "Add event" offers the kinds, in three groups: about the heir, about the
//     ruler, about the throne;
//   - "Suggest events" draws some that this law and these years allow; they are
//     rows like the others, to change or to remove;
//   - under each row stands why it is impossible, or what happened
//     (ThroneEventRow.cs).

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The events of a throne (see the file header).</summary>
internal sealed partial class ThroneMakerPart
{
    private static readonly (string Name, ThroneEventKind[] Kinds)[] Groups =
    {
        ("The heir", new[] { ThroneEventKind.ChildRuler, ThroneEventKind.DaughterInherits, ThroneEventKind.DisputedSuccession, ThroneEventKind.DynastyEnds }),
        ("The ruler", new[] { ThroneEventKind.Coup, ThroneEventKind.Abdication, ThroneEventKind.SuddenDeath }),
        ("The throne", new[] { ThroneEventKind.Interregnum, ThroneEventKind.NoThrone, ThroneEventKind.Election }),
    };

    private readonly StackPanel eventRows = new StackPanel { Spacing = 8 };
    private readonly TextBlock noEvent = new TextBlock { Text = "No event: every lawful heir inherits in peace.", Opacity = 0.8, TextWrapping = TextWrapping.Wrap };

    // What happened in the events of the last history shown.
    private IReadOnlyList<EventOutcome> outcomes = new List<EventOutcome>();

    // The countries of the election simulator, and what they were made from (VotesNow).
    private ThroneVotes votes = ThroneVotes.None;
    private SocietyBook? votesSocieties;
    private CharacterBook? votesBook;

    private Control[] MakeEventsPart()
    {
        Button add = new Button { Content = UiIcon.WordsWithArrow("Add event") };
        add.Flyout = LateMenu.Make(FillKinds);
        Button suggest = new Button { Content = UiIcon.WithWords("Dice", "Suggest events") };
        ToolTip.SetTip(suggest, "Draws events that this law and these years allow, about one for each lifetime. Those in the list stay.");
        suggest.Click += (sender, e) => SuggestEvents();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(add);
        buttons.Children.Add(suggest);
        buttons.Children.Add(new InfoButton("You write what happens and when; the app makes the people it needs: a child of the right age, a rival brother, a usurper. "
            + "Someone who loses the throne unlawfully may go on claiming it: their line stands beside the rulers in the picture, and is saved with the office."));
        return new Control[] { buttons, noEvent, eventRows };
    }

    // The kinds in their three groups, named by the law chosen now.
    private void FillKinds(MenuFlyout menu)
    {
        foreach ((string name, ThroneEventKind[] kinds) in Groups)
        {
            if (menu.Items.Count > 0)
            {
                menu.Items.Add(new Separator());
            }

            menu.Items.Add(new MenuItem { Header = name, IsEnabled = false });
            foreach (ThroneEventKind kind in kinds)
            {
                MenuItem item = new MenuItem { Header = EventWords.Of(kind, lawBoxes.Law) };
                ToolTip.SetTip(item, EventWords.Meaning(kind));
                item.Click += (sender, e) => AddEvent(kind);
                menu.Items.Add(item);
            }
        }
    }

    /// <summary>Adds an event of a kind, in the middle of the longest time without one.</summary>
    /// <param name="kind">The kind.</param>
    internal void AddEvent(ThroneEventKind kind)
    {
        AddRow(EndingInTime(VotesNow().UsualEvent(kind, FreeYear(), office?.Office.Id ?? "")));
        SortRows();
        Tell();
    }

    /// <summary>"Suggest events": adds the events drawn.</summary>
    internal void SuggestEvents()
    {
        ThronePlan? plan = ReadPlan(out _);
        if (plan == null || asked == null)
        {
            return;
        }

        ThroneRequest request = asked with { Plan = plan };
        SeededRandom random = new SeededRandom(Random.Shared.NextInt64(1, 1_000_000_000));  // another draw at each click
        foreach (ThroneEvent one in EventSuggester.Suggest(request, EventSuggester.UsualCount(request), random))
        {
            AddRow(one);
        }

        SortRows();
        Tell();
    }

    /// <summary>The rows, from top to bottom.</summary>
    internal List<ThroneEventRow> EventRows
    {
        get
        {
            List<ThroneEventRow> rows = new List<ThroneEventRow>();
            foreach (Control row in eventRows.Children)
            {
                rows.Add((ThroneEventRow)row);
            }

            return rows;
        }
    }

    private void AddRow(ThroneEvent one)
    {
        ThroneEventRow row = new ThroneEventRow(session, window, () => (VotesNow(), office?.Office.Id ?? ""), one);
        row.Changed += (sender, e) => Tell();
        row.RemoveAsked += (sender, e) =>
        {
            eventRows.Children.Remove(row);
            noEvent.IsVisible = eventRows.Children.Count == 0;
            Tell();
        };
        eventRows.Children.Add(row);
        noEvent.IsVisible = false;
    }

    private void ShowEvents(IReadOnlyList<ThroneEvent> events)
    {
        eventRows.Children.Clear();
        outcomes = new List<EventOutcome>();
        noEvent.IsVisible = true;
        foreach (ThroneEvent one in events)
        {
            AddRow(one);
        }

        SortRows();
    }

    private List<ThroneEvent> EventsNow()
    {
        return EventRows.ConvertAll(row => row.Event);
    }

    // By year. Not while a year is typed: the row would jump away under the keyboard.
    private void SortRows()
    {
        List<ThroneEventRow> rows = EventRows;
        rows.Sort((a, b) => a.Event.Year.CompareTo(b.Event.Year));
        eventRows.Children.Clear();
        eventRows.Children.AddRange(rows);
    }

    // A time without a ruler that ends before the next event, or before the last year.
    private ThroneEvent EndingInTime(ThroneEvent one)
    {
        double next = TypedYear.TryRead(untilBox, out double until) ? until : double.PositiveInfinity;
        foreach (ThroneEvent other in EventsNow().Where(other => other.Year > one.Year))
        {
            next = Math.Min(next, other.Year);
        }

        double half = Math.Max(1, Math.Floor((next - one.Year) / 2));
        return one.EmptyUntil >= next ? one with { EmptyUntil = one.Year + half } : one;
    }

    private double FreeYear()
    {
        if (!TypedYear.TryRead(fromBox, out double from) || !TypedYear.TryRead(untilBox, out double until) || until <= from)
        {
            return 0;  // the row then says between which years it must be
        }

        // Someone rules from the end of an event to the beginning of the next one: the middle of the longest such time.
        List<ThroneEvent> events = EventsNow();
        events.Sort((a, b) => a.Year.CompareTo(b.Year));
        double best = from;
        double longest = 0;
        double ruledFrom = from;
        foreach (ThroneEvent one in events)
        {
            if (one.Year - ruledFrom > longest)
            {
                longest = one.Year - ruledFrom;
                best = ruledFrom + Math.Floor(longest / 2);
            }

            ruledFrom = Math.Max(ruledFrom, one.TakenFrom);  // infinity after a republic without an end
        }

        if (until - ruledFrom > longest)
        {
            best = ruledFrom + Math.Floor((until - ruledFrom) / 2);
        }

        return best;
    }

    // Beside each event: why it is impossible, or, until the new history is made, nothing.
    private void ShowEventProblems(ThroneRequest request)
    {
        List<ThroneEventRow> rows = EventRows;
        for (int i = 0; i < rows.Count && i < request.Plan.Events.Count; i++)
        {
            rows[i].ShowLaw(request.Settings.Law);
            string? problem = ThroneCheck.Problem(request, request.Plan.Events[i]);
            rows[i].ShowOutcome(problem ?? "", problem == null);
            rows[i].ShowVote(null);
        }
    }

    private void ShowOutcomes(IReadOnlyList<EventOutcome> shown)
    {
        outcomes = shown;
        foreach (ThroneEventRow row in EventRows)
        {
            foreach (EventOutcome outcome in shown)
            {
                if (outcome.Event == row.Event)
                {
                    row.ShowOutcome(outcome.Words, outcome.Worked);
                    row.ShowVote(outcome.Vote);
                }
            }
        }
    }

    // A click on the mark of an event in the picture: shows its row.
    private void GoToEvent(ThroneEvent one)
    {
        if (eventRows.Parent?.Parent is SectionTabs parts)
        {
            parts.Select("Events");
        }

        foreach (ThroneEventRow row in EventRows)
        {
            if (row.Event == one)
            {
                row.BringIntoView();
                row.FocusYear();
            }
        }
    }

    // The countries of the election simulator. Made again only when the map changed: they remember
    // the votes already held (ThroneVotes.cs).
    private ThroneVotes VotesNow()
    {
        MapEditor editor = session.Editor;
        if (!ReferenceEquals(votesSocieties, editor.Societies) || !ReferenceEquals(votesBook, editor.Characters))
        {
            votesSocieties = editor.Societies;
            votesBook = editor.Characters;
            votes = new ThroneVotes(editor.Societies.Societies.Select(country => LinkedOffices.WithTheirSeats(country, editor.Characters)).ToList());
        }

        return votes;
    }

    private void FollowEvents()
    {
        foreach (ThroneEventRow row in EventRows)
        {
            row.Follow();
        }
    }
}
