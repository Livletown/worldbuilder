// IFeatureCommand.cs
//
// WHAT: what every river or city command looks like (step 7b): a name, and
// one method that takes the current features (MapFeatures.cs) and gives the
// new ones. It may also change province shapes, for example a river that
// carves a water channel.
//
// WHY A THIRD KIND OF COMMAND: map commands (IMapCommand.cs) change only
// shapes; attribute commands (IAttributeCommand.cs) only the attribute book.
// A river command can change both shapes and features in ONE undo step.
// MapEditor runs it exactly like a map command (it records every shape it
// touches) and keeps the features before and after, so the rule "the map
// changes ONLY through commands" (CLAUDE.md, rule 6) still holds.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A named change of the rivers and cities. Run it with <see cref="MapEditor.Execute(IFeatureCommand)"/>, never directly.
/// Example: <c>editor.Execute(new AddCityCommand(city))</c>.
/// </summary>
public interface IFeatureCommand
{
    /// <summary>A short name for menus and messages, for example "Add city".</summary>
    string Name { get; }

    /// <summary>Makes the change. Called only by MapEditor, which records it for undo.</summary>
    /// <param name="features">The rivers and cities as they are now.</param>
    /// <param name="map">The map; a command may change shapes in it (MapEditor records them).</param>
    /// <returns>The new features, or why nothing was changed.</returns>
    FeatureEdit Apply(MapFeatures features, ProvinceMap map);
}

/// <summary>What a feature command gives back: new features, or a refusal.</summary>
public sealed class FeatureEdit
{
    private FeatureEdit(MapFeatures? features, string? refusal)
    {
        Features = features;
        RefusalReason = refusal;
    }

    /// <summary>The new features, or null when refused.</summary>
    public MapFeatures? Features { get; }

    /// <summary>Why nothing was changed, in plain words, or null when done.</summary>
    public string? RefusalReason { get; }

    /// <summary>The command worked out new features.</summary>
    /// <param name="features">The new features.</param>
    /// <returns>The result.</returns>
    public static FeatureEdit Done(MapFeatures features)
    {
        ArgumentNullException.ThrowIfNull(features);
        return new FeatureEdit(features, null);
    }

    /// <summary>The command refuses: nothing changes (shapes it changed are put back).</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>The result.</returns>
    public static FeatureEdit Refused(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new FeatureEdit(null, reason);
    }
}
