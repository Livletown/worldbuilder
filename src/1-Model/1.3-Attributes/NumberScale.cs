// NumberScale.cs
//
// WHAT: how a number attribute is coloured: the value shown with the "low"
// colour, the value shown with the "high" colour, and a smooth blend in
// between. Values below the low end get the low colour, values above the
// high end the high colour.
//
// WHY THE USER CHOOSES THE ENDS: the app cannot guess what "a lot" means
// (100 people or 10 million); a fixed scale also keeps colours the same
// when one province's value changes, unlike a scale stretched to the
// smallest and largest values on the map.

using System;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// The colour scale of a number attribute (see the file header).
/// Example: <c>new NumberScale(0, 100000, white, darkGreen)</c>.
/// </summary>
public sealed record NumberScale
{
    /// <summary>Creates a scale.</summary>
    /// <param name="low">The value shown with the low colour.</param>
    /// <param name="high">The value shown with the high colour; must be above low.</param>
    /// <param name="lowColour">The colour of low values.</param>
    /// <param name="highColour">The colour of high values.</param>
    /// <exception cref="ArgumentException">When low or high is not a finite number, or high is not above low.</exception>
    public NumberScale(double low, double high, MapColour lowColour, MapColour highColour)
    {
        if (!IsValid(low, high))
        {
            throw new ArgumentException("The scale needs two finite numbers, the high end above the low end.");
        }

        Low = low;
        High = high;
        LowColour = lowColour;
        HighColour = highColour;
    }

    /// <summary>The value shown with the low colour.</summary>
    public double Low { get; }

    /// <summary>The value shown with the high colour.</summary>
    public double High { get; }

    /// <summary>The colour of low values.</summary>
    public MapColour LowColour { get; }

    /// <summary>The colour of high values.</summary>
    public MapColour HighColour { get; }

    /// <summary>True when two numbers can be the ends of a scale.</summary>
    /// <param name="low">The low end.</param>
    /// <param name="high">The high end.</param>
    /// <returns>True when both are finite, high is above low, and the distance between them is finite.</returns>
    public static bool IsValid(double low, double high)
    {
        // The width (high - low) must be finite too: from -1e308 to 1e308
        // it would be "infinity", and every value would get the low colour.
        return double.IsFinite(low) && double.IsFinite(high) && high > low && double.IsFinite(high - low);
    }

    /// <summary>The colour of a value on this scale.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The blended colour. Example: on 0 to 10, 5 gives the colour half-way.</returns>
    public MapColour ColourOf(double value)
    {
        return MapColour.Blend(LowColour, HighColour, (value - Low) / (High - Low));
    }
}
