// CartographerThemeTests.cs (tests of subset 3.7 Look)
//
// WHAT: checks that nothing breaks the "Cartographer" theme. Its colours are
// all warm (brown, red, ochre, green), so a cold one (grey-blue, blue,
// violet) in a window comes from another theme: an "intruder". The windows
// are opened, menus and lists included, and their points are looked at.
// Pictures are saved for people (artifacts/visual-tests/cartographer-*.png).
// WHY: the project owner asked for "no intruder", and nobody can remember
// every corner of every window each time something is added.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.LookTests;

/// <summary>Tests of the "Cartographer" theme (see the file header).</summary>
public sealed class CartographerThemeTests
{
    // The share of points that may be cold: the blue tints of a few icons.
    private const double ColdShareAllowed = 0.0015;

    // How many cold points side by side make a stain.
    private const int PatchWidth = 4;

    /// <summary>Every icon has a drawing in ink: one that was forgotten would look like an icon of the sober themes.</summary>
    [AvaloniaFact]
    public void Every_icon_is_redrawn_in_ink()
    {
        string file = Path.Combine(MapImages.RepositoryFolder(), "src", "3-Presentation", "3.7-Look", "Icons.axaml");
        List<string> names = Regex.Matches(File.ReadAllText(file), "x:Key=\"(Icon\\.[A-Za-z]+)\"").Select(match => match.Groups[1].Value).ToList();
        Assert.True(names.Count > 30, "Only " + names.Count + " icons were found in Icons.axaml.");
        foreach (string name in names)
        {
            Assert.True(Application.Current!.TryGetResource(name, UiThemes.CartographerVariant, out object? shape) && shape is InkIcon, name + " has no drawing in CartographerIcons.axaml");
            Assert.True(Application.Current!.TryGetResource(name, ThemeVariant.Light, out object? line) && line is Geometry, name + " must stay a line in the sober themes");
        }
    }

    /// <summary>The colours of Avalonia's own controls come from the parchment palette, and only in this theme.</summary>
    /// <param name="name">A name of the Fluent theme.</param>
    [AvaloniaTheory]
    [InlineData("CheckBoxCheckBackgroundFillChecked")]
    [InlineData("RadioButtonOuterEllipseCheckedFill")]
    [InlineData("TabItemHeaderForegroundUnselected")]
    [InlineData("MenuFlyoutItemForeground")]
    [InlineData("SystemControlBackgroundAltHighBrush")]
    [InlineData("SystemRegionBrush")]
    [InlineData("SystemAccentColor")]
    public void Controls_take_the_parchment_palette(string name)
    {
        Color parchment = ColourOf(name, UiThemes.CartographerVariant);
        Assert.False(IsCold(parchment), name + " is " + parchment);
        Assert.NotEqual(parchment, ColourOf(name, ThemeVariant.Light));
    }

