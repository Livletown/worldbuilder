// PartyList.cs (subset 3.3 Interface)
//
// WHAT: the lists of parties, described for the common list control (ObjectBrowser,
// subset 3.5): the Parties window's list, which holds the parties of every country,
// and the ones that choose a party of one country.
//
// A copied party goes in the country of its original (what people think of it only
// makes sense there), with a luck of its own.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the lists of parties (see the file header).</summary>
internal static class PartyList
{
    private const string Hint = "A name, a country, a tag, a party before it";

    private static readonly ListOrder[] Orders = { ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.ByDate("Founded") };

    /// <summary>The list of the Parties window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="afterChange">Called after each change, done or refused.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, Action<string> report, Action afterChange)
    {
        ObjectListKind kind = new ObjectListKind("party", () => Rows(session.Editor.Societies, null))
        {
            SearchHint = Hint,
            Several = true,
            Orders = Orders,
            Groupings = () => Groupings(session),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Parties,
            Actions = new PartyActions(session, report, afterChange),
            Memory = session.ListMemoryOf(FolderLists.Parties),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new PartyFilterSubject(session)));
    }

    /// <summary>A list that chooses parties of one country, with the same search, filter and folders.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="countryId">The country.</param>
    /// <param name="several">True to choose several at once.</param>
    /// <param name="leftOut">The IDs of the parties not offered.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser MakeChooser(EditingSession session, string countryId, bool several, IReadOnlyList<string> leftOut)
    {
        ObjectListKind kind = new ObjectListKind("party", () => Rows(session.Editor.Societies, countryId).FindAll(row => !new List<string>(leftOut).Contains(row.Id)))
        {
            SearchHint = Hint,
            Several = several,
            Orders = Orders,
            Groupings = () => Groupings(session),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Parties,
            Memory = session.ListMemoryOf(FolderLists.Parties + "/choose"),
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new PartyFilterSubject(session)));
    }

    /// <summary>The years of a party. Examples: "1945 to 1990", "since 1945", "until 1990", "" when it is always there.</summary>
    /// <param name="party">The party.</param>
    /// <returns>The words.</returns>
    public static string YearsInWords(Party party)
    {
        string from = party.From == null ? "" : NumberField.Write(party.From.Value);
        string until = party.Until == null ? "" : NumberField.Write(party.Until.Value);
        if (from.Length > 0 && until.Length > 0)
        {
            return from + " to " + until;
        }

        return from.Length > 0 ? "since " + from : until.Length > 0 ? "until " + until : "";
    }

    private static List<ObjectRow> Rows(SocietyBook book, string? onlyCountry)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        foreach (Society society in book.Societies)
        {
            if (onlyCountry != null && society.Id != onlyCountry)
            {
                continue;
            }

            foreach (Party party in society.Parties)
            {
                string search = party.Notes;
                foreach (string old in party.Replaces)
                {
                    search += " " + society.FindParty(old)?.BothNames;
                }

                rows.Add(new ObjectRow(party.Id, party.BothNames, YearsInWords(party), onlyCountry == null ? society.Name : "", search)
                {
                    ColourText = party.Colour.ToHex(), Tags = party.Tags, Date = party.From ?? society.Start,
                });
            }
        }

        rows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return rows;
    }

    private static IReadOnlyList<ListGrouping> Groupings(EditingSession session)
    {
        SocietyBook book = session.Editor.Societies;
        return new[]
        {
            new ListGrouping("Country", row => ListGroupings.OneStep(MapParties.Find(book, row.Id)?.Country.Name ?? "")),
            new ListGrouping("Party before", row => BeforePath(book, row.Id)),
            ObjectTree.ByTag(),
        };
    }

    // The parties it comes from (the first one each time), from the oldest; a party that has heirs stands under its own name, with them.
    private static IReadOnlyList<IReadOnlyList<ListStep>> BeforePath(SocietyBook book, string partyId)
    {
        List<ListStep> path = new List<ListStep>();
        if (MapParties.Find(book, partyId) is not (Party party, Society country))
        {
            return Array.Empty<IReadOnlyList<ListStep>>();
        }

        Party? next = MapParties.HeirsOf(country, partyId).Count > 0 ? party : country.FindParty(party.Replaces.Count > 0 ? party.Replaces[0] : null);
        while (next != null && !path.Exists(step => step.Key == next.Id))  // a file could say that two parties replace each other
        {
            path.Insert(0, new ListStep(next.Id, next.Name));
            next = country.FindParty(next.Replaces.Count > 0 ? next.Replaces[0] : null);
        }

        return path.Count == 0 ? Array.Empty<IReadOnlyList<ListStep>>() : new[] { path };
    }

    // The parties copied, with the countries as they were then.
    private sealed record Copied(IReadOnlyList<string> Ids, SocietyBook Book);

    private sealed class PartyActions : MapListActions
    {
        public PartyActions(EditingSession session, Action<string> report, Action afterChange)
            : base(session, FolderLists.Parties, report, null, afterChange)
        {
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            return new Copied(ids, Session.Editor.Societies);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            Copied from = (Copied)copied;
            Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);
            return PasteInFolders(
                () =>
                {
                    List<Society> changed = new List<Society>();
                    foreach (Society original in from.Book.Societies)
                    {
                        // A country removed since then does not come back for a party.
                        List<string> ofCountry = new List<string>(from.Ids).FindAll(id => original.FindParty(id) != null);
                        if (ofCountry.Count > 0 && Session.Editor.Societies.Find(original.Id) is Society now)
                        {
                            changed.Add(SocietyEditing.WithCopies(now, original, ofCountry, newIds));
                        }
                    }

                    return Session.Editor.Execute(new PutSocietiesCommand("Paste " + CountWords.Of(from.Ids.Count, "party"), changed));
                },
                () => newIds,
                folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new PutSocietiesCommand("Remove " + CountWords.Of(ids.Count, "party"), MapParties.Without(Session.Editor.Societies, ids)));
        }

        public override void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            Run(new PutSocietiesCommand(has ? "Tag parties" : "Take tag from parties", MapParties.WithTag(Session.Editor.Societies, ids, tag, has)));
        }
    }
}
