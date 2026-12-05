// CityCommands.cs
//
// WHAT: the commands that add, move and delete a city, and the one that
// renames a river or a city (step 7b). Each is one undo step. None of them
// changes a province.
//
// WHY ONE RENAME FOR BOTH: renaming is the same action for a river and for
// a city; one command keeps the name panel simple.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds a city. Example: <c>editor.Execute(new AddCityCommand(city))</c>.</summary>
public sealed class AddCityCommand : IFeatureCommand
{
    private readonly City city;

    /// <summary>Prepares the command.</summary>
    /// <param name="city">The new city (its ID must not be used yet).</param>
    public AddCityCommand(City city)
    {
        ArgumentNullException.ThrowIfNull(city);
        this.city = city;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Add city"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (features.FindCity(city.Id) != null || features.FindRiver(city.Id) != null)
        {
            return FeatureEdit.Refused("This ID is already used.");
        }

        if (!double.IsFinite(city.Position.X) || !double.IsFinite(city.Position.Y))
        {
            return FeatureEdit.Refused("A city needs a real place on the map.");
        }

        return FeatureEdit.Done(features.WithCity(city));
    }
}

/// <summary>Moves a city. Example: <c>editor.Execute(new MoveCityCommand(city.Id, new Position(10, 20)))</c>.</summary>
public sealed class MoveCityCommand : IFeatureCommand
{
    private readonly string cityId;
    private readonly Position position;

    /// <summary>Prepares the command.</summary>
    /// <param name="cityId">The city.</param>
    /// <param name="position">Its new place, in map units.</param>
    public MoveCityCommand(string cityId, Position position)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        this.cityId = cityId;
        this.position = position;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Move city"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        City? city = features.FindCity(cityId);
        if (city == null)
        {
            return FeatureEdit.Refused("This city no longer exists.");
        }

        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            return FeatureEdit.Refused("A city needs a real place on the map.");
        }

        if (city.Position == position)
        {
            return FeatureEdit.Refused("Nothing changed.");
        }

        return FeatureEdit.Done(features.WithCity(city.WithPosition(position)));
    }
}

/// <summary>Deletes a city. Example: <c>editor.Execute(new DeleteCityCommand(city.Id))</c>.</summary>
public sealed class DeleteCityCommand : IFeatureCommand
{
    private readonly string cityId;

    /// <summary>Prepares the command.</summary>
    /// <param name="cityId">The city.</param>
    public DeleteCityCommand(string cityId)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        this.cityId = cityId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete city"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (features.FindCity(cityId) == null)
        {
            return FeatureEdit.Refused("This city no longer exists.");
        }

        return FeatureEdit.Done(features.WithoutCity(cityId));
    }
}

/// <summary>Renames a river or a city. Example: <c>editor.Execute(new RenameFeatureCommand(city.Id, "Kemper"))</c>.</summary>
public sealed class RenameFeatureCommand : IFeatureCommand
{
    private readonly string featureId;
    private readonly string name;

    /// <summary>Prepares the command.</summary>
    /// <param name="featureId">The river's or the city's ID.</param>
    /// <param name="name">The new name (may be empty).</param>
    public RenameFeatureCommand(string featureId, string name)
    {
        ArgumentNullException.ThrowIfNull(featureId);
        ArgumentNullException.ThrowIfNull(name);
        this.featureId = featureId;
        this.name = name;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Rename"; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        River? river = features.FindRiver(featureId);
        if (river != null)
        {
            return river.Name == name
                ? FeatureEdit.Refused("Nothing changed.")
                : FeatureEdit.Done(features.WithRiver(river.WithName(name)));
        }

        City? city = features.FindCity(featureId);
        if (city != null)
        {
            return city.Name == name
                ? FeatureEdit.Refused("Nothing changed.")
                : FeatureEdit.Done(features.WithCity(city.WithName(name)));
        }

        return FeatureEdit.Refused("This river or city no longer exists.");
    }
}
