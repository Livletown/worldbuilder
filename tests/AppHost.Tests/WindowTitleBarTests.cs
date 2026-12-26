// WindowTitleBarTests.cs
//
// WHAT: tests of the colours given to Windows for title bars (WindowTitleBars.cs).
// The call to Windows itself can only be seen on a Windows 11 screen.

using Avalonia.Media;
using Worldbuilder.AppHost.OsServices;
using Xunit;

namespace Worldbuilder.AppHost.Tests;

public sealed class WindowTitleBarTests
{
    [Fact]
    public void Windows_reads_colours_from_blue_to_red()
    {
        Assert.Equal(0x1D2F4Au, WindowTitleBars.WindowsNumber(new SolidColorBrush(Color.FromRgb(0x4A, 0x2F, 0x1D))));
        Assert.Equal(0xFFFFFFFFu, WindowTitleBars.WindowsNumber(null));  // "the usual colour"
    }
}
