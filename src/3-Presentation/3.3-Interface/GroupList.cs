// GroupList.cs (subset 3.3 Interface)
//
// WHAT: the lists of the groups of one level, described for the common
// list control (ObjectBrowser, subset 3.5):
//   - in the attribute window (GroupListWindow.cs), where everything
//     changes a DRAFT: nothing reaches the map before OK. So do the
//     folders (DraftFolders), which are put on the map with the attribute;
//   - in the window that finds a group (GroupChooserWindow.cs).
//
// A COPIED GROUP keeps its name, colour, star, tags and "also in" groups.
// It holds no provinces, and the larger group it lies in is set on the
// map, as for every new group. Groups can be pasted on another level or in
// another family.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The folders of an attribute's groups while it is being edited (see the file header).</summary>
public sealed class DraftFolders : IListFolders
{
    private readonly List<IFolderCommand> done = new List<IFolderCommand>();
    private readonly Func<string, ListMemory> memoryOf;

    /// <summary>Starts from the map's folders.</summary>
    /// <param name="folders">The folders of the map now.</param>
    /// <param name="memoryOf">Gives what the user chose for a list (EditingSession.ListMemoryOf); null: nothing is remembered.</param>
    public DraftFolders(FolderBook folders, Func<string, ListMemory>? memoryOf = null)
    {
        ArgumentNullException.ThrowIfNull(folders);
        Folders = folders;
        this.memoryOf = memoryOf ?? (listKey => new ListMemory());
    }

    /// <inheritdoc />
    public FolderBook Folders { get; private set; }

    /// <inheritdoc />
    public string DoneNote
    {
        get { return "done. The map changes when you press OK in the attribute window."; }
    }

    /// <inheritdoc />
    public ListMemory MemoryOf(string listKey)
    {
        return memoryOf(listKey);
    }

    /// <inheritdoc />
    public string? Run(IFolderCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        try
        {
            Folders = command.Apply(Folders);
        }
        catch (ArgumentException refused)
        {
            return refused.Message;
        }

        done.Add(command);
        return null;
    }

    /// <summary>Makes the same changes on the map's folders.</summary>
    /// <param name="folders">The map's folders.</param>
    /// <returns>The folders changed.</returns>
    public FolderBook ApplyTo(FolderBook folders)
    {
        foreach (IFolderCommand command in done)
        {
            try
            {
                folders = command.Apply(folders);
            }
            catch (ArgumentException)
            {
                // The map changed while the window was open (Ctrl+Z in the main
                // window took a folder away): the rest is still done.
            }
        }

        return folders;
    }
}

/// <summary>Makes the lists of groups (see the file header).</summary>
public static class GroupList
{
    private const string Hint = "Search a group, a tag or a larger group...";

    private static readonly ListOrder[] Orders =
    {
        ListOrder.NameAToZ, ListOrder.NameZToA, ListOrder.LastUsed, ListOrder.Made, ListOrder.ByLarger("Larger group"),
    };

