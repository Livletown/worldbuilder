// IMapCommand.cs
//
// WHAT: what every command (a named action that changes the map) looks
// like: a name, and one method that does it.
//
// WHY: the rules say the map changes ONLY through commands (CLAUDE.md,
// rule 6), so every change can be undone and named in the menu ("Undo draw
// line"). A command only has to DO its change: MapEditor records what it
// touched and undoes it (see ProvinceMapUndo.cs in 1.1), so no command can
// forget to undo part of its work.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the map. Run it with <see cref="MapEditor.Execute(IMapCommand)"/>, never directly.
/// Example: <c>editor.Execute(new DrawLineCommand(line, 0.5))</c>.
/// </summary>
public interface IMapCommand
{
    /// <summary>A short name for menus and messages, for example "Draw line".</summary>
    string Name { get; }

    /// <summary>Makes the change. Called only by MapEditor, which records it for undo.</summary>
    /// <param name="map">The map to change.</param>
    /// <returns>Null when done; otherwise why nothing was changed, in plain words.</returns>
    string? Apply(ProvinceMap map);
}
