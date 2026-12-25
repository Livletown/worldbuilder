// LeagueList.cs (subset 3.3 Interface)
//
// WHAT: the list of the leagues of states, described for the common list
// control (ObjectBrowser, subset 3.5; 0.59.0). It stands in the States
// window, in the details of a state, and lists EVERY league of the map:
// those the state was ever in come first and say when ("member from 1210").
//
// WHY EVERY LEAGUE, not only the state's own: folders, copies and "select
// several" would otherwise be scattered over the pages of all the states,
// and picking a league in the list is also how a state joins one.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the list of leagues (see the file header).</summary>
public static class LeagueList
{
    /// <summary>The list of the States window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="stateId">Returns the ID of the state whose details are shown.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="afterChange">Called after each change, done or refused: the window shows its details again.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, Func<string> stateId, Action<string> report, Action afterChange)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(stateId);
        ListOrder ownFirst = new ListOrder("This state's first", (a, b) =>
        {
            int result = WasIn(session, b.Id, stateId()).CompareTo(WasIn(session, a.Id, stateId()));
            return result != 0 ? result : ObjectListing.CompareNames(a.Name, b.Name);
        });
        ObjectListKind kind = new ObjectListKind("league", () => Rows(session.Editor.Characters, stateId()))
        {
            SearchHint = "Search a league or a kind of relation...",
            Several = true,
            HasTags = false,
            Compact = true,
            Orders = new[] { ownFirst, ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.Made, ListOrder.ByDate("First member") },
            Groupings = () => Groupings(session, stateId()),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Leagues,
            Actions = new LeagueActions(session, report, afterChange),
            Memory = session.ListMemoryOf(FolderLists.Leagues),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new LeagueFilterSubject(session)));
    }

    // True when the state has a stay in the league, at any time.
    private static bool WasIn(EditingSession session, string leagueId, string stateId)
    {
        League? league = session.Editor.Characters.FindLeague(leagueId);
        return league != null && StaysOf(league, stateId).Count > 0;
    }

    private static List<LeagueMember> StaysOf(League league, string stateId)
    {
        return new List<LeagueMember>(league.Members).FindAll(member => member.StateId == stateId);
    }

    private static List<ObjectRow> Rows(CharacterBook book, string stateId)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        foreach (League league in book.Leagues)
        {
            double? first = null;
            foreach (LeagueMember member in league.Members)
            {
                first = first == null || member.Span.Start < first ? member.Span.Start ?? first : first;
            }

            List<string> stays = StaysOf(league, stateId).ConvertAll(stay => stay.Span.InWords);
            string note = stays.Count == 0 ? "" : "member " + string.Join(", ", stays);
            string kindName = book.FindRelationKind(league.KindId)?.ShownName ?? "(unknown kind)";
            rows.Add(new ObjectRow(league.Id, league.ShownName, kindName, note, "")
            {
                ColourText = book.FindRelationKind(league.KindId)?.Colour.ToHex() ?? "",
                Date = first,
            });
        }

        return rows;
    }

    private static IReadOnlyList<ListGrouping> Groupings(EditingSession session, string stateId)
    {
        CharacterBook book = session.Editor.Characters;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        return new[]
        {
            new ListGrouping("Kind of relation", row => ListGroupings.OneStep(row.Detail)),
            new ListGrouping("This state's part", row =>
            {
                League? league = book.FindLeague(row.Id);
                bool now = league != null && league.HasMemberAt(stateId, at);
                bool ever = league != null && StaysOf(league, stateId).Count > 0;
                return ListGroupings.OneStep(now ? "Member at the date shown" : ever ? "Member at another time" : "Never a member");
            }),
        };
    }

    // The leagues copied, with the book they were in then.
    private sealed record Copied(IReadOnlyList<string> Ids, CharacterBook Book);

    private sealed class LeagueActions : MapListActions
    {
        public LeagueActions(EditingSession session, Action<string> report, Action afterChange)
            : base(session, FolderLists.Leagues, report, null, afterChange)
        {
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            return new Copied(ids, Session.Editor.Characters);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            List<string> states = new List<string>();
            foreach (AttributeDefinition attribute in Session.Editor.Attributes.Attributes)
            {
                foreach (PoliticalState state in attribute.States)
                {
                    states.Add(state.Id);
                }
            }

            PasteLeaguesCommand command = new PasteLeaguesCommand(((Copied)copied).Ids, ((Copied)copied).Book, states);
            return PasteInFolders(() => Session.Editor.Execute(command), () => command.NewIds, folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new RemoveLeaguesCommand(ids));
        }
    }
}

/// <summary>What the common filter can ask of leagues: whether they have members at a date.</summary>
public sealed class LeagueFilterSubject : IFilterSubject
{
    private readonly EditingSession session;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    public LeagueFilterSubject(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
    }

    /// <inheritdoc />
    public bool HasFamilies => false;

    /// <inheritdoc />
    public string DateLabel => "With members";

    /// <inheritdoc />
    public string DateTip => "Keeps the leagues that have a member at this date.";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => null;

    /// <inheritdoc />
    public IEnumerable<string> Tags => Array.Empty<string>();

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public HashSet<string> Kept(FilterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (League league in session.Editor.Characters.Leagues)
        {
            if (choices.Date == null || league.MembersAt(choices.Date.Value).Count > 0)
            {
                kept.Add(league.Id);
            }
        }

        return kept;
    }
}
