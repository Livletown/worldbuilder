// CharacterList.cs (subset 3.3 Interface)
//
// WHAT: the lists of characters, described for the common list control
// (ObjectBrowser, subset 3.5): the Characters window's list, and the ones
// that choose a person. What a copy of a person keeps is decided in
// CharacterCopies (subset 1.9).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the lists of characters (see the file header).</summary>
public static class CharacterList
{
    private static readonly ListOrder[] Orders =
    {
        new ListOrder("Name (A to Z)", null),  // CharacterListing gives them by name, then by birth
        ListOrder.NameZToA, ListOrder.ByDate("Birth"),
    };

    /// <summary>The list of the Characters window: several can be selected, copied, removed...</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="filter">The filter shown with it: ages are told at its date.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="beforeChange">Called before each change (saves what was typed).</param>
    /// <param name="afterChange">Called after each change, done or refused: the window shows its details again.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, ObjectFilterPanel filter, Action<string> report, Action beforeChange, Action afterChange)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(filter);
        // "alive, 34" in the list is told at the date asked for in the filter, else at the date shown.
        Func<List<ObjectRow>> rows = () => CharacterListing.RowsOf(session.Editor.Characters, filter.Date ?? CharactersWindow.ShownNumber(session.Editor));
        ObjectListKind kind = new ObjectListKind("character", rows)
        {
            SearchHint = "Search a name, a year, a tag or a word of the notes...",
            Several = true,
            Orders = Orders,
            Groupings = () => Groupings(session),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Characters,
            Actions = new CharacterActions(session, report, beforeChange, afterChange),
            Memory = session.ListMemoryOf(FolderLists.Characters),
            Report = report,
        };
        return new ObjectBrowser(kind, filter);
    }

    /// <summary>A list that chooses one person, with the same search, filter and groupings.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="mayBeChosen">Tells who is offered (by ID), or null for everyone.</param>
    /// <param name="filter">The filter to show, or null for a new one.</param>
    /// <param name="ageAt">The number at which ages are told when the filter has no date; null: the date shown.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser MakeChooser(EditingSession session, Func<string, bool>? mayBeChosen, ObjectFilterPanel? filter = null, double? ageAt = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ObjectFilterPanel panel = filter ?? new ObjectFilterPanel(session, new CharacterFilterSubject(session));
        ObjectListKind kind = new ObjectListKind("character", () =>
        {
            double? at = panel.Date ?? ageAt ?? CharactersWindow.ShownNumber(session.Editor);
            return CharacterListing.RowsOf(session.Editor.Characters, at).FindAll(row => mayBeChosen == null || mayBeChosen(row.Id));
        })
        {
            SearchHint = "Search a name, a year, a tag or a word of the notes...",
            Orders = Orders,
            Groupings = () => Groupings(session),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Characters,
            Memory = session.ListMemoryOf(FolderLists.Characters + "/choose"),
        };
        return new ObjectBrowser(kind, panel);
    }

    private static IReadOnlyList<ListGrouping> Groupings(EditingSession session)
    {
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        return ListGroupings.OfCharacters(session.Editor.Characters, at, session.ShowHidden);
    }

    // The characters copied, with the book they were in then, and that map's portraits (file name to bytes).
    private sealed record Copied(IReadOnlyList<string> Ids, CharacterBook Book, IReadOnlyDictionary<string, byte[]> Portraits);

    private sealed class CharacterActions : MapListActions
    {
        public CharacterActions(EditingSession session, Action<string> report, Action beforeChange, Action afterChange)
            : base(session, FolderLists.Characters, report, beforeChange, afterChange)
        {
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            CharacterBook book = Session.Editor.Characters;
            Dictionary<string, byte[]> portraits = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                string? name = book.Find(id)?.PortraitFileName;
                if (name != null && Session.Portraits.Bytes.TryGetValue(name, out byte[]? bytes))
                {
                    portraits[name] = bytes;
                }
            }

            return new Copied(ids, book, portraits);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            Copied from = (Copied)copied;
            foreach (KeyValuePair<string, byte[]> portrait in from.Portraits)
            {
                Session.Portraits.TryAdd(portrait.Key, portrait.Value);  // another map does not have the picture yet
            }

            Dictionary<string, string> newIds = new Dictionary<string, string>();
            return PasteInFolders(
                () =>
                {
                    List<Character> people = CharacterCopies.OfCharacters(from.Book, from.Ids, Session.Editor.Characters, out List<Marriage> marriages, out newIds);
                    return Session.Editor.Execute(new AddFamilyCommand(people, marriages, "Paste " + CountWords.Of(people.Count, "character")));
                },
                () => newIds,
                folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new RemoveCharactersCommand(ids));
        }

        public override void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            Run(new TagInCharacterBookCommand(ids, tag, has));
        }
    }
}
