// CityColouring.cs
//
// WHAT: what a map mode that also colours cities looks like (step 10c):
// one method giving a city's colour, or null for "draw it as usual".
//
// WHY A SEPARATE INTERFACE: most map modes (the "Provinces" mode, for
// example) say nothing about cities; they simply do not implement this, and
// cities keep their usual dark square. A map mode of a user-created
// attribute (AttributeColouring.cs) implements both, because since step 10c
// cities hold values of the same attributes as provinces.

using Avalonia.Media;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>
/// Gives cities a colour in a map mode (see the file header).
/// Example: <c>Color? fill = colouring.CityColourOf(city.Id);</c>.
/// </summary>
public interface ICityColouring
{
    /// <summary>The fill colour of a city's square.</summary>
    /// <param name="cityId">The city's ID.</param>
    /// <returns>The colour of its value, or null when it has none (it is then drawn as usual).</returns>
    Color? CityColourOf(string cityId);
}
