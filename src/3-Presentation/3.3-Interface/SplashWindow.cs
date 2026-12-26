// SplashWindow.cs (subset 3.3 Interface)
//
// WHAT: the small window shown for a few seconds when the app starts: the
// app's icon, the name "Worldbuilder", a short motto and the version, on
// a parchment-coloured card with a double frame, like an old map.
// In the "Cartographer" theme the card is a map on a wooden table instead
// (SplashWindowTable.cs).
// StartupSplash.cs decides when it opens and closes; this file only
// decides how it looks.
//
// WHY: the project owner asked for a "beautiful screen with the app logo
// and its name" for 3 seconds at start (0.37.0). The colours are taken
// from the icon itself (packaging/icon/worldbuilder-icon.svg: parchment
// #E6D0A4, frame #C8A06A, banner red #A3302E, pole brown #6E4126), so
// the card and the icon look like one picture.
// Built in code (no .axaml file), like the other small windows of this
// subset. It has no title bar (WindowDecorations.None): a splash screen
// is a picture, not a window to move or resize. A click or any key
// skips it (StartupSplash listens to "SkipRequested"; a key may not
// reach a window without a title bar on macOS, a click always does).

using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The start-up picture: icon, name, motto and version (see the file header).
/// Example: <c>new SplashWindow().Show();</c>; StartupSplash closes it.
/// </summary>
public sealed partial class SplashWindow : Window
{
    /// <summary>The window's width in pixels (at 100 % screen scale).</summary>
    public const double CardWidth = 560;

    /// <summary>The window's height in pixels (at 100 % screen scale).</summary>
    public const double CardHeight = 420;

    /// <summary>The motto under the name.</summary>
    public const string Motto = "Maps, realms and their histories";

    // Where the icon picture is inside the app (see Worldbuilder.Presentation.csproj).
    private const string IconAddress = "avares://Worldbuilder.Presentation/Assets/worldbuilder-icon-1024.png";
    private const string WindowIconAddress = "avares://Worldbuilder.Presentation/Assets/worldbuilder.ico";

    // The icon is drawn 190 pixels wide; it is read at twice that, so it
    // stays sharp on screens scaled to 200 % and uses little memory.
    private const int IconDrawnWidth = 190;

    // Colours from the icon (see the file header).
    private static readonly Color LightParchment = Color.Parse("#F6ECD4");
    private static readonly Color Parchment = Color.Parse("#E6D0A4");
    private static readonly Color Frame = Color.Parse("#C8A06A");
    private static readonly Color DarkBrown = Color.Parse("#5A361E");
    private static readonly Color Brown = Color.Parse("#8A6440");
    private static readonly Color BannerRed = Color.Parse("#A3302E");

    private readonly Bitmap? icon;
    private readonly Control card;

    /// <summary>Builds the card. Its drawing fades in when the window opens.</summary>
    public SplashWindow()
    {
        Title = "Worldbuilder";
        Width = CardWidth;
        Height = CardHeight;
        CanResize = false;
        WindowDecorations = WindowDecorations.None;   // no title bar, no border from the system
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = true;                          // so the user sees the app is starting
        Topmost = false;                               // never hide other programs' windows
        Classes.Add("picture");   // no sheet of parchment around it, as other windows have (Styles.axaml in 3.7)
        bool onTable = Application.Current?.ActualThemeVariant == UiThemes.CartographerVariant;
        if (!onTable)
        {
            Background = new SolidColorBrush(Parchment);  // else the table, from the theme
        }

        icon = LoadIcon();
        Icon = new WindowIcon(AssetLoader.Open(new Uri(WindowIconAddress)));   // the same small icon as the main window
        card = onTable ? BuildSheetOnTable(BuildWords()) : BuildCard(BuildWords());
        Content = card;

        // The card's drawing fades in over half a second, on the window's
        // own parchment colour (a "transition" animates any change of
        // Opacity). Only the content fades, not the window itself: a
        // see-through window is not supported the same way everywhere, and
        // could flash black while opening.
        card.Opacity = 0;
        card.Transitions = new Transitions
        {
            new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(500) },
        };
        Opened += (sender, e) => card.Opacity = 1;

