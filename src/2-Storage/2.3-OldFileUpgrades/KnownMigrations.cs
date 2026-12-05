// KnownMigrations.cs (subset 2.3 Old file upgrades)
//
// WHAT: the list of every migration the app knows, oldest first, and the
// migration chain built from it. A migration upgrades a file of an older
// MAJOR format version (for example 1.x to 2.0): see FormatMigration.cs in
// subset 2.1.
//
// WHY IT IS EMPTY: every format so far is 1.x, and a 1.x file needs no
// upgrade (minor versions only add optional fields). When format 2.0 is
// created, add a class "MigrationFrom1To2" (a FormatMigration with
// FromMajor = 1) in this folder and list it below. Never edit or remove an
// old migration: files of that age may still exist on someone's computer.
//
// WHY A SUBSET OF ITS OWN (the project owner's rule, step 12): all code that
// exists only to open files of older versions lives here, so it can be
// removed in one go for a lighter app (see this folder's README.md).

using System.Collections.Generic;

using Worldbuilder.Storage.FormatAndVersions;

namespace Worldbuilder.Storage.OldFileUpgrades;

/// <summary>All migrations shipped with the app, oldest first.</summary>
public static class KnownMigrations
{
    /// <summary>Returns the list (a new list each time, so nobody can change the shared one).</summary>
    /// <returns>The migrations, ordered by <see cref="FormatMigration.FromMajor"/>.</returns>
    public static IReadOnlyList<FormatMigration> All()
    {
        return new List<FormatMigration>();
    }

    /// <summary>
    /// The chain used when the user opens a file: it upgrades older major
    /// versions to the one this app reads. Example:
    /// <c>MapFileStore.LoadWithImageAsync(path, KnownMigrations.Chain())</c>.
    /// </summary>
    /// <returns>A chain targeting the current major version.</returns>
    public static MigrationChain Chain()
    {
        return new MigrationChain(FormatVersion.Current.Major, All());
    }
}
