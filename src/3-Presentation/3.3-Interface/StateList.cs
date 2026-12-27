// StateList.cs (subset 3.3 Interface)
//
// WHAT: the list of the states of one States attribute, described for the
// common list control (ObjectBrowser, subset 3.5). What a copied state
// keeps is decided in PasteStatesCommand (subset 1.5).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the list of states (see the file header).</summary>
public static class StateList
{
    /// <summary>The list of the States window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="afterChange">Called after each change, done or refused: the window shows its details again.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, string attributeId, Action<string> report, Action afterChange)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(attributeId);
        string key = FolderLists.States(attributeId);
        ObjectListKind kind = new ObjectListKind("state", () => Rows(session, attributeId))
        {
            SearchHint = "A state, a tag or the state it lies under",
            Several = true,
            HasStars = true,
            LeavesOutHidden = true,
            AppShowsHidden = () => session.ShowHidden,
            Orders = new[] { ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.LastUsed, ListOrder.Made, ListOrder.ByLarger("State above") },
            Groupings = () => Groupings(session, attributeId),
            Folders = new MapFolders(session),
            FolderKey = key,
            Actions = new StateActions(session, attributeId, key, report, afterChange),
            Memory = session.ListMemoryOf(key),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(session, new StateFilterSubject(session, attributeId)));
    }

    private static List<ObjectRow> Rows(EditingSession session, string attributeId)
    {
        AttributeDefinition? attribute = session.Editor.Attributes.Find(attributeId);
        if (attribute == null || attribute.Kind != AttributeKind.States)
        {
            return new List<ObjectRow>();
        }

        // How many provinces and cities lie in each state, directly or in a
        // state below it, at the date shown: one pass over the values.
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (AttributeValue value in session.Editor.Attributes.ValuesOf(attributeId).Values)
        {
            foreach (PoliticalState holder in attribute.UpperChain(value.ChoiceId ?? ""))
            {
                counts[holder.Id] = counts.GetValueOrDefault(holder.Id) + 1;
            }
        }

        // The list shows short names; the search finds long ones too.
        return StateListing.RowsOf(attribute).ConvertAll(row => GroupListing.ToObjectRow(row, counts.GetValueOrDefault(row.Id)) with
        {
            SearchText = attribute.FindState(row.Id)!.LongName,
        });
    }

    private static IReadOnlyList<ListGrouping> Groupings(EditingSession session, string attributeId)
    {
        AttributeDefinition? attribute = session.Editor.Attributes.Find(attributeId);
        double at = FunctionMapModes.NumberLookedAt(CharactersWindow.ShownNumber(session.Editor));
        return attribute == null ? Array.Empty<ListGrouping>() : ListGroupings.OfStates(attribute, session.Editor.Characters, at, session.ShowHidden);
    }

    // The states copied, with their attribute and the characters as they were then.
    private sealed record Copied(IReadOnlyList<string> Ids, AttributeDefinition Attribute, CharacterBook Book);

    private sealed class StateActions : MapListActions
    {
        private readonly string attributeId;

        public StateActions(EditingSession session, string attributeId, string folderKey, Action<string> report, Action afterChange)
            : base(session, folderKey, report, null, afterChange)
        {
            this.attributeId = attributeId;
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            // As stored, with its dated links; not as it is at the date shown.
            return new Copied(ids, Session.Editor.Timed.Starting.Find(attributeId)!, Session.Editor.Characters);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            Copied from = (Copied)copied;
            PasteStatesCommand command = new PasteStatesCommand(from.Attribute, from.Book, attributeId, from.Ids);
            return PasteInFolders(() => Session.Editor.Execute(command), () => command.NewIds, folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new RemoveStatesCommand(attributeId, ids));
        }

        public override void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            Run(new TagInAttributeBookCommand(ids, tag, has));
        }
    }
}
