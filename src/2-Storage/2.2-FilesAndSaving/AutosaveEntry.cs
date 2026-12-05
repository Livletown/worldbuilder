// AutosaveEntry.cs
//
// WHAT: one autosaved map left behind by a Worldbuilder that did not close
// normally (a crash, a power cut, a forced shut-down), found by
// AutosaveStore.FindLeftOver.
//
// WHY A SEPARATE SMALL CLASS: the interface shows these to the user ("recover
// the map you were editing at 14:32?") without opening the map itself.

using System;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>An autosaved map left by an app that did not close normally.</summary>
/// <param name="Id">The editing session's ID (part of the autosave file names).</param>
/// <param name="OriginalPath">The map file it was opened from or last saved to, or null for a map never saved.</param>
/// <param name="SavedAt">When it was autosaved (local time of this computer).</param>
public sealed record AutosaveEntry(string Id, string? OriginalPath, DateTime SavedAt);
