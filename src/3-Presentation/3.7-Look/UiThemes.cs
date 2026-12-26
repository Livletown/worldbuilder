// UiThemes.cs (subset 3.7 Look)
//
// WHAT: the themes a user can choose in the settings window, each with the
// name saved in the settings file, the name shown, and the "theme variant"
// Avalonia uses to pick the right colours in Colours.axaml.
//
// WHY A LIST: a new theme is one more line here and one more dictionary in
// Colours.axaml; the settings window and the app read this list.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Styling;

namespace Worldbuilder.Presentation.Look;

/// <summary>One theme of the interface.</summary>
/// <param name="Id">The name in the settings file; never changes. Example: "dark".</param>
/// <param name="Name">The name shown to people. Example: "Dark".</param>
/// <param name="Variant">Which colours of Colours.axaml it uses.</param>
public sealed record UiTheme(string Id, string Name, ThemeVariant Variant);

/// <summary>The themes of the interface (see the file header).</summary>
public static class UiThemes
{
    /// <summary>Every theme, in the order shown. The first one is used when nothing was chosen.</summary>
    public static readonly IReadOnlyList<UiTheme> All = new List<UiTheme>
    {
        new UiTheme("system", "Like the computer", ThemeVariant.Default),
        new UiTheme("light", "Light", ThemeVariant.Light),
        new UiTheme("dark", "Dark", ThemeVariant.Dark),
    };

    /// <summary>The theme of a name.</summary>
    /// <param name="id">The name in the settings file.</param>
    /// <returns>The theme; the first one for an unknown name (a theme of a newer version).</returns>
    public static UiTheme Find(string? id)
    {
        foreach (UiTheme theme in All)
        {
            if (theme.Id == id)
            {
                return theme;
            }
        }

        return All[0];
    }

    /// <summary>Shows the whole app in a theme, at once.</summary>
    /// <param name="app">The running app.</param>
    /// <param name="id">The theme's name in the settings file.</param>
    public static void Apply(Application app, string? id)
    {
        System.ArgumentNullException.ThrowIfNull(app);
        app.RequestedThemeVariant = Find(id).Variant;
    }
}
