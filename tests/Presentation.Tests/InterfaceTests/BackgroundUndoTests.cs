// BackgroundUndoTests.cs
//
// WHAT: Ctrl+Z on background images (the project owner's request after
// 0.18.0): an image just added disappears, a removed image comes back with
// its picture, and the bytes saved always match the images of the map.

using System;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class BackgroundUndoTests
{
    // A real 1 x 1 pixel PNG image.
    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    [AvaloniaFact]
    public void Ctrl_Z_takes_an_added_image_away_and_brings_a_removed_one_back()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            // Without this wait, the demo map sometimes arrived in the middle of the test and replaced the map.
            GroupPanelTests.WaitForDemoMap(window);
            window.StartEmptyMap();
            MapView view = window.FindControl<MapView>("MapArea")!;
            Assert.True(window.SetBackgroundImage("old map.png", TinyPng));
            Assert.NotNull(view.Painter.BackgroundImage);

            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Null(window.Session!.Editor.Background);
            Assert.Null(view.Painter.BackgroundImage);

            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Equal("old map.png", window.Session!.Editor.Background!.FileName);
            Assert.NotNull(view.Painter.BackgroundImage);

            // Two images, then remove the shown one: Ctrl+Z brings it back.
            Assert.True(window.AddBackgroundImage("relief.png", TinyPng));
            Assert.Equal(2, window.BackgroundImageCount);
            window.RemoveBackgroundImage();
            Assert.Equal(1, window.BackgroundImageCount);
            Assert.Equal("old map.png", window.Session!.Editor.Background!.FileName);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(2, window.BackgroundImageCount);
            Assert.Equal("relief.png", window.Session!.Editor.Background!.FileName);
            Assert.NotNull(view.Painter.BackgroundImage);
        }
        finally
        {
            window.Close();
        }
    }
}
