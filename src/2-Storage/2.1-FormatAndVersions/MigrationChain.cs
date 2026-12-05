// MigrationChain.cs
//
// WHAT: upgrades an old file, step by step, to the major version this app reads.
//
// WHY A CLASS AND NOT JUST A LIST: tests need to try the chain with pretend
// migrations (for example 1 -> 2 -> 3) long before any real one exists. So the
// chain is given its target version and its migrations. The real list of
// migrations lives in its own subset (2.3 Old file upgrades), so that code
// for old files can be removed in one go; the app host hands that chain to
// the reader. Without it, WithoutUpgrades() is used.

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>
/// Upgrades files to <see cref="TargetMajor"/>.
/// Example: with target 3 and migrations from 1 and 2, a 1.4 file becomes 3.0.
/// </summary>
public sealed class MigrationChain
{
    private readonly Dictionary<int, FormatMigration> migrationsByFromMajor;

    /// <summary>Creates a chain.</summary>
    /// <param name="targetMajor">The major version the app reads.</param>
    /// <param name="migrations">The upgrade steps, at most one per starting major version.</param>
    public MigrationChain(int targetMajor, IEnumerable<FormatMigration> migrations)
    {
        ArgumentNullException.ThrowIfNull(migrations);
        TargetMajor = targetMajor;
        migrationsByFromMajor = new Dictionary<int, FormatMigration>();
        foreach (FormatMigration migration in migrations)
        {
            // Add() throws if two migrations start from the same version: a programming mistake.
            migrationsByFromMajor.Add(migration.FromMajor, migration);
        }
    }

    /// <summary>The major version files are upgraded to.</summary>
    public int TargetMajor { get; }

    /// <summary>
    /// A chain with no migrations: files of this app's major version open,
    /// older majors are refused with a message. Used when no other chain is
    /// given (autosaves, tests, or an app built without subset 2.3).
    /// </summary>
    /// <returns>A chain targeting <see cref="FormatVersion.Current"/>'s major version.</returns>
    public static MigrationChain WithoutUpgrades()
    {
        return new MigrationChain(FormatVersion.Current.Major, new List<FormatMigration>());
    }

    /// <summary>
    /// Runs every needed migration in order, then writes the new version into
    /// the file's "formatVersion" field.
    /// </summary>
    /// <param name="root">The whole file as a JSON object; changed in place.</param>
    /// <param name="fileVersion">The version the file says it has.</param>
    /// <returns>The file's version after upgrading (unchanged if nothing was needed).</returns>
    /// <exception cref="MapFileException">A needed migration is missing.</exception>
    public FormatVersion Upgrade(JsonObject root, FormatVersion fileVersion)
    {
        FormatVersion version = fileVersion;
        while (version.Major < TargetMajor)
        {
            if (!migrationsByFromMajor.TryGetValue(version.Major, out FormatMigration? migration))
            {
                throw new MapFileException(new[]
                {
                    "This app cannot upgrade files of format " + version + ": no migration from major version " + version.Major + " exists.",
                });
            }

            migration.Upgrade(root);
            version = new FormatVersion(version.Major + 1, 0);
            root[FieldNames.FormatVersion] = version.ToString();
        }

        return version;
    }
}
