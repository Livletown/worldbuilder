// CommandResult.cs
//
// WHAT: what MapEditor.Execute answers: was the command done, and if not,
// why not, in plain words for the status line.
//
// WHY: a refused command is normal (for example merging two provinces that
// share no border), not an error: the tools show the reason and carry on.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The outcome of one command (see the file header).</summary>
public sealed class CommandResult
{
    private CommandResult(string commandName, bool wasDone, string? refusalReason, ProvinceChanges? changes)
    {
        CommandName = commandName;
        WasDone = wasDone;
        RefusalReason = refusalReason;
        Changes = changes;
    }

    /// <summary>The command's name, for example "Draw line".</summary>
    public string CommandName { get; }

    /// <summary>True when the map was changed (and an undo step added).</summary>
    public bool WasDone { get; }

    /// <summary>Why nothing changed, or null when the command was done.</summary>
    public string? RefusalReason { get; }

    /// <summary>What changed, or null when nothing did.</summary>
    public ProvinceChanges? Changes { get; }

    /// <summary>A result for a command that changed the map.</summary>
    /// <param name="commandName">The command's name.</param>
    /// <param name="changes">What changed.</param>
    /// <returns>A "done" result.</returns>
    public static CommandResult Done(string commandName, ProvinceChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        return new CommandResult(commandName, true, null, changes);
    }

    /// <summary>A result for a command that changed nothing.</summary>
    /// <param name="commandName">The command's name.</param>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>A "refused" result.</returns>
    public static CommandResult Refused(string commandName, string reason)
    {
        return new CommandResult(commandName, false, reason, null);
    }
}
