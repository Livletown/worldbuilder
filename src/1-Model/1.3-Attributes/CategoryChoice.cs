// CategoryChoice.cs
//
// WHAT: one choice of a category attribute: for the attribute "Culture",
// the choices could be "Breton" (blue) and "Norman" (red).
//
// WHY AN ID AS WELL AS A NAME: provinces store the choice's ID, not its
// name, so renaming "Breton" to "Brezhoneg" changes one line, not
// thousands of provinces, and two choices may even share a name.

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
    /// <param name="favourite">True when the user starred it (format 1.10).</param>
    public CategoryChoice(string id, string name, MapColour colour, ExtraFields? extras = null, bool favourite = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Colour = colour;
        Extras = extras ?? ExtraFields.None;
        Favourite = favourite;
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

    /// <summary>A copy with the star set or taken away.</summary>
    /// <param name="favourite">True for a favourite.</param>
    /// <returns>The new choice (this one is unchanged).</returns>
    public CategoryChoice WithFavourite(bool favourite)
    {
        return new CategoryChoice(Id, Name, Colour, Extras, favourite);
    }
}
