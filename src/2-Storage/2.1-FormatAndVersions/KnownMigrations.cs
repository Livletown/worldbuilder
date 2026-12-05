// KnownMigrations.cs
//
// WHAT: the list of every migration the app knows, oldest first.
//
// WHY IT IS EMPTY: 1.0 is the first format, so there is nothing to upgrade
// from yet. When format 2.0 is created, add a class "MigrationFrom1To2"
// (a FormatMigration with FromMajor = 1) to this list, raise
// FormatVersion.Current to 2.0, and add a stored 1.x sample file with a test
// proving it upgrades correctly. Never edit or remove an old migration: files
// of that age may still exist on someone's computer.

using System.Collections.Generic;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>All migrations shipped with the app, oldest first.</summary>
public static class KnownMigrations
{
    /// <summary>Returns the list (a new list each time, so nobody can change the shared one).</summary>
    /// <returns>The migrations, ordered by <see cref="FormatMigration.FromMajor"/>.</returns>
    public static IReadOnlyList<FormatMigration> All()
    {
        return new List<FormatMigration>();
    }
}
