// FlagsWindowTests.cs
//
// WHAT: flags of states in the real windows (format 1.20): the States
// window gives a state a flag from the start and another from 1300 (each
// one undo step), refuses a file that is not a picture and a start that is
// not a number; the flag in use at the date shown fills the state's
// provinces on the map (0.51.0; the "Flags" switch brings the colour
// back), and is in the legend's line and in the side panel; a state
// without a flag shows none; an opened map's pictures that are not
// real pictures are not kept.

using System.Collections.Generic;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FlagsWindowTests
{
    private static readonly Position East = new Position(900, 500);
    private static readonly Position West = new Position(300, 500);

    // A gold flag with a red cross (3:2), and a plain blue one (2:1).
    internal static readonly byte[] CrossFlag = Encoding.UTF8.GetBytes("""
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 30 20">
          <rect width="30" height="20" fill="#f2c200"/>
          <path d="M12,0 h6 v20 h-6 z M0,7 h30 v6 h-30 z" fill="#c8102e"/>
        </svg>
        """);

    private static readonly byte[] BlueFlag = Encoding.UTF8.GetBytes("""
        <svg xmlns="http://www.w3.org/2000/svg" width="40" height="20"><rect width="40" height="20" fill="#1e3f9a"/></svg>
        """);

    private static AttributeDefinition TwoStates()
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0], new[]
        {
            new PoliticalState("st-a", "Runios", new MapColour(120, 170, 120), null, null),
            new PoliticalState("st-b", "Westmarch", new MapColour(170, 140, 200), null, null),
        });
    }

    [AvaloniaFact]
    public void The_states_window_gives_a_state_flags_from_dates()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            Assert.True(editor.Execute(new CreateAttributeCommand(TwoStates())).WasDone);
            _ = StatesWindow.ShowAsync(window, session, "at-s", "st-a", message => { });
            Dispatcher.UIThread.RunJobs();
            StatesWindow states = Assert.IsType<StatesWindow>(Assert.Single(window.OwnedWindows));
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.StartsWith("No flag yet."));

            states.AddFlag("st-a", "", "cross.SVG", CrossFlag);
            Dispatcher.UIThread.RunJobs();
            StateFlag first = Assert.Single(editor.Characters.Flags);
            Assert.Null(first.From);
            Assert.Equal(StateFlag.NameFor(CrossFlag, ".svg"), first.FileName);
            Assert.Contains("From the start (at the date shown)", CharactersWindowTests.Texts(states));
            Assert.Single(FlagImages(states));

            // Refused: not a picture, a start that is not a number.
            states.AddFlag("st-a", "", "notes.png", new byte[] { 1, 2, 3 });
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.Contains("could not be read as a flag"));
            states.AddFlag("st-a", "soon", "blue.svg", BlueFlag);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(CharactersWindowTests.Texts(states), text => text.StartsWith("'soon' is not a number"));
            Assert.Single(editor.Characters.Flags);

            // A second flag from 1300: two lines; undo takes it away.
            states.AddFlag("st-a", "1300", "blue.svg", BlueFlag);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, editor.Characters.FlagsOf("st-a").Count);
            Assert.Contains("From 1300", CharactersWindowTests.Texts(states));
            Assert.Equal(2, FlagImages(states).Count);
            MapImages.Save(states.CaptureRenderedFrame()!, "states-window-flags-0.32.0.png");
            Assert.Equal("Set flag", editor.Undo());
            Assert.Single(editor.Characters.Flags);
            states.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_flag_fills_the_province_and_is_in_the_legend_and_in_the_side_panel()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            MapView view = window.FindControl<MapView>("MapArea")!;
            ProvincePicker picker = new ProvincePicker(new ProvinceShapes(editor.Map));
            Assert.True(editor.Execute(new CreateAttributeCommand(TwoStates())).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { picker.FindAt(East)! }, AttributeValue.FromState("st-a"))).WasDone);
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { picker.FindAt(West)! }, AttributeValue.FromState("st-b"))).WasDone);
            string flag = session.ImportFlag(CrossFlag, ".svg")!;
            Assert.True(editor.Execute(new SetStateFlagCommand("st-a", null, flag)).WasDone);
            Assert.Null(session.ImportFlag(new byte[] { 7 }, ".png"));
            Assert.Null(session.ImportFlag(CrossFlag, ".gif"));

            // The states' map mode, with names on the map (Shift+N).
            int position = new List<MapModeEntry>(window.MapModes).FindIndex(mode => mode.AttributeId == "at-s");
            window.ShowMapModeAt(position);
            window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Shift);
            Dispatcher.UIThread.RunJobs();
            view.FitWholeMap();
            Dispatcher.UIThread.RunJobs();
            Avalonia.Media.Imaging.WriteableBitmap frame = window.CaptureRenderedFrame()!;
            MapImages.Save(frame, "flags-on-the-map.png");
            Assert.Equal(2, view.Painter.Names.LastDrawnCount);
            Assert.Equal(1, view.Painter.LastFlagCount);  // Westmarch has no flag
            Color gold = Color.FromRgb(0xf2, 0xc2, 0x00);
            Color green = Color.FromRgb(120, 170, 120);
            Position corner = new Position(750, 350);  // in Runios, away from its name and from the flag's cross
            Position foot = new Position(750, 640);    // below the card of the state
            Assert.True(MapImages.Near(gold, ColourAt(window, frame, view, corner)), "the flag fills Runios");
            Assert.True(MapImages.Near(Color.FromRgb(170, 140, 200), ColourAt(window, frame, view, new Position(150, 350))), "Westmarch keeps its colour");

            // The "Flags" box and the View menu's line switch it off and on together.
            window.FindControl<CheckBox>("FlagsCheck")!.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.ShowFlags);
            Assert.False(window.FindControl<CheckBox>("FlagsMenuCheck")!.IsChecked);
            Assert.True(MapImages.Near(green, ColourAt(window, window.CaptureRenderedFrame()!, view, corner)), "without flags, Runios has its colour");
            window.FindControl<MenuItem>("FlagsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.ShowFlags);
            Assert.True(window.FindControl<CheckBox>("FlagsCheck")!.IsChecked);

            LegendBox legend = window.FindControl<LegendBox>("Legend")!;
            Assert.Single(FlagImages(legend));

            // The side panel, for the eastern province.
            session.Selection.Pressed(view.Viewport.ToScreen(East), false);
            Dispatcher.UIThread.RunJobs();
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            Assert.Single(FlagImages(panel));

            // Another flag from 1300 on: the map shows it at that date only.
            string blue = session.ImportFlag(BlueFlag, ".svg")!;
            Assert.True(editor.Execute(new SetStateFlagCommand("st-a", 1300, blue)).WasDone);
            Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-late", "Year 1400", 1400))).WasDone);
            editor.ShowDate("dt-late");
            Dispatcher.UIThread.RunJobs();
            Assert.True(MapImages.Near(Color.FromRgb(0x1e, 0x3f, 0x9a), ColourAt(window, window.CaptureRenderedFrame()!, view, foot)), "the later flag");
            Assert.True(editor.Execute(new SetStateFlagCommand("st-a", 1300, null)).WasDone);

            // Removed: gone everywhere.
            Assert.True(editor.Execute(new SetStateFlagCommand("st-a", null, null)).WasDone);
            Dispatcher.UIThread.RunJobs();
            window.CaptureRenderedFrame();
            Assert.Equal(0, view.Painter.LastFlagCount);
            Assert.Empty(FlagImages(legend));
        }
        finally
        {
            window.Close();
        }
    }

    // The colour of the window's picture at a map position.
    private static Color ColourAt(Window window, Avalonia.Media.Imaging.Bitmap frame, MapView view, Position at)
    {
        Position screen = view.Viewport.ToScreen(at);
        Avalonia.Point inWindow = view.TranslatePoint(new Avalonia.Point(screen.X, screen.Y), window)!.Value;
        return MapImages.PixelAt(frame, (int)inWindow.X, (int)inWindow.Y);
    }

    // Every picture control showing an SVG flag inside a control.
    private static List<Image> FlagImages(Control root)
    {
        List<Image> found = new List<Image>();
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Image image && image.Source is DrawingImage)
            {
                found.Add(image);
            }
        }

        return found;
    }
}
