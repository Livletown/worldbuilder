// CustomStyleCommands.cs
//
// WHAT: the commands that save and delete a custom border style (step 6c).
// Each is one undo step. None of them changes a border: lines already
// drawn keep their shape (their final line is saved, decision 8b).
//
// WHY "SAVE" ADDS A VERSION: a style version never changes (design
// document section 4). Saving a new style gives it version 1; saving an
// edited style adds the next version. Deleting a style removes every
// version; borders drawn with it keep their lines, and their recipe then
// names a style the map no longer has, which is allowed (like a file from
// a newer app).

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Saves a custom style: a new one, or a new version of one.
/// Example: <c>editor.Execute(new SaveCustomStyleCommand(null, "Desert", settings))</c>.
/// </summary>
public sealed class SaveCustomStyleCommand : IFeatureCommand
{
    private readonly string? existingName;
    private readonly string displayName;
    private readonly WalkSettings settings;

    // The style's name: the edited style's, or a new one made once here, so redo gives the same name.
    private readonly string newName;

    /// <summary>Prepares the command.</summary>
    /// <param name="existingName">The style being edited (for example "custom-7k2m9q4x1c0z"), or null for a new style.</param>
    /// <param name="displayName">The name people see, for example "Desert border".</param>
    /// <param name="settings">All its settings.</param>
    public SaveCustomStyleCommand(string? existingName, string displayName, WalkSettings settings)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(settings);
        this.existingName = existingName;
        newName = existingName ?? StableIds.NewCustomStyleId();
        this.displayName = displayName.Trim();
        this.settings = settings;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return existingName == null ? "New border style" : "Edit border style"; }
    }

    /// <summary>The style made by the last successful Apply (for example to select it in the list), or null.</summary>
    public WalkStyle? Made { get; private set; }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (displayName.Length == 0)
        {
            return FeatureEdit.Refused("A border style needs a name.");
        }

        string name = newName;
        int version = 1;
        if (existingName != null)
        {
            WalkStyle? newest = features.NewestCustomStyles().Find(style => style.Name == existingName);
            if (newest == null)
            {
                return FeatureEdit.Refused("This border style no longer exists.");
            }

            version = newest.Version + 1;
        }

        try
        {
            Made = new WalkStyle(name, version, displayName, settings);
        }
        catch (ArgumentException problem)
        {
            return FeatureEdit.Refused(problem.Message);
        }

        return FeatureEdit.Done(features.WithCustomStyle(Made));
    }
}

/// <summary>Deletes a custom style (every version). Example: <c>editor.Execute(new DeleteCustomStyleCommand(style.Name))</c>.</summary>
public sealed class DeleteCustomStyleCommand : IFeatureCommand
{
    private readonly string styleName;

    /// <summary>Prepares the command.</summary>
    /// <param name="styleName">The style's name, for example "custom-7k2m9q4x1c0z".</param>
    public DeleteCustomStyleCommand(string styleName)
    {
        ArgumentNullException.ThrowIfNull(styleName);
        this.styleName = styleName;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete border style"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (features.NewestCustomStyles().Find(style => style.Name == styleName) == null)
        {
            return FeatureEdit.Refused("This border style no longer exists.");
        }

        return FeatureEdit.Done(features.WithoutCustomStyle(styleName));
    }
}
