// ObjectListKind.cs (subset 3.5 Object lists)
//
// WHAT: the description of one kind of list ("the characters", "the
// states of this attribute"...) for ObjectBrowser: where its rows come
// from, its orders, its groupings, its folders and its actions. Also the
// small interfaces 3.3 fills in for each kind.
//
// WHY: everything that differs from one list to another stands here, so
// the control itself is the same for all.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>One heading on the way to a row. Example: the lineage "Capet", then the lineage "Valois".</summary>
/// <param name="Key">What makes the heading unique under the one above, for example the lineage's ID.</param>
/// <param name="Name">The heading's text.</param>
public sealed record ListStep(string Key, string Name)
{
    /// <summary>The number the heading is sorted by, for headings about numbers ("-100 to -1"); null to sort by name.</summary>
    public double? SortNumber { get; init; }
}

/// <summary>
/// One way to group a list automatically ("Lineage", "Tag"...). "PathsOf"
/// gives the headings a row lies under, from the outside in: no path when
/// it lies in no group, several when it lies in several (one per tag).
/// </summary>
/// <param name="Name">Its name in the "Group by" list.</param>
/// <param name="PathsOf">Tells the paths of a row.</param>
public sealed record ListGrouping(string Name, Func<ObjectRow, IReadOnlyList<IReadOnlyList<ListStep>>> PathsOf);

/// <summary>Reads and changes the folders of a list (on the map, or in a draft not saved yet).</summary>
public interface IListFolders
{
    /// <summary>The folders as they are now.</summary>
    FolderBook Folders { get; }

    /// <summary>Said after a folder command was done, for example "done (Ctrl+Z to undo).".</summary>
    string DoneNote { get; }

    /// <summary>What the user chose for a list (grouping, order, folded headings), kept while the map is open.</summary>
    /// <param name="listKey">The list (<see cref="FolderLists"/>).</param>
    /// <returns>The same object each time.</returns>
    ListMemory MemoryOf(string listKey);

    /// <summary>Runs a folder command.</summary>
    /// <param name="command">The command.</param>
    /// <returns>Null when done, else why not, in plain words.</returns>
    string? Run(IFolderCommand command);
}

/// <summary>What a list can do with its selected objects. Each method is one undo step and tells its result to the user itself.</summary>
public interface IObjectActions
{
    /// <summary>Says which map (or draft) the objects belong to: a "cut" moves objects only inside the same one.</summary>
    object Source { get; }

    /// <summary>Takes a picture of objects, to paste them later.</summary>
    /// <param name="ids">Their IDs.</param>
    /// <returns>What <see cref="Paste"/> needs.</returns>
    object Copy(IReadOnlyList<string> ids);

    /// <summary>Tells whether something copied (perhaps in another list) can be pasted here.</summary>
    /// <param name="copied">What <see cref="Copy"/> gave.</param>
    /// <returns>True when it can.</returns>
    bool CanPaste(object copied);

    /// <summary>Adds copies of what was copied.</summary>
    /// <param name="copied">What <see cref="Copy"/> gave.</param>
    /// <param name="folderId">The folder the copies go in, or null: each goes in its original's folder.</param>
    /// <returns>The IDs of the new objects; empty when refused.</returns>
    IReadOnlyCollection<string> Paste(object copied, string? folderId);

    /// <summary>Removes objects.</summary>
    /// <param name="ids">Their IDs.</param>
    void Remove(IReadOnlyList<string> ids);

    /// <summary>Gives a tag to objects, or takes it away (never asked when the kind has no tags).</summary>
    /// <param name="ids">Their IDs.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="has">True to give it.</param>
    void SetTag(IReadOnlyList<string> ids, string tag, bool has);
}

/// <summary>A filter shown under the search box (3.3 makes it, since what can be filtered depends on the kind).</summary>
public interface IListFilter
{
    /// <summary>Raised when the user changed the filter.</summary>
    event EventHandler? Changed;

    /// <summary>True when the filter keeps only some rows.</summary>
    bool IsUsed { get; }

    /// <summary>Words for the count under the list, for example ", ages at 1066"; "" for none.</summary>
    string CountNote { get; }

    /// <summary>The dates the filter depends on: when one moves, a row that no longer matches must leave the list.</summary>
    IReadOnlyList<double?> Dates { get; }