    /// <summary>The sheets of parchment have no holes when the computer enlarges its screen: the dark table must not show through.</summary>
    /// <param name="scale">How much the screen is enlarged. 2: a Mac's fine screen.</param>
    [AvaloniaTheory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void Parchment_has_no_holes_on_an_enlarged_screen(double scale)
    {
        Window window = new Window { Width = 800, Height = 700, Background = Brushes.Black, Content = new Border { [!Border.BackgroundProperty] = UiColours.Live(UiColours.PanelBrush) }, RequestedThemeVariant = UiThemes.CartographerVariant };
        window.Classes.Add("table");
        window.Show();
        window.SetRenderScaling(scale);
        Dispatcher.UIThread.RunJobs();
        using WriteableBitmap picture = window.CaptureRenderedFrame()!;
        for (int y = 20; y < picture.PixelSize.Height - 20; y += 10)
        {
            for (int x = 20; x < picture.PixelSize.Width - 20; x += 10)
            {
                Color point = MapImages.PixelAt(picture, x, y);
                Assert.True(point.R > 180, "At " + x + ", " + y + " the sheet is " + point);
            }
        }

        window.Close();
    }

    /// <summary>The main window with each of its menus open.</summary>
    [AvaloniaFact]
    public void No_menu_shows_a_cold_colour()
    {
        MainWindow window = Open();
        try
        {
            Check(window, "window");
            foreach (MenuItem menu in window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>())
            {
                menu.Open();
                Dispatcher.UIThread.RunJobs();
                Check(window, "menu-" + menu.Header!.ToString()!.Replace("_", "", System.StringComparison.Ordinal).ToLowerInvariant());
                menu.Close();
                Dispatcher.UIThread.RunJobs();
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>The tool bar of each tool, a list that is open, and the panels under the map.</summary>
    [AvaloniaFact]
    public void No_tool_or_panel_shows_a_cold_colour()
    {
        MainWindow window = Open();
        try
        {
            foreach (ToolChoice tool in System.Enum.GetValues<ToolChoice>())
            {
                window.PickTool(tool);
                Dispatcher.UIThread.RunJobs();
                Check(window, "tool-" + tool.ToString().ToLowerInvariant());
            }

            ComboBox modes = window.FindControl<ComboBox>("MapModeBox")!;
            modes.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Check(window, "open-list");
            modes.IsDropDownOpen = false;
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Small windows: settings, a question, the welcome picture.</summary>
    [AvaloniaFact]
    public void No_small_window_shows_a_cold_colour()
    {
        MainWindow window = Open();
        SplashWindow splash = new SplashWindow();
        splash.Card.Transitions = null;  // no fade-in: the picture is taken at once
        try
        {
            SettingsWindow settings = SettingsWindow.Show(window, new PreferenceKeeper());
            Check(settings, "settings");
            settings.Close();
            _ = KeyboardWindow.ShowAsync(window, new ShortcutKeys(new Dictionary<string, string>()));
            foreach (Window other in window.OwnedWindows.ToList())
            {
                Check(other, "keyboard");
                other.Close();
            }

            _ = ChoiceDialog.AskAsync(window, "About Worldbuilder", "A question with two answers?", "Yes", "No");
            foreach (Window other in window.OwnedWindows.ToList())
            {
                Check(other, "question");
                other.Close();
            }

            splash.Show();
            Check(splash, "welcome");
        }
        finally
        {
            splash.Close();
            window.Close();
        }
    }

    /// <summary>The frame's sides are cut in an odd number of parts, so that both ends are dark.</summary>
    /// <param name="length">A side's length.</param>
    /// <param name="expected">The parts.</param>
    [Theory]
    [InlineData(10, 1)]
    [InlineData(460, 11)]
    [InlineData(1000, 23)]
    public void The_frame_has_an_odd_number_of_parts(double length, int expected)
    {
        Assert.Equal(expected, MapFrame.PartsOf(length));
    }

    // An empty map: provinces have the user's own colours, cold ones too.
    private static MainWindow Open()
    {
        Application.Current!.RequestedThemeVariant = UiThemes.CartographerVariant;
        MainWindow window = new MainWindow { Width = 1280, Height = 800 };
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void Check(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        using WriteableBitmap picture = window.CaptureRenderedFrame()!;
        MapImages.Save(picture, "cartographer-" + name + ".png");
        int cold = 0;
        int all = 0;
        for (int y = 0; y < picture.PixelSize.Height; y += 2)
        {
            for (int x = 0; x + PatchWidth <= picture.PixelSize.Width; x += 2)
            {
                all++;
                cold += IsColdPatch(picture, x, y) ? 1 : 0;
            }
        }

        double share = (double)cold / all;
        Assert.True(share <= ColdShareAllowed, name + ": " + share.ToString("P2", System.Globalization.CultureInfo.InvariantCulture) + " of the points are cold; look at cartographer-" + name + ".png");
    }

    // Several cold points side by side: the edges of letters have single bluish
    // points in every theme (they are smoothed for flat screens).
    private static bool IsColdPatch(Bitmap picture, int x, int y)
    {
        for (int i = 0; i < PatchWidth; i++)
        {
            if (!IsCold(MapImages.PixelAt(picture, x + i, y)))
            {
                return false;
            }
        }

        return true;
    }

    // Grey counts as cold: every grey of this theme leans to brown. Nearly black and nearly white do not count.
    private static bool IsCold(Color colour)
    {
        int brightest = System.Math.Max(colour.R, System.Math.Max(colour.G, colour.B));
        int darkest = System.Math.Min(colour.R, System.Math.Min(colour.G, colour.B));
        return brightest > 60 && darkest < 250 && colour.B >= colour.R;
    }

    private static Color ColourOf(string name, ThemeVariant theme)
    {
        Assert.True(Application.Current!.TryGetResource(name, theme, out object? found), name + " is not known");
        return found is Color colour ? colour : ((ISolidColorBrush)found!).Color;
    }
}
