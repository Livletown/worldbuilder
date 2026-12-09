// TextStyle.cs
//
// WHAT: the styles a part of a history text can have: bold, italic,
// underlined, or any mix of the three (format 1.25).
//
// WHY "FLAGS": a part can be bold AND italic at once. A [Flags] enum keeps
// each style in its own bit (1, 2, 4), so a mix is the sum of its styles:
// Bold | Italic = 3. "style & TextStyle.Bold" tells whether bold is in a mix.
// (Microsoft's C# guide, "Enumeration types as bit flags", describes this.)

using System;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// The styles of a part of a text (see the file header).
/// Example: <c>TextStyle.Bold | TextStyle.Underline</c> is bold and underlined.
/// </summary>
[Flags]
public enum TextStyle
{
    /// <summary>Plain text.</summary>
    None = 0,

    /// <summary>Bold (thick letters).</summary>
    Bold = 1,

    /// <summary>Italic (slanted letters).</summary>
    Italic = 2,

    /// <summary>Underlined.</summary>
    Underline = 4,
}
