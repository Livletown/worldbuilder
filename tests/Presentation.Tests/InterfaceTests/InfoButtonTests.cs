// InfoButtonTests.cs
//
// WHAT: tests of the "i" that shows an explanation (InfoButton.cs), with the
// mouse and the keys going through the window; and pictures of windows that
// use it, for the project owner (artifacts/visual-tests).

using Avalonia.LogicalTree;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class InfoButtonTests
{
    [AvaloniaFact]
    public void A_click_shows_the_explanation_and_Escape_closes_only_it()
    {
        bool closed = false;
        InfoButton info = new InfoButton("Left out of the lists, still drawn on the map.") { HorizontalAlignment = HorizontalAlignment.Center };
        Button close = new Button { Content = "Close", IsCancel = true };
        StackPanel content = new StackPanel { Margin = new Thickness(20) };
        content.Children.Add(new TextBox());  // the keyboard must stay on the "i", not go to the first box
        content.Children.Add(info);
        content.Children.Add(close);
        Window window = new Window { Content = content, Width = 400, Height = 300 };
        close.Click += (sender, e) => window.Close();
        window.Closed += (sender, e) => closed = true;
        window.Show();
        window.CaptureRenderedFrame()?.Dispose();  // lays the button out
        Assert.False(info.IsOpen);
        Point middle = info.TranslatePoint(new Point(info.Bounds.Width / 2, info.Bounds.Height / 2), window)!.Value;
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(info.IsOpen);
        MapImages.Save(window.CaptureRenderedFrame()!, "info-button-open.png");
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.False(info.IsOpen);
        Assert.False(closed);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Without_explanation_there_is_no_i()
    {
        InfoButton info = new InfoButton();
        Assert.False(info.IsVisible);
        info.Info = "Draw roughly.";
        Assert.True(info.IsVisible);
        info.Info = "";
        Assert.False(info.IsVisible);
    }

    [AvaloniaFact]
    public void A_click_on_another_i_opens_it_at_once_and_a_second_click_closes_it()
    {
        CustomStyleDialog dialog = new CustomStyleDialog(CustomStyleDraft.From(WalkStyles.Fjords, "Coast"), false);
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        MapImages.Save(dialog.CaptureRenderedFrame()!, "info-line-style.png");
        List<InfoButton> all = dialog.GetVisualDescendants().OfType<InfoButton>().Where(info => info.IsEffectivelyVisible).ToList();
        Assert.True(all.Count >= 10);
        InfoButton first = all[1];
        InfoButton second = all[6];
        Click(dialog, first);
        Assert.True(first.IsOpen);
        Click(dialog, second);
        Assert.False(first.IsOpen);
        Assert.True(second.IsOpen);
        Click(dialog, second);
        Assert.False(second.IsOpen);
        dialog.Close();
    }

    [AvaloniaFact]
    public void The_export_window_shows_only_the_choices_of_the_format()
    {
        ExportDialog dialog = new ExportDialog(new ExportChoices(false, 500, true, false, true, false, true, false, true), "Map mode: Culture.");
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        Control width = dialog.GetLogicalDescendants().OfType<NumericUpDown>().Single();
        Control dates = dialog.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "Every date as its own layer");
        Assert.True(width.IsEffectivelyVisible);
        Assert.False(dates.IsEffectivelyVisible);

        dialog.GetLogicalDescendants().OfType<RadioButton>().Single(button => button.Content as string == "SVG").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.False(width.IsEffectivelyVisible);
        Assert.Equal(ExportChoices.Default.Width, dialog.ReadChoices().Width);  // not the hidden 500: letters would be too large
        Assert.True(dates.IsEffectivelyVisible);
        dialog.Close();
    }

    // A real click in the middle of an "i".
    private static void Click(Window window, InfoButton info)
    {
        Point middle = info.TranslatePoint(new Point(info.Bounds.Width / 2, info.Bounds.Height / 2), window)!.Value;
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.CaptureRenderedFrame()?.Dispose();
    }
}