    /// <summary>Follows the map as it is now. Called before the rows are read again.</summary>
    void Follow();

    /// <summary>Tells whether the filter keeps a row.</summary>
    /// <param name="row">The row.</param>
    /// <returns>True when it stays in the list.</returns>
    bool Keeps(ObjectRow row);

    /// <summary>Keeps every row again, without raising <see cref="Changed"/>.</summary>
    void Clear();
}

/// <summary>What the user chose for a list, kept while the map is open (not in the file).</summary>
public sealed class ListMemory
{
    /// <summary>The name of the first "Group by".</summary>
    public string FirstGrouping { get; set; } = ObjectListKind.MyFolders;

    /// <summary>The name of the second one ("then by").</summary>
    public string SecondGrouping { get; set; } = ObjectListKind.NoGrouping;

    /// <summary>The name of the order.</summary>
    public string Order { get; set; } = "";

    /// <summary>True when hidden folders and objects are shown.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>True when "Group, sort and filter" is unfolded.</summary>
    public bool ShowChoices { get; set; }

    /// <summary>The keys of the folded headings (<see cref="ListEntry.Key"/>).</summary>
    public HashSet<string> Folded { get; } = new HashSet<string>(StringComparer.Ordinal);
}

/// <summary>One kind of list (see the file header).</summary>
public sealed class ObjectListKind
{
    /// <summary>The grouping by the user's own folders.</summary>
    public const string MyFolders = "My folders";

    /// <summary>No grouping: a flat list.</summary>
    public const string NoGrouping = "Nothing";

    /// <summary>Creates a description; every other property can stay as it is.</summary>
    /// <param name="noun">What a row is, for the count and the menus, for example "character".</param>
    /// <param name="rows">Returns every row, in the order the objects were made or by name.</param>
    public ObjectListKind(string noun, Func<List<ObjectRow>> rows)
    {
        ArgumentNullException.ThrowIfNull(noun);
        ArgumentNullException.ThrowIfNull(rows);
        Noun = noun;
        Rows = rows;
    }

    /// <summary>What a row is, for example "character".</summary>
    public string Noun { get; }

    /// <summary>Returns every row.</summary>
    public Func<List<ObjectRow>> Rows { get; }

    /// <summary>What the search looks into: shown when the mouse rests on the search box.</summary>
    public string SearchHint { get; init; } = "A name, a tag or a word of the notes";

    /// <summary>True when several rows can be selected.</summary>
    public bool Several { get; init; }

    /// <summary>True when each row has a star to click.</summary>
    public bool HasStars { get; init; }

    /// <summary>True when the objects can have tags (functions, leagues, dates and name lists have none): the menu then offers them.</summary>
    public bool HasTags { get; init; } = true;

    /// <summary>True for a narrow place: the list is then lower.</summary>
    public bool Compact { get; init; }

    /// <summary>The orders offered (at least one; the first is used at first).</summary>
    public IReadOnlyList<ListOrder> Orders { get; init; } = new[] { ListOrder.NameAToZ, ListOrder.NameZToA };

    /// <summary>Returns the automatic groupings offered now (a new attribute adds one).</summary>
    public Func<IReadOnlyList<ListGrouping>> Groupings { get; init; } = () => Array.Empty<ListGrouping>();

    /// <summary>The list's own folders, or null when it has none.</summary>
    public IListFolders? Folders { get; init; }

    /// <summary>Which list the folders belong to (<see cref="FolderLists"/>); used with <see cref="Folders"/>.</summary>
    public string FolderKey { get; init; } = "";

    /// <summary>What can be done with the selected objects, or null for a list that only chooses.</summary>
    public IObjectActions? Actions { get; init; }

    /// <summary>What the user chose for this list; give the same object each time the list is opened to keep it.</summary>
    public ListMemory Memory { get; init; } = new ListMemory();

    /// <summary>True when objects that are themselves hidden are left out, unless hidden things are shown.</summary>
    public bool LeavesOutHidden { get; init; }

    /// <summary>Tells whether the whole app shows hidden things now (View > Show hidden).</summary>
    public Func<bool> AppShowsHidden { get; init; } = () => false;

    /// <summary>Shows a message to the user (a folder command refused...).</summary>
    public Action<string> Report { get; init; } = message => { };
}
