// FormatMigration.cs
//
// WHAT: the shape of one migration: a small function that upgrades a file
// from one MAJOR version to the next (for example from 1.x to 2.0).
//
// WHY SMALL STEPS: when format 4 exists, a file in format 1 is upgraded
// 1 -> 2 -> 3 -> 4. Each step only knows two neighbouring versions, so each is
// small and can be tested on its own with stored sample files. This "chain of
// migrations" is how most long-lived formats and databases handle old files
// (established practice).
//
// A migration works on the raw JSON tree (JsonObject), BEFORE the file is
// turned into model objects, because old files do not fit today's model.

using System.Text.Json.Nodes;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>
/// One upgrade step from major version <see cref="FromMajor"/> to the next.
/// Example: a migration with FromMajor 1 turns a 1.x file into a 2.0 file.
/// </summary>
public abstract class FormatMigration
{
    /// <summary>The major version this migration reads; it produces FromMajor + 1.</summary>
    public abstract int FromMajor { get; }

    /// <summary>One sentence saying what changes, for the reader of the code.</summary>
    public abstract string Description { get; }

    /// <summary>
    /// Changes the file's JSON tree in place. It does NOT need to update the
    /// "formatVersion" field: the chain does that after each step.
    /// </summary>
    /// <param name="root">The whole file, as a JSON object.</param>
    public abstract void Upgrade(JsonObject root);
}
