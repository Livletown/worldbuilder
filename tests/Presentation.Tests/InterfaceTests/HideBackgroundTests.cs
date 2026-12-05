// HideBackgroundTests.cs
//
// WHAT: tests of the "Show the image" box (Background tab) and the matching
// View menu item: unticking either hides the background image from the map,
// and the other one follows.
//
// WHY: the project owner asked for a way to hide the background image
// without removing it from the map file.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class HideBackgroundTests
{
    [AvaloniaFact]
    public void Unticking_the_box_hides_the_image_and_the_menu_follows()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);
            CheckBox box = window.FindControl<CheckBox>("ShowImageCheck")!;
            CheckBox menuTick = window.FindControl<CheckBox>("ShowImageMenuCheck")!;
            Assert.True(window.BackgroundImageShown);

            box.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.BackgroundImageShown);
            Assert.False(menuTick.IsChecked);

            MenuItem item = window.FindControl<MenuItem>("ShowImageMenuItem")!;
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.BackgroundImageShown);
            Assert.True(box.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }
}
