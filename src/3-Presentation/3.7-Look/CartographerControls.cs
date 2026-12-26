// CartographerControls.cs (subset 3.7 Look)
//
// WHAT: the colours of Avalonia's own controls (ticks, tabs, menus, number
// boxes...) in the "Cartographer" theme. Avalonia's "Fluent" theme computes
// about 800 named colours from a small palette of 28; this file gives it a
// palette of inks and papers, and answers with the result whenever a
// control asks for a colour while "Cartographer" is the theme.
//
// WHY A SECOND FLUENT THEME: Fluent accepts one palette for "Light" and one
// for "Dark", and no third one. So a hidden control carries a second Fluent
// theme whose "Light" is the parchment palette, and we read from it.
// Naming the 800 colours one by one instead would surely forget some, and
// each one forgotten is a grey or blue stain on the parchment.
//
// The colours written in CartographerColours.axaml win over these ones:
// App.axaml lists that file after this one.

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Worldbuilder.Presentation.Look;

/// <summary>Gives the colours of Avalonia's controls in the "Cartographer" theme (see the file header).</summary>
public sealed class CartographerControls : ResourceProvider
{
    private readonly Control carrier = new Control();

    /// <summary>Makes the hidden theme.</summary>
    public CartographerControls()
    {
        FluentTheme fluent = new FluentTheme();
        fluent.Palettes[ThemeVariant.Light] = MakePalette();
        carrier.Styles.Add(fluent);
    }

    /// <summary>Always true: it knows colours.</summary>
    public override bool HasResources => true;

    /// <summary>Answers a control that asks for a colour by its name.</summary>
    /// <param name="key">The name, for example "CheckBoxForegroundChecked".</param>
    /// <param name="theme">The theme in use.</param>
    /// <param name="value">The colour, when there is an answer.</param>
    /// <returns>False in the other themes, and for what is not a colour (Avalonia then looks elsewhere).</returns>
    public override bool TryGetResource(object key, ThemeVariant? theme, out object? value)
    {
        value = null;
        if (theme != UiThemes.CartographerVariant)
        {
            return false;
        }

        if (carrier.Styles.TryGetResource(key, ThemeVariant.Light, out object? found) && found is IBrush or Color)
        {
            value = found;
            return true;
        }

        return false;
    }

    // Fluent's names: "Base" is ink on paper, from faint (Low) to full
    // (High); "Alt" is clean paper; "Chrome" is the paper of menus and bars;
    // "List" is the shade behind a line of a list under the mouse. The first
    // two figures of an eight-figure colour say how opaque it is.
    private static ColorPaletteResources MakePalette()
    {
        return new ColorPaletteResources
        {
            Accent = Color.Parse("#8C2F22"),
            RegionColor = Color.Parse("#F0E2C2"),
            ErrorText = Color.Parse("#A51C14"),
            BaseHigh = Color.Parse("#33200F"),
            BaseMediumHigh = Color.Parse("#E033200F"),
            BaseMedium = Color.Parse("#C033200F"),
            BaseMediumLow = Color.Parse("#80553A1E"),
            BaseLow = Color.Parse("#40704A1C"),
            AltHigh = Color.Parse("#FCF6E4"),
            AltMediumHigh = Color.Parse("#CCFCF6E4"),
            AltMedium = Color.Parse("#99FCF6E4"),
            AltMediumLow = Color.Parse("#66FCF6E4"),
            AltLow = Color.Parse("#33FCF6E4"),
            ChromeWhite = Color.Parse("#FDF7E6"),
            ChromeLow = Color.Parse("#F6EBCF"),
            ChromeMediumLow = Color.Parse("#F6EBCF"),
            ChromeMedium = Color.Parse("#E9D8B0"),
            ChromeHigh = Color.Parse("#CDB380"),
            ChromeGray = Color.Parse("#7A6140"),
            ChromeDisabledHigh = Color.Parse("#D3BE92"),
            ChromeDisabledLow = Color.Parse("#8F7650"),
            ChromeAltLow = Color.Parse("#33200F"),
            ChromeBlackHigh = Color.Parse("#33200F"),
            ChromeBlackMedium = Color.Parse("#CC33200F"),
            ChromeBlackMediumLow = Color.Parse("#6633200F"),
            ChromeBlackLow = Color.Parse("#3333200F"),
            ListLow = Color.Parse("#50D2AC62"),
            ListMedium = Color.Parse("#90D2AC62"),
        };
    }
}
