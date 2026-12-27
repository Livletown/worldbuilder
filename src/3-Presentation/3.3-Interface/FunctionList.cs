// FunctionList.cs (subset 3.3 Interface)
//
// WHAT: the list of the functions of one state, described for the common
// list control (ObjectBrowser, subset 3.5; 0.59.0): the left side of the
// Functions window. What a copied function keeps is decided in
// PasteFunctionsCommand (subset 1.5).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the list of functions (see the file header).</summary>
public static class FunctionList
{
    /// <summary>The list of the Functions window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="stateId">The state whose functions are listed.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, string stateId, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(stateId);
        string key = FolderLists.Functions(stateId);
        ObjectListKind kind = new ObjectListKind("office", () => Rows(session.Editor.Characters, stateId))
        {
            SearchHint = "An office or one of its holders",
            Several = true,
            HasTags = false,
            Orders = new[] { ListOrder.Made, ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.ByDate("First holder") },
            Groupings = () => Groupings(session),
            Folders = new MapFolders(session),
            FolderKey = key,
            Actions = new FunctionActions(session, stateId, key, report),
            Memory = session.ListMemoryOf(key),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new FunctionFilterSubject(session, stateId)));
    }

    /// <summary>What is said when functions are added to a state removed since the window was opened.</summary>
    internal const string StateGone = "This state no longer exists.";

    /// <summary>Tells whether the map still has a state.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>True when it does.</returns>
    internal static bool HasState(EditingSession session, string stateId)
    {
        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            if (attribute.FindState(stateId) != null)
            {
                return true;
            }
        }

        return false;
    }

    private static List<ObjectRow> Rows(CharacterBook book, string stateId)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        foreach (StateFunction function in book.FunctionsOf(stateId))
        {
            double? first = null;
            List<string> names = new List<string>();
            List<Holding> holdings = book.HoldingsOf(function.Id);
            foreach (Holding holding in holdings)
            {
                Character? holder = book.Find(holding.CharacterId);
                names.Add(holder == null ? "" : book.WholeNameOf(holder, function.Id));
                first = first == null || holding.Start < first ? holding.Start ?? first : first;
            }

            string name = (function.IsHeadOfState ? "♛ " : "") + function.ShownName;
            string count = holdings.Count + (holdings.Count == 1 ? " holder" : " holders");
            rows.Add(new ObjectRow(function.Id, name, count, "", string.Join(" ", names)) { Date = first });
        }

        return rows;
    }

    private static IReadOnlyList<ListGrouping> Groupings(EditingSession session)
    {
        CharacterBook book = session.Editor.Characters;
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        return new[]
        {
            new ListGrouping("Held or vacant", row => ListGroupings.OneStep(book.HoldersAt(row.Id, at).Count > 0 ? "Held at the date shown" : "Vacant at the date shown")),
            new ListGrouping("Seats", row => ListGroupings.OneStep(book.FindFunction(row.Id)?.Seats > 1 ? "Several seats" : "One seat")),
        };
    }

    private sealed record Copied(IReadOnlyList<StateFunction> Functions);

    private sealed class FunctionActions : MapListActions
    {
        private readonly string stateId;
        private readonly Action<string> report;

        // The window follows every change of the characters by itself, so nothing is asked after a change.
        public FunctionActions(EditingSession session, string stateId, string folderKey, Action<string> report)
            : base(session, folderKey, report, null, null)
        {
            this.stateId = stateId;
            this.report = report;
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            List<StateFunction> functions = new List<StateFunction>();
            foreach (string id in ids)
            {
                if (Session.Editor.Characters.FindFunction(id) is StateFunction function)
                {
                    functions.Add(function);
                }
            }

            return new Copied(functions);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            if (!HasState(Session, stateId))
            {
                report(StateGone);
                return Array.Empty<string>();
            }

            PasteFunctionsCommand command = new PasteFunctionsCommand(((Copied)copied).Functions, stateId);
            return PasteInFolders(() => Session.Editor.Execute(command), () => command.NewIds, folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new RemoveFunctionsCommand(ids));
        }
    }
}

/// <summary>What the common filter can ask of functions: who held them when.</summary>
public sealed class FunctionFilterSubject : IFilterSubject
{
    private readonly EditingSession session;
    private readonly string stateId;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="stateId">The state whose functions are listed.</param>
    public FunctionFilterSubject(EditingSession session, string stateId)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(stateId);
        this.session = session;
        this.stateId = stateId;
    }

    /// <inheritdoc />
    public bool ArePeople => false;

    /// <inheritdoc />
    public string DateLabel => "Held";

    /// <inheritdoc />
    public string DateTip => "Keeps the offices that someone alive holds at this date.";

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
        CharacterBook book = session.Editor.Characters;
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateFunction function in book.FunctionsOf(stateId))
        {
            if (choices.Date == null || book.HoldersAt(function.Id, choices.Date.Value).Count > 0)
            {
                kept.Add(function.Id);
            }
        }

        return kept;
    }
}
