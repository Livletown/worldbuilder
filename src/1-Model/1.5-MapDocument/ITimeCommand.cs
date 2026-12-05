// ITimeCommand.cs
//
// WHAT: what every command on the whole HISTORY looks like (steps 9 and
// 10): a name, and one method that takes the attributes with their history
// and gives the new ones. Examples: add the date "Year 1066" (DateCommands.cs);
// give provinces a value from 1066 until 1204 (ValueOverSpanCommand.cs).
//
// WHY A THIRD KIND OF COMMAND: map commands change shapes, attribute
// commands change one book of values (the state at the date shown). Adding,
// renaming or deleting a DATE changes the timeline itself, and a value over
// a span of dates touches several dates at once: only the whole history
// (TimedAttributes, subset 1.4) holds those. All three kinds run
// through MapEditor.Execute, so the rule "the map changes ONLY through
// commands" (CLAUDE.md, rule 6) still holds, and each is one undo step.

using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the history (its dates, or values over several dates). Run it with <see cref="MapEditor.Execute(ITimeCommand)"/>, never directly.
/// Example: <c>editor.Execute(new AddDateCommand(new HistoryDate(StableIds.NewDateId(), "Year 1066", 1066)))</c>.
/// </summary>
public interface ITimeCommand
{
    /// <summary>A short name for menus and messages, for example "Add date".</summary>
    string Name { get; }

    /// <summary>Works out the change. Called only by MapEditor.</summary>
    /// <param name="history">The attributes with their history, as they are now.</param>
    /// <returns>The new history, or why nothing was changed.</returns>
    TimeEdit Apply(TimedAttributes history);
}

/// <summary>What a time command gives back: a new history, or a refusal.</summary>
public sealed class TimeEdit
{
    private TimeEdit(TimedAttributes? history, string? refusal)
    {
        History = history;
        RefusalReason = refusal;
    }

    /// <summary>The new history, or null when refused.</summary>
    public TimedAttributes? History { get; }

    /// <summary>Why nothing was changed, in plain words, or null when done.</summary>
    public string? RefusalReason { get; }

    /// <summary>The command worked out a new history.</summary>
    /// <param name="history">The new history.</param>
    /// <returns>The result.</returns>
    public static TimeEdit Done(TimedAttributes history)
    {
        System.ArgumentNullException.ThrowIfNull(history);
        return new TimeEdit(history, null);
    }

    /// <summary>The command refuses: nothing changes.</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>The result.</returns>
    public static TimeEdit Refused(string reason)
    {
        System.ArgumentNullException.ThrowIfNull(reason);
        return new TimeEdit(null, reason);
    }
}