        PointerPressed += (sender, e) => SkipRequested?.Invoke(this, EventArgs.Empty);
        KeyDown += (sender, e) => SkipRequested?.Invoke(this, EventArgs.Empty);
        // Safe once closed: a closed window no longer draws its picture.
        Closed += (sender, e) => icon?.Dispose();
    }

    /// <summary>Raised when the user clicks the card or presses a key: open the main window now.</summary>
    public event EventHandler? SkipRequested;

    /// <summary>The card inside the window, which fades in (for tests: they switch the fade off).</summary>
    internal Control Card
    {
        get { return card; }
    }

    /// <summary>True when the icon picture was found and is shown (for tests).</summary>
    internal bool ShowsIcon
    {
        get { return icon != null; }
    }

    /// <summary>The version line shown at the bottom, for example "Version 0.37.0" (for tests).</summary>
    internal static string VersionLine()
    {
        return "Version " + MainWindow.DescribeVersion();
    }

    // The icon, the name, a small ornament, the motto and the version.
    private Grid BuildWords()
    {
        StackPanel middle = new StackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (icon != null)
        {
            middle.Children.Add(new Image
            {
                Source = icon,
                Width = IconDrawnWidth,
                Height = IconDrawnWidth,
                Margin = new Thickness(0, 0, 0, 8),
            });
        }

        middle.Children.Add(new TextBlock
        {
            Text = "Worldbuilder",
            FontSize = 46,
            [!TextBlock.FontFamilyProperty] = UiColours.Live(UiLetters.TitleFont),
            [!TextBlock.FontWeightProperty] = UiColours.Live(UiLetters.TitleWeight),
            LetterSpacing = 1.5,
            Foreground = new SolidColorBrush(DarkBrown),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        middle.Children.Add(BuildOrnament());
        middle.Children.Add(new TextBlock
        {
            Text = Motto,
            FontSize = 16,
            FontStyle = FontStyle.Italic,
            Foreground = new SolidColorBrush(Brown),
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        TextBlock version = new TextBlock
        {
            Text = VersionLine(),
            FontSize = 12.5,
            Foreground = new SolidColorBrush(DarkBrown),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 14),
        };

        Grid inside = new Grid();
        inside.Children.Add(middle);
        inside.Children.Add(version);
        return inside;
    }

    // The card of the sober themes: an outer dark frame, a thin golden line inside it, then the words.
    private static Border BuildCard(Control inside)
    {
        // The golden line, 6 pixels inside the dark frame, as on old maps.
        Border goldenLine = new Border
        {
            BorderBrush = new SolidColorBrush(Frame),
            BorderThickness = new Thickness(2),
            Margin = new Thickness(6),
            Child = inside,
        };

        // The paper: lighter in the middle-top, darker at the edges, as if lit from above.
        RadialGradientBrush paper = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.35, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.35, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.8, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.8, RelativeUnit.Relative),
        };
        paper.GradientStops.Add(new GradientStop(LightParchment, 0));
        paper.GradientStops.Add(new GradientStop(Parchment, 1));

        return new Border
        {
            Background = paper,
            BorderBrush = new SolidColorBrush(DarkBrown),
            BorderThickness = new Thickness(3),
            Child = goldenLine,
        };
    }

    // A line, a red diamond, a line: a small divider between the name and the motto.
    private static Control BuildOrnament()
    {
        StackPanel row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 2),
        };
        row.Children.Add(new Border { Width = 90, Height = 1.5, Background = new SolidColorBrush(Frame), VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new Border
        {
            Width = 9,
            Height = 9,
            Background = new SolidColorBrush(BannerRed),
            RenderTransform = new RotateTransform(45),   // a square turned by 45 degrees is a diamond
            VerticalAlignment = VerticalAlignment.Center,
        });
        row.Children.Add(new Border { Width = 90, Height = 1.5, Background = new SolidColorBrush(Frame), VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    // Reads the icon picture built into the app. Returns null (no picture,
    // the name alone is shown) rather than stopping the app if it is missing:
    // a splash screen must never prevent the app from starting.
    private static Bitmap? LoadIcon()
    {
        try
        {
            using System.IO.Stream stream = AssetLoader.Open(new Uri(IconAddress));
            return Bitmap.DecodeToWidth(stream, IconDrawnWidth * 2, BitmapInterpolationMode.HighQuality);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
