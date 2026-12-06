// CategoryChoice.cs
//
// WHAT: one choice of a category attribute: for the attribute "Culture",
// the choices could be "Breton" (blue) and "Norman" (red).
//
// WHY AN ID AS WELL AS A NAME: provinces store the choice's ID, not its
// name, so renaming "Breton" to "Brezhoneg" changes one line, not
// thousands of provinces, and two choices may even share a name.
//
// NAME LIST (format 1.17): a choice may name a list of names kept in the
// app's settings ("Runian" -> "Runian names"); the Generate buttons then
// pick names from that list for the people and provinces that have this
// value (subset 1.10). Only the list's NAME is in the map, so the map
// stays small and works on a computer without that list.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// One choice of a category attribute (see the file header).
/// Example: <c>new CategoryChoice("ch-1", "Breton", new MapColour(58, 123, 213))</c>.
/// </summary>
public sealed class CategoryChoice
{
    /// <summary>Creates a choice.</summary>
    /// <param name="id">Its stable ID, for example from <see cref="StableIds.NewChoiceId"/>.</param>
    /// <param name="name">The name shown to the user (may be empty).</param>
    /// <param name="colour">Its colour on the map.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    /// <param name="favourite">True when the user starred it (format 1.11).</param>
    /// <param name="nameList">The name of the list of names for this value (format 1.17), or "" for none.</param>
    public CategoryChoice(string id, string name, MapColour colour, ExtraFields? extras = null, bool favourite = false, string nameList = "")
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Colour = colour;
        Extras = extras ?? ExtraFields.None;
        Favourite = favourite;
        NameList = (nameList ?? "").Trim();
    }

    /// <summary>The choice's stable ID.</summary>
    public string Id { get; }

    /// <summary>The name shown to the user.</summary>
    public string Name { get; }

    /// <summary>Its colour on the map.</summary>
    public MapColour Colour { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when the user starred this choice (shown in the Paint tool's short list).</summary>
    public bool Favourite { get; }

    /// <summary>The name of the list of names for this value (format 1.17), or "" for none.</summary>
    public string NameList { get; }

    /// <summary>A copy with the star set or taken away.</summary>
    /// <param name="favourite">True for a favourite.</param>
    /// <returns>The new choice (this one is unchanged).</returns>
    public CategoryChoice WithFavourite(bool favourite)
    {
        return new CategoryChoice(Id, Name, Colour, Extras, favourite, NameList);
    }

    /// <summary>A copy naming another list of names.</summary>
    /// <param name="nameList">The list's name, or "" for none.</param>
    /// <returns>The new choice (this one is unchanged).</returns>
    public CategoryChoice WithNameList(string nameList)
    {
        return new CategoryChoice(Id, Name, Colour, Extras, Favourite, nameList);
    }
}
