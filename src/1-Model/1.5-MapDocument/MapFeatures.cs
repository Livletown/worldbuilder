// MapFeatures.cs
//
// WHAT: the rivers and cities of a map (step 7b): the "map features", which
// are drawn on the map but are not provinces.
//
// WHY NEVER CHANGED IN PLACE: like the attribute book (AttributeBook.cs in
// 1.3), a MapFeatures is never changed; each change makes a new one. An undo
// step then simply keeps the features before and after (HistoryEntry.cs).
// The lists are small (hundreds of rivers and cities, not millions), so
// copying them on each change costs little [inferred: about a microsecond
// per river or city].

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.MapDocument;

/// <summary>
/// The rivers and cities of a map (see the file header).
/// Example: <c>MapFeatures.Empty.WithCity(new City(...))</c>.
/// </summary>
public sealed class MapFeatures
{
    /// <summary>No river, no city.</summary>
    public static readonly MapFeatures Empty = new MapFeatures(new List<River>(), new List<City>());

    private readonly List<River> rivers;
    private readonly List<City> cities;

    /// <summary>Creates a set of features (the lists are copied).</summary>
    /// <param name="rivers">The rivers, in file order.</param>
    /// <param name="cities">The cities, in file order.</param>
    /// <exception cref="ArgumentException">When two rivers or two cities have the same ID.</exception>
    public MapFeatures(IEnumerable<River> rivers, IEnumerable<City> cities)
    {
        ArgumentNullException.ThrowIfNull(rivers);
        ArgumentNullException.ThrowIfNull(cities);
        this.rivers = new List<River>(rivers);
        this.cities = new List<City>(cities);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (River river in this.rivers)
        {
            if (!ids.Add(river.Id))
            {
                throw new ArgumentException("Two rivers have the ID '" + river.Id + "'.", nameof(rivers));
            }
        }

        foreach (City city in this.cities)
        {
            if (!ids.Add(city.Id))
            {
                throw new ArgumentException("The city ID '" + city.Id + "' is used twice.", nameof(cities));
            }
        }
    }

    /// <summary>The rivers, in file order.</summary>
    public IReadOnlyList<River> Rivers
    {
        get { return rivers; }
    }

    /// <summary>The cities, in file order.</summary>
    public IReadOnlyList<City> Cities
    {
        get { return cities; }
    }

    /// <summary>Finds a river.</summary>
    /// <param name="riverId">Its ID.</param>
    /// <returns>The river, or null.</returns>
    public River? FindRiver(string riverId)
    {
        foreach (River river in rivers)
        {
            if (river.Id == riverId)
            {
                return river;
            }
        }

        return null;
    }

    /// <summary>Finds a city.</summary>
    /// <param name="cityId">Its ID.</param>
    /// <returns>The city, or null.</returns>
    public City? FindCity(string cityId)
    {
        foreach (City city in cities)
        {
            if (city.Id == cityId)
            {
                return city;
            }
        }

        return null;
    }

    /// <summary>These features with a river added, or replaced (same ID, same place in the list).</summary>
    /// <param name="river">The river.</param>
    /// <returns>New features.</returns>
    public MapFeatures WithRiver(River river)
    {
        ArgumentNullException.ThrowIfNull(river);
        List<River> newRivers = new List<River>(rivers);
        int index = newRivers.FindIndex(existing => existing.Id == river.Id);
        if (index >= 0)
        {
            newRivers[index] = river;
        }
        else
        {
            newRivers.Add(river);
        }

        return new MapFeatures(newRivers, cities);
    }

    /// <summary>These features without a river.</summary>
    /// <param name="riverId">The river's ID (nothing happens when there is none).</param>
    /// <returns>New features.</returns>
    public MapFeatures WithoutRiver(string riverId)
    {
        List<River> newRivers = new List<River>(rivers);
        newRivers.RemoveAll(existing => existing.Id == riverId);
        return new MapFeatures(newRivers, cities);
    }

    /// <summary>These features with a city added, or replaced (same ID, same place in the list).</summary>
    /// <param name="city">The city.</param>
    /// <returns>New features.</returns>
    public MapFeatures WithCity(City city)
    {
        ArgumentNullException.ThrowIfNull(city);
        List<City> newCities = new List<City>(cities);
        int index = newCities.FindIndex(existing => existing.Id == city.Id);
        if (index >= 0)
        {
            newCities[index] = city;
        }
        else
        {
            newCities.Add(city);
        }

        return new MapFeatures(rivers, newCities);
    }

    /// <summary>These features without a city.</summary>
    /// <param name="cityId">The city's ID (nothing happens when there is none).</param>
    /// <returns>New features.</returns>
    public MapFeatures WithoutCity(string cityId)
    {
        List<City> newCities = new List<City>(cities);
        newCities.RemoveAll(existing => existing.Id == cityId);
        return new MapFeatures(rivers, newCities);
    }

    /// <summary>The same features, but no river keeps a channel record (for a picture saved to a file).</summary>
    /// <returns>New features, or these when no river has a record.</returns>
    public MapFeatures WithoutRecords()
    {
        bool anyRecord = false;
        List<River> newRivers = new List<River>();
        foreach (River river in rivers)
        {
            anyRecord = anyRecord || river.ChannelRecord != null;
            newRivers.Add(river.ChannelRecord == null ? river : river.WithEffects(river.Effects, null));
        }

        return anyRecord ? new MapFeatures(newRivers, cities) : this;
    }
}
