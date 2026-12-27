// LineageList.cs (subset 3.3 Interface)
//
// WHAT: the lists of lineages, described for the common list control
// (ObjectBrowser, subset 3.5): the Lineages window's list, and the ones
// that choose a lineage. A copied lineage has no members: each person
// belongs to one lineage only (CharacterCopies, subset 1.9).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the lists of lineages (see the file header).</summary>
public static class LineageList
{
    private const string Hint = "A name, a tag, a parent dynasty or a word of the notes";

    private static readonly ListOrder[] Orders = { ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.ByDate("Founded") };

    /// <summary>The list of the Lineages window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="beforeChange">Called before each change (saves what was typed).</param>
    /// <param name="afterChange">Called after each change, done or refused: the window shows its details again.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, Action<string> report, Action beforeChange, Action afterChange)
    {
        ArgumentNullException.ThrowIfNull(session);
        ObjectListKind kind = new ObjectListKind("dynasty", () => LineageListing.RowsOf(session.Editor.Characters))
        {
            SearchHint = Hint,
            Several = true,
            Orders = Orders,
            Groupings = () => ListGroupings.OfLineages(session.Editor.Characters),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Lineages,
            Actions = new LineageActions(session, report, beforeChange, afterChange),
            Memory = session.ListMemoryOf(FolderLists.Lineages),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new LineageFilterSubject(session)));
    }

    /// <summary>A list that chooses one lineage, with the same search, filter and groupings.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="leftOut">The IDs of the lineages not offered.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser MakeChooser(EditingSession session, params string?[] leftOut)
    {
        return MakeChooser(session, several: false, leftOut);
    }

    /// <summary>The same, for several lineages at once (CharacterChooserWindow.ChooseSeveralAsync).</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="leftOut">The IDs of the lineages not offered.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser MakeSeveralChooser(EditingSession session, params string?[] leftOut)
    {
        return MakeChooser(session, several: true, leftOut);
    }

    private static ObjectBrowser MakeChooser(EditingSession session, bool several, string?[] leftOut)
    {
        ArgumentNullException.ThrowIfNull(session);
        ObjectListKind kind = new ObjectListKind("dynasty", () => LineageListing.RowsWithout(session.Editor.Characters, leftOut))
        {
            SearchHint = Hint,
            Orders = Orders,
            Groupings = () => ListGroupings.OfLineages(session.Editor.Characters),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Lineages,
            Memory = session.ListMemoryOf(FolderLists.Lineages + "/choose"),
            Several = several,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new LineageFilterSubject(session)));
    }

    // The lineages copied, with the book they were in then.
    private sealed record Copied(IReadOnlyList<string> Ids, CharacterBook Book);

    private sealed class LineageActions : MapListActions
    {
        public LineageActions(EditingSession session, Action<string> report, Action beforeChange, Action afterChange)
            : base(session, FolderLists.Lineages, report, beforeChange, afterChange)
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
            Copied from = (Copied)copied;
            Dictionary<string, string> newIds = new Dictionary<string, string>();
            return PasteInFolders(
                () =>
                {
                    List<Lineage> lineages = CharacterCopies.OfLineages(from.Book, from.Ids, Session.Editor.Characters, out newIds);
                    return Session.Editor.Execute(new AddFamilyCommand(new List<Character>(), new List<Marriage>(), "Paste " + CountWords.Of(lineages.Count, "dynasty"), lineages));
                },
                () => newIds,
                folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new RemoveLineagesCommand(ids));
        }

        public override void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            Run(new TagInCharacterBookCommand(ids, tag, has));
        }
    }
}
