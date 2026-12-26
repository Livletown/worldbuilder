// Contrast.cs (tests of subset 3.7 Look)
//
// WHAT: how well a text can be read on its background: the contrast ratio,
// from 1 (same colour) to 21 (black on white).
// WHY: a theme may choose any colours, so the tests ask for a readable
// text, not for one precise colour. The formula and the limit of 4.5 for
// ordinary text come from the Web Content Accessibility Guidelines 2.1
// (W3C, 2018), "contrast (minimum)" and "relative luminance".

using System;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Tests.LookTests;

/// <summary>Measures contrast (see the file header).</summary>
internal static class Contrast
{
    /// <summary>The smallest contrast at which ordinary text is considered readable.</summary>
    public const double Readable = 4.5;

    /// <summary>The contrast between two colours.</summary>
    /// <param name="first">One colour.</param>
    /// <param name="second">The other one.</param>
    /// <returns>From 1 to 21.</returns>
    public static double Between(IBrush? first, IBrush? second)
    {
        double one = Luminance(((ISolidColorBrush)first!).Color);
        double two = Luminance(((ISolidColorBrush)second!).Color);
        return (Math.Max(one, two) + 0.05) / (Math.Min(one, two) + 0.05);
    }

    private static double Luminance(Color colour)
    {
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    private static double Linear(byte channel)
    {
        double share = channel / 255.0;
        return share <= 0.03928 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }
}
