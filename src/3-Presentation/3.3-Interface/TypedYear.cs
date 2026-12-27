// TypedYear.cs (subset 3.3 Interface)
//
// WHAT: reads a year typed in a box of "Generate people" ("1066", "-44").

using System.Globalization;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Reads years from boxes (see the file header).</summary>
internal static class TypedYear
{
    /// <summary>Reads the year in a box.</summary>
    /// <param name="box">The box.</param>
    /// <param name="year">The year, or 0 when it is not a number.</param>
    /// <returns>True when it is a number.</returns>
    public static bool TryRead(TextBox box, out double year)
    {
        return double.TryParse((box.Text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out year) && double.IsFinite(year);
    }

    /// <summary>Writes a year in a box, or empties it.</summary>
    /// <param name="box">The box.</param>
    /// <param name="year">The year, or null for none.</param>
    public static void Write(TextBox box, double? year)
    {
        box.Text = year == null ? "" : year.Value.ToString(CultureInfo.InvariantCulture);
    }
}
