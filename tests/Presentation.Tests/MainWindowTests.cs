// MainWindowTests.cs
//
// WHAT: checks that the main window opens, has the right title and shows the version.
// WHY: this is step 0's whole visible result; if it breaks, nothing else can be tried.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FantasyMap.Presentation.Interface;
using Xunit;

namespace FantasyMap.Presentation.Tests;

/// <summary>Tests of the main window.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public void Main_window_opens_with_title_and_version()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            Assert.Equal("Worldbuilder", window.Title);
            TextBlock? versionText = window.FindControl<TextBlock>("VersionText");
            Assert.NotNull(versionText);
            Assert.StartsWith("Version ", versionText!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Version_has_no_build_suffix()
    {
        // "0.0.1+abc123" must be shown as "0.0.1". (While testing, the version
        // read is the test program's; every project shares the same number.)
        string version = MainWindow.DescribeVersion();
        Assert.DoesNotContain("+", version);
        Assert.NotEqual("", version);
    }
}
