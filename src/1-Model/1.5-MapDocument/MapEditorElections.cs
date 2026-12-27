// MapEditorElections.cs
//
// WHAT: another part of the MapEditor class ("partial class"): the countries of
// the election simulator (format 1.37, subset 1.18), changed only by the
// commands of SocietyCommands.cs, each one undo step that keeps only them.
//
// WHY ONLY THE SETTINGS: a history is not kept, it is worked out again from
// them whenever it is shown (subset 1.19 always gives the same one).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The election simulator of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the countries of the election simulator changed (command, undo, redo).</summary>
    public event EventHandler? SocietiesChanged;

    /// <summary>The countries of the election simulator. Read them; change them only with <see cref="Execute(ISocietyCommand)"/>.</summary>
    public SocietyBook Societies { get; private set; } = SocietyBook.Empty;

    /// <summary>
    /// Runs a command on the countries of the election simulator, records it as
    /// one undo step and raises Changed and SocietiesChanged. A command that
    /// changes nothing is refused ("Nothing changed.").
    /// </summary>
    /// <param name="command">The command, for example a <see cref="PutSocietyCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(ISocietyCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        SocietyBook after = command.Apply(Societies);
        if (ReferenceEquals(after, Societies))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // A step with no shape, value or feature change: only the societies.
        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            SocietiesBefore = Societies,
            SocietiesAfter = after,
        });
        Societies = after;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        SocietiesChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    // Puts back what an undo step kept; nothing for a step that did not change it (null).
    private void PutBackSocieties(SocietyBook? kept)
    {
        if (kept == null)
        {
            return;
        }

        Societies = kept;
        SocietiesChanged?.Invoke(this, EventArgs.Empty);
    }
}
