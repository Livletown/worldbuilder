// UiLetters.cs (subset 3.7 Look)
//
// WHAT: the names of the fonts and letter sizes of the interface, for
// controls made in C# code. The values are in Colours.axaml and, for the
// "Cartographer" theme, in CartographerColours.axaml.
//
// WHY NAMES AND NOT NUMBERS: letters of the same size do not look equally
// large in every font. The old-style letters of the "Cartographer" theme
// need about one pixel more than the others to be read as easily.
//
// Example: new TextBlock { Text = "alive", [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize) }

using Avalonia.Controls;

namespace Worldbuilder.Presentation.Look;

/// <summary>Names of fonts and letter sizes (see the file header).</summary>
public static class UiLetters
{
    /// <summary>The size of a remark beside ordinary text.</summary>
    public const string SmallSize = "SmallSize";

    /// <summary>The size of the smallest texts: dates in the boxes of a family tree.</summary>
    public const string TinySize = "TinySize";

    /// <summary>The font of everything (a name chosen by Avalonia's Fluent theme).</summary>
    public const string Font = "ContentControlThemeFontFamily";

    /// <summary>The font of the state's name on its card.</summary>
    public const string CardTitleFont = "CardTitleFont";

    /// <summary>The font of titles.</summary>
    public const string TitleFont = "TitleFont";

    /// <summary>How bold titles are: IM Fell English has no bold drawing.</summary>
    public const string TitleWeight = "TitleWeight";

    /// <summary>What a size is now, for controls that draw their text themselves.</summary>
    /// <param name="control">The control that draws.</param>
    /// <param name="name">One of the sizes above.</param>
    /// <returns>The size in pixels; 12 when the name is unknown, so a drawing never fails.</returns>
    public static double SizeOf(Control control, string name)
    {
        return control.TryFindResource(name, control.ActualThemeVariant, out object? found) && found is double size ? size : 12;
    }
}
