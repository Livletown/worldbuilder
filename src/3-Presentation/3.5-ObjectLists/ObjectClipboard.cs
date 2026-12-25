// ObjectClipboard.cs (subset 3.5 Object lists)
//
// WHAT: the objects copied or cut in a list, waiting to be pasted.
//   - Copy, then Paste: adds copies;
//   - Cut, then Paste in the same list: MOVES the objects to the folder
//     selected; nothing is removed in the meantime;
//   - Cut, then Paste in another map: adds copies there (the originals stay).
//
// WHY "CUT" DOES NOT REMOVE: removing a person and adding a copy would lose
// their children's link to them, their marriages and their functions. File
// managers work the same way: a cut file stays until it is pasted.
//
// WHY INSIDE THE APP and not the computer's clipboard: the objects hold
// links that mean nothing to other programs. It stays when another map is
// opened, so objects can go from one map to another.

using System.Collections.Generic;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>What was copied or cut (see the file header).</summary>
/// <param name="Ids">The objects' IDs.</param>
/// <param name="Content">The objects themselves, as <see cref="IObjectActions.Copy"/> gave them.</param>
/// <param name="IsCut">True after "Cut".</param>
/// <param name="Source">The map (or draft) they come from.</param>
/// <param name="FolderKey">The list they come from.</param>
public sealed record CopiedObjects(IReadOnlyList<string> Ids, object Content, bool IsCut, object Source, string FolderKey);

/// <summary>Holds what was copied last, for the whole app (see the file header).</summary>
public static class ObjectClipboard
{
    /// <summary>What was copied last, or null.</summary>
    public static CopiedObjects? Current { get; set; }
}
