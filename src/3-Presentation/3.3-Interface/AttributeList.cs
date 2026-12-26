// AttributeList.cs (subset 3.3 Interface)
//
// WHAT: the list of attributes of the side panel, described for the common
// list control (ObjectBrowser, subset 3.5). A copied attribute keeps its
// choices, groups or states, not the values of the provinces
// (AttributeCopies, subset 1.3).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the list of attributes (see the file header).</summary>
public static class AttributeList
{
    /// <summary>The list of the side panel.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(session);
        ObjectListKind kind = new ObjectListKind("attribute", () => Rows(session.Editor.Attributes))
        {
            SearchHint = "Search an attribute or a tag...",
            Several = true,
            Compact = true,
            Orders = new[] { ListOrder.Made, ListOrder.NameAToZ, ListOrder.NameZToA },
            Groupings = () => ListGroupings.OfAttributes(session.Editor.Attributes),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.ProvinceAttributes,
            Actions = new AttributeActions(session, report),
            Memory = session.ListMemoryOf(FolderLists.ProvinceAttributes),
            Report = report,
        };
        return new ObjectBrowser(kind, new ObjectFilterPanel(null, new TagFilterSubject(() => TagsOf(session.Editor.Attributes))));
    }

    private static List<ObjectRow> Rows(AttributeBook book)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            // Hidden ones (format 1.11) are listed too, to be edited or shown again.
            string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
            rows.Add(new ObjectRow(attribute.Id, name, KindInWords(attribute), "", "") { Tags = attribute.Tags, Hidden = attribute.Hidden });
        }

        return rows;
    }

    private static List<string> TagsOf(AttributeBook book)
    {
        List<string> tags = new List<string>();
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            tags.AddRange(attribute.Tags);
        }

        return tags;
    }

    private static string KindInWords(AttributeDefinition attribute)
    {
        return attribute.Kind switch
        {
            AttributeKind.Category => "category, " + CountWords.Of(attribute.Choices.Count, "choice"),
            AttributeKind.Number => "number",
            AttributeKind.Text => "text",
            AttributeKind.YesNo => "yes / no",
            AttributeKind.Groups => "groups: " + CountWords.Of(attribute.Levels.Count, "level") + ", " + CountWords.Of(attribute.Groups.Count, "group"),
            AttributeKind.States => "states: " + CountWords.Of(attribute.States.Count, "state") + ", " + attribute.LinkKinds.Count + " kinds of link",
            _ => "from a newer app version",
        };
    }

    // The attributes copied, as stored then (with their dated moves).
    private sealed record Copied(IReadOnlyList<AttributeDefinition> Attributes);

    private sealed class AttributeActions : MapListActions
    {
        public AttributeActions(EditingSession session, Action<string> report)
            : base(session, FolderLists.ProvinceAttributes, report, null, null)
        {
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            List<AttributeDefinition> attributes = new List<AttributeDefinition>();
            foreach (string id in ids)
            {
                attributes.Add(Session.Editor.Timed.Starting.Find(id)!);
            }

            return new Copied(attributes);
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            PasteAttributesCommand command = new PasteAttributesCommand(((Copied)copied).Attributes);
            return PasteInFolders(() => Session.Editor.Execute(command), () => command.NewIds, folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new DeleteAttributesCommand(ids));
        }

        public override void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            Run(new TagInAttributeBookCommand(ids, tag, has));
        }
    }
}
