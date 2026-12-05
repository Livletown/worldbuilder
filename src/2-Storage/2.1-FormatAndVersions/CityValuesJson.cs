// CityValuesJson.cs
//
// WHAT: reads the cities' "values" and "history" (format 1.7, step 10c),
// once the attributes and dates are known. FeaturesJson.cs only notes
// where they are while reading the cities; they are written by FeaturesJson
// too, exactly like a province's (ProvinceValuesJson.cs, HistoryJson.cs).
//
// WHY FORGIVING: a 1.6 app keeps a city's "values" and "history" as unknown
// fields, untouched. If its user then deletes an attribute, a choice or a
// date, the kept city values name something that no longer exists.
// Refusing the whole map for that would punish the user for using an older
// app, so every problem found here is thrown away and the wrong value is
// simply left out. (A "values" or "history" that is not an object at all is
// still refused, by FeaturesJson: no app writes that.)

using System.Collections.Generic;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads the cities' values and history, leaving out wrong ones (see the file header).</summary>
internal static class CityValuesJson
{
    /// <summary>Adds the cities' starting values and dated changes.</summary>
    /// <param name="book">The attributes, with the provinces' values already read.</param>
    /// <param name="timeline">The history's dates.</param>
    /// <param name="changes">The provinces' dated changes, already read.</param>
    /// <param name="cityValues">The cities' "values" objects (from FeaturesJson.Read).</param>
    /// <param name="cityHistory">The cities' "history" objects.</param>
    /// <returns>The book and the changes with the cities' values added.</returns>
    public static (AttributeBook Book, ChangeLog Changes) ReadAll(AttributeBook book, Timeline timeline, ChangeLog changes,
        List<FoundValues> cityValues, List<FoundValues> cityHistory)
    {
        List<string> forgiven = new List<string>();
        AttributeBook withCities = ProvinceValuesJson.ReadAll(book, cityValues, forgiven);
        ChangeLog allChanges = HistoryJson.ReadAll(withCities, timeline, cityHistory, forgiven, changes);
        return (withCities, allChanges);
    }
}
