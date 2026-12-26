// City.cs
//
// WHAT: a city (step 7b): a named place on the map, drawn as a small
// square. It is not a province and changes no province.
//
// WHY SO LITTLE: the project owner's wish (5 December 2026): "cities are just squares on
// the map (for now)". Sizes, icons or a link to a province can be added
// later as new fields; a file field this version does not know is kept
// (Extras).
//
// A city is never changed: WithName and WithPosition make a new one. That
// keeps undo simple (MapFeatures.cs).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A city. Example: <c>new City(StableIds.NewCityId(), "Kemper", new Position(120, 80))</c>.</summary>
public sealed class City
{
    /// <summary>Creates a city.</summary>
    /// <param name="id">Its ID, for example from <see cref="StableIds.NewCityId"/>.</param>
    /// <param name="name">Its name (may be empty).</param>
    /// <param name="position">Where it is, in map units.</param>
    /// <param name="extras">Fields from a newer app version, kept unchanged (null means none).</param>
    public City(string id, string name, Position position, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Position = position;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The city's ID.</summary>
    public string Id { get; }

    /// <summary>The city's name.</summary>
    public string Name { get; }

    /// <summary>Where the city is, in map units.</summary>
    public Position Position { get; }

    /// <summary>Fields from a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>The same city with another name.</summary>
    /// <param name="name">The new name.</param>
    /// <returns>A new city.</returns>
    public City WithName(string name)
    {
        return new City(Id, name, Position, Extras);
    }

    /// <summary>The same city at another place.</summary>
    /// <param name="position">The new place.</param>
    /// <returns>A new city.</returns>
    public City WithPosition(Position position)
    {
        return new City(Id, Name, position, Extras);
    }
}
