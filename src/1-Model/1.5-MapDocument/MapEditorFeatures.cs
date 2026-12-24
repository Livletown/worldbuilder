// MapEditorFeatures.cs
//
// WHAT: another part of the MapEditor class ("partial class": one class
// written in several files): the rivers and cities of the map (step 7b),
// changed only through feature commands (IFeatureCommand.cs).
//
// WHY UNDO IS SIMPLE HERE: the features are never changed in place
// (MapFeatures.cs); every command gives new ones. An undo step keeps the
// features before and after, and undo or redo puts one of them back. The
// shapes a river command changes (a cut, a water channel) are recorded like
// those of any map command, in the same undo step (Run, in MapEditor.cs).

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Rivers and cities of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>
    /// Raised after the rivers or cities changed (feature command, undo,
    /// redo), after Changed. The screen redraws them and refreshes its panel.
    /// </summary>
    public event EventHandler? FeaturesChanged;

    /// <summary>The rivers and cities. Read them; change them only with feature commands.</summary>
    public MapFeatures Features { get; private set; } = MapFeatures.Empty;

    /// <summary>
    /// Runs a river or city command, records it as one undo step and raises
    /// Changed and FeaturesChanged. A refused command changes nothing.
    /// </summary>
    /// <param name="command">The command, for example an <see cref="AddCityCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IFeatureCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        return Run(command.Name, null, command);
    }
}
