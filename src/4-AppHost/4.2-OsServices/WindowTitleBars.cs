// WindowTitleBars.cs (subset 4.2 OS services)
//
// WHAT: gives the title bar of every window (its name and the buttons that
// close it) the colours of the theme, when the theme has some: brown wood in
// the "Cartographer" theme. The other themes keep the bar of the computer.
//
// WHY HERE: the title bar is drawn by the operating system, not by the app;
// each system has its own way to ask for another colour.
//   - Windows 11: a system function, DwmSetWindowAttribute (Microsoft's
//     documentation: "DWMWINDOWATTRIBUTE", values 34, 35 and 36).
//   - Windows 10: the function refuses these values; the bar stays as it is.
//   - macOS: no such simple function; the bar stays as it is.
// A refusal is ignored on purpose: a colour must never stop the app.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;

namespace Worldbuilder.AppHost.OsServices;

/// <summary>Colours the title bars of the app's windows (see the file header).</summary>
public static class WindowTitleBars
{
    // Names of the theme's colours (CartographerColours.axaml in subset 3.7).
    private const string BackgroundName = "TitleBarBackgroundBrush";
    private const string TextName = "TitleBarTextBrush";

    // What Windows calls these colours, and its number for "the usual colour".
    private const int WindowsBorderColour = 34;
    private const int WindowsBarColour = 35;
    private const int WindowsTextColour = 36;
    private const uint WindowsUsualColour = 0xFFFFFFFF;

    /// <summary>Colours every window from now on: when it opens, and when the theme changes. Call it once, at start. Does nothing outside Windows.</summary>
    public static void Start()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        HashSet<Window> open = new HashSet<Window>();
        Window.WindowOpenedEvent.AddClassHandler(typeof(Window), (sender, e) =>
        {
            if (sender is Window window && open.Add(window))
            {
                Colour(window);
                window.ActualThemeVariantChanged += (theme, change) => Colour(window);
                window.Closed += (closed, change) => open.Remove(window);
            }
        }, RoutingStrategies.Direct);
    }

    /// <summary>A colour as Windows writes it: blue, green, red from the highest figures to the lowest.</summary>
    /// <param name="brush">The theme's colour; null for the computer's usual one.</param>
    /// <returns>The number. Example: red (255, 0, 0) gives 0x0000FF.</returns>
    internal static uint WindowsNumber(ISolidColorBrush? brush)
    {
        return brush == null ? WindowsUsualColour : (uint)((brush.Color.B << 16) | (brush.Color.G << 8) | brush.Color.R);
    }

    private static void Colour(Window window)
    {
        IPlatformHandle? handle = window.TryGetPlatformHandle();
        if (handle == null || window.WindowDecorations != WindowDecorations.Full)
        {
            return;  // no real window (tests), or one without a title bar (the welcome picture)
        }

        ISolidColorBrush? background = Find(window, BackgroundName);
        ISolidColorBrush? text = Find(window, TextName);
        try
        {
            Set(handle.Handle, WindowsBarColour, WindowsNumber(text == null ? null : background));
            Set(handle.Handle, WindowsBorderColour, WindowsNumber(text == null ? null : background));
            Set(handle.Handle, WindowsTextColour, WindowsNumber(text));
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            // A Windows without this function: the bar keeps its usual colours.
        }
    }

    private static ISolidColorBrush? Find(Window window, string name)
    {
        return window.TryFindResource(name, window.ActualThemeVariant, out object? found) ? found as ISolidColorBrush : null;
    }

    private static void Set(IntPtr window, int what, uint colour)
    {
        uint value = colour;
        _ = DwmSetWindowAttribute(window, what, ref value, sizeof(uint));  // the answer says "refused" on Windows 10
    }

    // Written in the system, not here: "extern" says so, and DllImport says in which file.
    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref uint value, int size);
}
