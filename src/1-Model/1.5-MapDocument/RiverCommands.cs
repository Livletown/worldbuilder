// RiverCommands.cs
//
// WHAT: the commands that add a river, change its effects, or delete it
// (step 7b). Each is one undo step, shapes and river together.
//   - AddRiverCommand: adds a river and applies its effects at once (a cut,
//     or a water channel);
//   - ChangeRiverEffectsCommand: switches magnet, split or channel on or
//     off, or changes the channel width: the old shape change is taken back
//     first, then the new one is made (RiverShaper.cs);
//   - DeleteRiverCommand: takes back the river's shape change and removes it.
//     If a water channel can no longer be filled (the land around it was
//     edited since), the river is still deleted and the water stays: the
//     command says so in LeftWater.
//
// WHY A SNAP DISTANCE IN ADDING AND CHANGING: a river that cuts provinces
// joins the map like a pen line, with the pen's snap distance (which
// depends on the zoom, so the tool gives it). Taking a change back never
// depends on the zoom (RiverShaper.cs).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds a river. Example: <c>editor.Execute(new AddRiverCommand(river, 2.0))</c>.
/// </summary>
public sealed class AddRiverCommand : IFeatureCommand
{
    private readonly River river;
    private readonly double snapDistance;

    /// <summary>Prepares the command.</summary>
    /// <param name="river">The new river (its ID must not be used yet).</param>
    /// <param name="snapDistance">The pen's snap distance in map units, above 0.</param>
    public AddRiverCommand(River river, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(river);
        RiverCommandRules.CheckSnapDistance(snapDistance);
        this.river = river;
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Draw river"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        if (features.FindRiver(river.Id) != null || features.FindCity(river.Id) != null)
        {
            return FeatureEdit.Refused("This ID is already used.");
        }

        string? refusal = RiverShaper.Shape(map, river, snapDistance, out River shaped);
        if (refusal != null)
        {
            return FeatureEdit.Refused(refusal);
        }

        return FeatureEdit.Done(features.WithRiver(shaped));
    }
}

/// <summary>
/// Changes a river's effects. Example:
/// <c>editor.Execute(new ChangeRiverEffectsCommand(river.Id, river.Effects with { Channel = true }, 2.0))</c>.
/// </summary>
public sealed class ChangeRiverEffectsCommand : IFeatureCommand
{
    private readonly string riverId;
    private readonly RiverEffects effects;
    private readonly double snapDistance;

    /// <summary>Prepares the command.</summary>
    /// <param name="riverId">The river.</param>
    /// <param name="effects">Its new effects.</param>
    /// <param name="snapDistance">The pen's snap distance in map units, above 0.</param>
    public ChangeRiverEffectsCommand(string riverId, RiverEffects effects, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(riverId);
        ArgumentNullException.ThrowIfNull(effects);
        effects.CheckWidth();
        RiverCommandRules.CheckSnapDistance(snapDistance);
        this.riverId = riverId;
        this.effects = effects;
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Change river"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        River? river = features.FindRiver(riverId);
        if (river == null)
        {
            return FeatureEdit.Refused("This river no longer exists.");
        }

        if (river.Effects == effects)
        {
            return FeatureEdit.Refused("Nothing changed.");
        }

        // Only the magnet changed (or the width while there is no channel):
        // the shapes stay as they are.
        bool sameShapes = river.Effects.Shaping == effects.Shaping
            && (effects.Shaping != RiverShaping.Channel || river.Effects.ChannelWidth == effects.ChannelWidth);
        if (sameShapes)
        {
            return FeatureEdit.Done(features.WithRiver(river.WithEffects(effects, river.ShapingRecord)));
        }

        string? refusal = RiverShaper.Unshape(map, river);
        if (refusal != null)
        {
            return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
        }

        refusal = RiverShaper.Shape(map, river.WithEffects(effects, null), snapDistance, out River shaped);
        if (refusal != null)
        {
            return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
        }

        return FeatureEdit.Done(features.WithRiver(shaped));
    }
}

/// <summary>
/// Deletes a river. Example: <c>editor.Execute(new DeleteRiverCommand(river.Id))</c>.
/// </summary>
public sealed class DeleteRiverCommand : IFeatureCommand
{
    private readonly string riverId;

    /// <summary>Prepares the command.</summary>
    /// <param name="riverId">The river.</param>
    public DeleteRiverCommand(string riverId)
    {
        ArgumentNullException.ThrowIfNull(riverId);
        this.riverId = riverId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete river"; }
    }

    /// <summary>
    /// After Apply: why the river's water channel had to stay (the land
    /// around it was edited since), or null when everything was taken back.
    /// Commands usually hold no result, but here the deletion is done AND
    /// the user must be told that the water stayed: the tool reads this
    /// after running the command, to write it in the status line.
    /// </summary>
    public string? LeftWater { get; private set; }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        LeftWater = null;
        River? river = features.FindRiver(riverId);
        if (river == null)
        {
            return FeatureEdit.Refused("This river no longer exists.");
        }

        string? refusal = RiverShaper.Unshape(map, river);
        if (refusal != null)
        {
            if (river.Effects.Shaping != RiverShaping.Channel)
            {
                return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
            }

            // A channel that cannot be filled stays as water (Unshape
            // changed nothing then); the river line itself goes.
            LeftWater = RiverCommandRules.Capitalised(refusal);
        }

        return FeatureEdit.Done(features.WithoutRiver(riverId));
    }
}

/// <summary>Small rules shared by the river commands.</summary>
internal static class RiverCommandRules
{
    /// <summary>Throws when a snap distance is not a number above 0.</summary>
    /// <param name="snapDistance">The distance.</param>
    public static void CheckSnapDistance(double snapDistance)
    {
        if (!(snapDistance > 0) || double.IsInfinity(snapDistance))
        {
            throw new ArgumentException("The snap distance must be a number above 0.", nameof(snapDistance));
        }
    }

    /// <summary>The same text with a capital first letter ("the channel..." becomes "The channel...").</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with a capital first letter.</returns>
    public static string Capitalised(string text)
    {
        if (text.Length == 0)
        {
            return text;
        }

        return char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