    /// <summary>The list of the attribute window: every change is made in the draft.</summary>
    /// <param name="draft">The group family being edited.</param>
    /// <param name="level">The level listed.</param>
    /// <param name="rows">Returns the rows of the level, as the draft has them now.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <param name="changed">Called after each change made by the list.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(AttributeDraft draft, LevelDraft level, Func<List<GroupRow>> rows, Action<string> report, Action changed)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(level);
        string key = FolderLists.Groups(draft.Id, level.Id);
        ObjectListKind kind = new ObjectListKind("group", () => rows().ConvertAll(row => GroupListing.ToObjectRow(row, null)))
        {
            SearchHint = Hint,
            Several = true,
            HasStars = true,
            Orders = Orders,
            Groupings = ListGroupings.OfGroups,
            Folders = draft.Folders,
            FolderKey = key,
            Memory = draft.Folders.MemoryOf(key),
            Actions = new DraftActions(draft, level, report, changed),
            Report = report,
        };
        return new ObjectBrowser(kind, Filter(rows));
    }

    /// <summary>The list that finds one group.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="levelId">The level listed.</param>
    /// <param name="rows">Returns the rows of the level.</param>
    /// <param name="countOf">How many provinces a group holds, or null not to tell.</param>
    /// <param name="folders">The map's folders, or null for none.</param>
    /// <param name="showHidden">True when hidden groups are listed.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser MakeChooser(string familyId, string levelId, Func<List<GroupRow>> rows, Func<string, int>? countOf, IListFolders? folders, bool showHidden)
    {
        string key = FolderLists.Groups(familyId, levelId);
        ObjectListKind kind = new ObjectListKind("group", () => rows().ConvertAll(row => GroupListing.ToObjectRow(row, countOf?.Invoke(row.Id))))
        {
            SearchHint = Hint,
            HasStars = true,
            LeavesOutHidden = true,
            AppShowsHidden = () => showHidden,
            Orders = Orders,
            Groupings = ListGroupings.OfGroups,
            Folders = folders,
            FolderKey = key,
            Memory = folders?.MemoryOf(key + "/choose") ?? new ListMemory(),
        };
        return new ObjectBrowser(kind, Filter(rows));
    }

    private static ObjectFilterPanel Filter(Func<List<GroupRow>> rows)
    {
        return new ObjectFilterPanel(null, new TagFilterSubject(() =>
        {
            List<string> tags = new List<string>();
            foreach (GroupRow row in rows())
            {
                tags.AddRange(TagList.FromText(row.TagsText));
            }

            return tags;
        }));
    }

    // The groups copied, as they were then.
    private sealed record Copied(IReadOnlyList<GroupDraft> Groups);

    private sealed class DraftActions : IObjectActions
    {
        private readonly AttributeDraft draft;
        private readonly LevelDraft level;
        private readonly Action<string> report;
        private readonly Action changed;

        public DraftActions(AttributeDraft draft, LevelDraft level, Action<string> report, Action changed)
        {
            this.draft = draft;
            this.level = level;
            this.report = report;
            this.changed = changed;
        }

        public object Source
        {
            get { return draft; }
        }

        public object Copy(IReadOnlyList<string> ids)
        {
            HashSet<string> wanted = new HashSet<string>(ids, StringComparer.Ordinal);
            return new Copied(draft.Groups.FindAll(group => wanted.Contains(group.Id)).ConvertAll(group => CopyOf(group, group.Id, group.Name)));
        }

        public bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (GroupDraft group in draft.Groups.FindAll(group => group.LevelId == level.Id))
            {
                taken.Add(group.Name);
            }

            List<string> newIds = new List<string>();
            Dictionary<string, List<string>> copiesOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);  // by folder
            foreach (GroupDraft group in ((Copied)copied).Groups)
            {
                GroupDraft copy = CopyOf(group, new GroupDraft().Id, CharacterCopies.CopyName(group.Name, taken));
                copy.LevelId = level.Id;
                if (group.LevelId != level.Id)
                {
                    copy.OtherParentIds.Clear();  // they are of the level above the original's, not above this one
                }

                copy.OtherParentIds.RemoveAll(id => !draft.Groups.Exists(known => known.Id == id));  // copied from another family
                draft.Groups.Add(copy);
                newIds.Add(copy.Id);
                string? target = folderId ?? draft.Folders.Folders.PlaceOf(group.Id);
                if (draft.Folders.Folders.Find(target)?.ListKey == FolderLists.Groups(draft.Id, level.Id))
                {
                    copiesOf.TryAdd(target!, new List<string>());
                    copiesOf[target!].Add(copy.Id);
                }
            }

            foreach (KeyValuePair<string, List<string>> copies in copiesOf)
            {
                draft.Folders.Run(new PlaceInFolderCommand(copies.Value, copies.Key));
            }

            Tell("Pasted " + CountWords.Of(newIds.Count, "group"));
            return newIds;
        }

        public void Remove(IReadOnlyList<string> ids)
        {
            HashSet<string> removed = new HashSet<string>(ids, StringComparer.Ordinal);
            int count = draft.Groups.RemoveAll(group => removed.Contains(group.Id));
            Tell("Removed " + CountWords.Of(count, "group"));
        }

        public void SetTag(IReadOnlyList<string> ids, string tag, bool has)
        {
            HashSet<string> wanted = new HashSet<string>(ids, StringComparer.Ordinal);
            foreach (GroupDraft group in draft.Groups.FindAll(group => wanted.Contains(group.Id)))
            {
                group.TagsText = TagList.ToText(TagList.WithTag(TagList.FromText(group.TagsText), tag, has));
            }

            Tell("Tag " + (has ? "added" : "taken away"));
        }

        private void Tell(string what)
        {
            report(what + ". The map changes when you press OK in the attribute window.");
            changed();
        }

        private static GroupDraft CopyOf(GroupDraft group, string id, string name)
        {
            GroupDraft copy = new GroupDraft
            {
                Id = id, Name = name, ColourText = group.ColourText, LevelId = group.LevelId,
                Favourite = group.Favourite, TagsText = group.TagsText, Hidden = group.Hidden,
            };
            copy.OtherParentIds.AddRange(group.OtherParentIds);
            return copy;
        }
    }
}
