// ConquestsWindowTests.cs
//
// WHAT: the Conquests window (View menu) with the main window beside it: the
// two dates, the colours of the map, the legend, the status line, the way back
// to the ordinary map mode, and the exports. On the example world, where
// Estval takes the Goldcoast from Valmere in 1066, in a war.

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ConquestsWindowTests
{
    private static MainWindow Open(out ConquestsWindow conquests, bool demo = true)
    {
        MainWindow window = new MainWindow();
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        if (!demo)
        {
            window.StartEmptyMap();
        }

        Dispatcher.UIThread.RunJobs();
        if (demo)
        {
            window.ShowMapMode(ExampleWorld.StatesId);
            window.Session!.Editor.ShowDate("dt-1066");
        }

        window.FindControl<MenuItem>("ConquestsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        conquests = ToolWindows.FindOpen<ConquestsWindow>(window, one => true)!;
        return window;
    }

    [AvaloniaFact]
    public void It_opens_on_the_date_of_the_map_and_the_one_before_and_shows_the_front()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        ConquestView view = window.Conquests!;
        Assert.Equal(("dt-1000", "dt-1066"), (view.Choices.FromDateId, view.ToDateId));
        Assert.All(view.Changes, change => Assert.Equal((LandChangeKind.Conquered, "st-estval"), (change.Kind, change.GainerId)));
        Assert.NotEmpty(Assert.Single(view.Fronts).Arrows);

        MapView map = window.FindControl<MapView>("MapArea")!;
        Assert.IsType<ConquestColouring>(map.Painter.Colouring);
        Assert.Same(view, map.Painter.Conquests);
        Assert.Contains("Conquests", window.FindControl<LegendBox>("Legend")!.Shown!.Title, StringComparison.Ordinal);
        Assert.Equal(3, conquests.StateList.ItemCount);  // all, Estval, Valmere
        Assert.Contains("Conquered in a war: Estval from Valmere, Year 1066", conquests.DetailsShown, StringComparison.Ordinal);
        Assert.Equal("", conquests.ProblemShown);
        window.Close();
    }

    [AvaloniaFact]
    public void The_second_date_is_the_date_of_the_map_both_ways()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        window.RunCommand("NextDate");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("dt-1204", window.Conquests!.ToDateId);
        Assert.Equal(3, conquests.ToBox.SelectedIndex);
        Assert.Contains(window.Conquests.Changes, change => change.SinceDateId == "dt-1204");

        conquests.ToBox.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("dt-1000", window.Session!.Editor.ShownDateId);
        Assert.Contains("must come after", conquests.ProblemShown, StringComparison.Ordinal);

        conquests.FromBox.SelectedIndex = 0;  // the start; nothing moved before 1066
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("No province changed hands", conquests.ProblemShown, StringComparison.Ordinal);
        window.Close();
    }

    [AvaloniaFact]
    public void Another_map_mode_or_the_close_button_gives_back_the_ordinary_map()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        MapView map = window.FindControl<MapView>("MapArea")!;
        conquests.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(window.Conquests);
        Assert.Null(map.Painter.Conquests);
        Assert.IsType<AttributeColouring>(map.Painter.Colouring);

        window.FindControl<MenuItem>("ConquestsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(window.Conquests);
        window.ShowMapModeAt(0);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(window.Conquests);
        Assert.Null(ToolWindows.FindOpen<ConquestsWindow>(window, one => true));
        window.Close();
    }

    [AvaloniaFact]
    public void The_keys_of_the_dates_work_in_the_window_too()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        conquests.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.PageDown });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("dt-1204", window.Conquests!.ToDateId);
        window.Close();
    }

    [AvaloniaFact]
    public void Opened_at_the_start_it_compares_the_whole_history_and_goes_back()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        conquests.Close();
        MapEditor editor = window.Session!.Editor;
        editor.ShowDate(null);
        window.FindControl<MenuItem>("ConquestsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((null, "dt-1204"), (window.Conquests!.Choices.FromDateId, window.Conquests.ToDateId));
        window.ShowMapMode(null);
        Assert.Null(editor.ShownDateId);
        window.Close();
    }

    [AvaloniaFact]
    public void A_state_a_kind_and_the_fronts_can_be_chosen()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        conquests.StateList.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(window.Conquests!.Choices.FocusStateId);

        foreach (CheckBox check in conquests.FrontChecks.Take(2))
        {
            check.IsChecked = false;
        }

        Dispatcher.UIThread.RunJobs();
        Assert.Empty(FrontDrawing.MarksOf(window.Conquests, new Viewport()));
        conquests.FrontChecks[1].IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(window.Conquests.Fronts);

        // "War" was ticked by its name, "Alliance" was not; without it, the land was only gained.
        CheckBox[] wars = conquests.WarKindsArea.Children.OfType<CheckBox>().ToArray();
        Assert.Equal(new bool?[] { false, true }, wars.Select(check => check.IsChecked));
        wars[1].IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(window.Conquests.Fronts);
        Assert.All(window.Conquests.Changes, change => Assert.Equal(LandChangeKind.Ceded, change.Kind));

        CheckBox kind = Assert.IsType<CheckBox>(Assert.Single(conquests.KindsArea.Children));
        kind.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.Conquests.Shows(window.Conquests.Changes[0]));
        Assert.Equal("Nothing to tell.", conquests.DetailsShown);
        window.Close();
    }

    [AvaloniaFact]
    public void It_follows_the_edits_and_the_undo_of_the_map()
    {
        MainWindow window = Open(out ConquestsWindow conquests);
        int before = window.Conquests!.Changes.Count;
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new SetAttributeValueCommand(ExampleWorld.StatesId, new[] { window.Conquests.Changes[0].ProvinceId },
            Worldbuilder.Model.Attributes.AttributeValue.FromState("st-valmere"))).WasDone);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before - 1, window.Conquests.Changes.Count);
        Assert.IsType<ConquestColouring>(window.FindControl<MapView>("MapArea")!.Painter.Colouring);
        editor.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, window.Conquests.Changes.Count);
        Assert.NotEmpty(conquests.DetailsShown);
        window.Close();
    }

    [AvaloniaFact]
    public void A_map_without_states_says_what_is_missing()
    {
        MainWindow window = Open(out ConquestsWindow conquests, demo: false);
        Assert.Null(conquests);
        Assert.Contains("no states yet", window.FindControl<TextBlock>("MessageText")!.Text!, StringComparison.Ordinal);
        window.Close();
    }

    [AvaloniaFact]
    public void The_exports_show_the_same_comparison()
    {
        MainWindow window = Open(out ConquestsWindow _);
        MapEditor editor = window.Session!.Editor;
        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, ExampleWorld.StatesId, "level-0")
        {
            Characters = editor.Characters,
            Conquests = window.Conquests,
        };
        foreach (bool old in new[] { false, true })
        {
            ExportSettings settings = ExportSettings.Default with { Format = ExportFormat.Svg, AllDates = true, CartographerStyle = old };
            string svg = SvgMapWriter.Write(scene, settings, "dt-1066");
            Assert.Equal(1, svg.Split("id=\"wb-fronts\"").Length - 1);  // one date alone, even when all are asked for
            Assert.Contains("Conquests: Year 1000 to Year 1066", svg, StringComparison.Ordinal);
            System.Xml.Linq.XDocument.Parse(svg);

            using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings with { Format = ExportFormat.Png }, "dt-1066"))
            {
                Assert.True(picture.PixelSize.Width > 100);
                MapImages.Save(picture, old ? "conquests-old-map.png" : "conquests-export.png");
            }
        }

        window.Close();
    }
}
