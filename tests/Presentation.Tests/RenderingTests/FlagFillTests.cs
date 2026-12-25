// FlagFillTests.cs
//
// WHAT: tests of flags as the fill of provinces (0.51.0, MapPainterFlags.cs):
// one flag covers a state's whole territory (not one flag per province),
// cut to the state's shape; a state without a flag keeps its colour; the
// flag keeps its proportions; borders stay on top; see-through fills and
// the second map mode still work; an edit or a new value moves the flag;
// and 5,000 provinces are drawn in reasonable time. Also writes
// artifacts/visual-tests/flags-as-fill.png to look at.
// WHY: these are the promises of the project owner's request ("flags
// should appear as the fill of provinces").

using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class FlagFillTests
{
    private static readonly Color Red = Color.FromRgb(200, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 200);
    private static readonly Color StateA = Color.FromRgb(120, 170, 120);
    private static readonly Color StateB = Color.FromRgb(170, 140, 200);

    // A 2:1 flag: left half red, right half blue.
    private static readonly IImage TwoHalves = SvgFlagReader.Read(Encoding.UTF8.GetBytes("""
        <svg xmlns="http://www.w3.org/2000/svg" width="40" height="20"><rect width="40" height="20" fill="#c80000"/><rect x="20" width="20" height="20" fill="#0000c8"/></svg>
        """))!;

    // Three square provinces side by side, 100 wide: the first two are
    // state A's, the third state B's.
    private sealed class Scene
    {
        public ProvinceMap Map { get; } = DemoMap.Build(3, 1);

        public AttributeBook Book { get; set; }

        public MapPainter Painter { get; }

        public ProvinceShapes Shapes { get; }

        public Viewport Viewport { get; } = new Viewport();

        public Scene()
        {
            Book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0], new[]
            {
                new PoliticalState("st-a", "Aland", new MapColour(120, 170, 120), null, null),
                new PoliticalState("st-b", "Borland", new MapColour(170, 140, 200), null, null),
            }));
            Give(50, "st-a");
            Give(150, "st-a");
            Give(250, "st-b");
            Shapes = new ProvinceShapes(Map);
            Viewport.FitTo(Shapes.MapBox()!.Value, 600, 200, 10);
            Painter = new MapPainter
            {
                Colouring = new AttributeColouring(() => Book, "at-s"),
                FlagOfState = stateId => stateId == "st-a" ? TwoHalves : null,
            };
        }

        public void Give(double x, string stateId)
        {
            Book = Book.WithValue("at-s", Map.FindProvinceAt(new Position(x, 50))!, AttributeValue.FromState(stateId));
        }

        // The colours at some places of the map (y = 50), after drawing it.
        public Color[] ColoursAt(params double[] mapXs)
        {
            using RenderTargetBitmap image = MapImages.Paint(Painter, Shapes, Viewport, 600, 200);
            Color[] colours = new Color[mapXs.Length];
            for (int i = 0; i < mapXs.Length; i++)
            {
                Position at = Viewport.ToScreen(new Position(mapXs[i], 50));
                colours[i] = MapImages.PixelAt(image, (int)at.X, (int)at.Y);
            }

            return colours;
        }
    }

    private static void AssertColours(Color[] expected, Color[] seen)
    {
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.True(MapImages.Near(expected[i], seen[i]), "place " + i + ": expected " + expected[i] + ", seen " + seen[i]);
        }
    }

    [AvaloniaFact]
    public void One_flag_covers_the_whole_state_and_only_it()
    {
        Scene scene = new Scene();

        // The first province shows only the flag's left half, the second
        // only its right half: one flag for both, not one for each.
        AssertColours(new[] { Red, Red, Blue, Blue, StateB }, scene.ColoursAt(25, 75, 125, 175, 250));
        Assert.Equal(1, scene.Painter.LastFlagCount);
        Assert.Equal(3, scene.Painter.LastDrawnCount);

        // Switched off: the plain colours.
        scene.Painter.ShowFlags = false;
        AssertColours(new[] { StateA, StateA, StateB }, scene.ColoursAt(25, 175, 250));
        Assert.Equal(0, scene.Painter.LastFlagCount);
    }

    [AvaloniaFact]
    public void The_flag_follows_the_states_values()
    {
        Scene scene = new Scene();
        scene.ColoursAt(25);

        // State A loses its second province: its flag now covers the first one alone.
        scene.Give(150, "st-b");
        AssertColours(new[] { Red, Blue, StateB, StateB }, scene.ColoursAt(25, 75, 125, 250));
    }

    [AvaloniaFact]
    public void A_map_mode_without_states_has_no_flags()
    {
        Scene scene = new Scene();
        scene.Painter.Colouring = new DistinctColouring();
        scene.ColoursAt(25);
        Assert.Equal(0, scene.Painter.LastFlagCount);
    }

    [AvaloniaFact]
    public void Province_borders_are_drawn_over_the_flag_unless_hidden()
    {
        Scene scene = new Scene();
        Assert.True(HasDarkPixelNear(scene, 100), "the border between the two provinces shows");
        scene.Painter.Look = MapLook.Default with { Borders = BorderDisplay.ValuesOnly };
        Assert.False(HasDarkPixelNear(scene, 100), "hidden borders leave no line on the flag");
    }

    // True when a pixel near a vertical line of the map (y = 50) is neither red nor blue.
    private static bool HasDarkPixelNear(Scene scene, double mapX)
    {
        using RenderTargetBitmap image = MapImages.Paint(scene.Painter, scene.Shapes, scene.Viewport, 600, 200);
        Position at = scene.Viewport.ToScreen(new Position(mapX, 50));
        for (int x = (int)at.X - 12; x <= (int)at.X + 12; x++)
        {
            // Between red (200, 0, 0) and blue (0, 0, 200), red + blue stays
            // 200 and green stays 0; a border's dark grey has some green.
            if (MapImages.PixelAt(image, x, (int)at.Y).G > 10)
            {
                return true;
            }
        }

        return false;
    }

    [AvaloniaFact]
    public void See_through_fills_and_the_second_mode_apply_to_the_flag_as_one_picture()
    {
        Scene scene = new Scene();
        scene.Painter.FillOpacity = 0.5;
        Color faintBlue = MapPainter.Mix(MapPainter.BackgroundColour, Blue, 0.5);
        AssertColours(new[] { faintBlue }, scene.ColoursAt(175));  // no red of the flag's lower rectangle shows through

        scene.Painter.FillOpacity = 1;
        scene.Painter.Reference = scene.Painter.Colouring;
        scene.Painter.ReferenceBorders = false;
        scene.Painter.ReferenceOpacity = 0.5;
        AssertColours(new[] { MapPainter.Mix(Blue, StateA, 0.5) }, scene.ColoursAt(175));

        // Both together: first mixed, then see-through. At full strength
        // nothing of the flag is left, not even a line between two provinces.
        scene.Painter.FillOpacity = 0.5;
        scene.Painter.ReferenceOpacity = 1;
        scene.Painter.Look = MapLook.Default with { Borders = BorderDisplay.ValuesOnly };
        Color faintGreen = MapPainter.Mix(MapPainter.BackgroundColour, StateA, 0.5);
        double[] acrossTheBorder = new double[41];
        for (int i = 0; i < acrossTheBorder.Length; i++)
        {
            acrossTheBorder[i] = 95 + (i * 0.25);
        }

        foreach (Color seen in scene.ColoursAt(acrossTheBorder))
        {
            AssertColours(new[] { faintGreen }, new[] { seen });
        }
    }

    [AvaloniaFact]
    public void The_flag_follows_an_edit_and_a_change_of_zoom()
    {
        Scene scene = new Scene();
        AssertColours(new[] { Red, Blue }, scene.ColoursAt(25, 175));

        // A new province of state A, far below and as wide as the whole map:
        // the flag's middle moves from x = 100 to x = 200.
        ProvinceChanges added = scene.Map.AddLine(new[]
        {
            new Position(0, 300), new Position(400, 300), new Position(400, 400), new Position(0, 400), new Position(0, 300),
        }, 1);
        string island = Assert.Single(added.AddedProvinceIds);
        scene.Book = scene.Book.WithValue("at-s", island, AttributeValue.FromState("st-a"));
        scene.Shapes.Update(added);
        AssertColours(new[] { Red, Red, StateB }, scene.ColoursAt(25, 175, 250));

        // Zoomed out and in again: the same picture.
        scene.Viewport.FitTo(new BoundingBox(-3000, -1000, 3000, 1000), 600, 200, 0);
        AssertColours(new[] { Red, StateB }, scene.ColoursAt(50, 250));
        scene.Viewport.FitTo(new BoundingBox(0, 0, 300, 100), 600, 200, 0);
        AssertColours(new[] { Red, Red, StateB }, scene.ColoursAt(25, 175, 250));
    }

    [AvaloniaFact]
    public void An_enclave_is_cut_out_of_the_flag_unless_it_belongs_to_the_state()
    {
        Scene scene = new Scene();
        ProvinceChanges added = scene.Map.AddLine(new[]
        {
            new Position(30, 30), new Position(70, 30), new Position(70, 70), new Position(30, 70), new Position(30, 30),
        }, 1);
        string enclave = Assert.Single(added.AddedProvinceIds);
        scene.Shapes.Update(added);
        scene.Book = scene.Book.WithValue("at-s", enclave, AttributeValue.FromState("st-b"));
        AssertColours(new[] { Red, StateB, Red }, scene.ColoursAt(15, 50, 85));
        scene.Book = scene.Book.WithValue("at-s", enclave, AttributeValue.FromState("st-a"));
        AssertColours(new[] { Red, Red, Red }, scene.ColoursAt(15, 50, 85));
    }

    [AvaloniaFact]
    public void The_flag_covers_the_box_and_keeps_its_proportions()
    {
        // A 2:1 flag over a square: twice as wide, sticking out on both sides.
        Rect tall = MapPainter.CoveringPlace(new Size(40, 20), new BoundingBox(100, 200, 200, 300));
        Assert.Equal(new Rect(50, 200, 200, 100), tall);

        // Over a 4:1 strip: twice as high, sticking out above and below.
        Rect wide = MapPainter.CoveringPlace(new Size(40, 20), new BoundingBox(0, 0, 400, 100));
        Assert.Equal(new Rect(0, -50, 400, 200), wide);

        // A very long banner (6:1) is not squeezed either.
        Assert.Equal(new Rect(-250, 0, 600, 100), MapPainter.CoveringPlace(new Size(60, 10), new BoundingBox(0, 0, 100, 100)));
    }

    [AvaloniaFact]
    public void Five_thousand_provinces_with_flags_are_drawn_in_reasonable_time()
    {
        using (SpeedTestLock.Take())
        {
            ProvinceMap map = DemoMap.Build(100, 50);
            ProvinceShapes shapes = new ProvinceShapes(map);
            List<PoliticalState> states = new List<PoliticalState>();
            for (int i = 0; i < 50; i++)
            {
                states.Add(new PoliticalState("st-" + i, "State " + i, new MapColour((byte)(5 * i), 120, 160), null, null));
            }

            // Fifty states of about a hundred provinces: blocks of 10 by 10.
            AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0], states));
            foreach (Province province in map.Provinces)
            {
                BoundingBox box = shapes.BoxOf(province.Id);
                int column = System.Math.Clamp((int)((box.MinX + box.MaxX) / 2 / 1000), 0, 9);
                int row = System.Math.Clamp((int)((box.MinY + box.MaxY) / 2 / 1000), 0, 4);
                book = book.WithValue("at-s", province.Id, AttributeValue.FromState("st-" + ((row * 10) + column)));
            }

            MapPainter painter = new MapPainter { Colouring = new AttributeColouring(() => book, "at-s"), FlagOfState = id => TwoHalves };
            Viewport viewport = new Viewport();
            viewport.FitTo(shapes.MapBox()!.Value, 1000, 600, 0);
            long first = Time(painter, shapes, viewport);
            Assert.Equal(50, painter.LastFlagCount);
            long again = Time(painter, shapes, viewport);
            painter.ShowFlags = false;
            Time(painter, shapes, viewport);
            long without = Time(painter, shapes, viewport);
            string report = "first " + first + " ms, again " + again + " ms, without flags " + without + " ms";
            TestContext.Current.TestOutputHelper?.WriteLine(report);

            // Generous limits: CI computers are slower and busier than a desk computer.
            Assert.True(first < 5000 && again < 2000, report);

            // The slowest case: a large window and see-through fills.
            painter.ShowFlags = true;
            painter.FillOpacity = 0.6;
            viewport.FitTo(shapes.MapBox()!.Value, 1920, 1080, 0);
            Time(painter, shapes, viewport, 1920, 1080);
            long seeThrough = Time(painter, shapes, viewport, 1920, 1080);
            TestContext.Current.TestOutputHelper?.WriteLine("large and see-through " + seeThrough + " ms");
            Assert.True(seeThrough < 3000, "large and see-through " + seeThrough + " ms");
            painter.FillOpacity = 1;

            // A picture to look at: two kinds of flags, some states without one, only borders between states.
            IImage cross = SvgFlagReader.Read(FlagsWindowTests.CrossFlag)!;
            painter.ShowFlags = true;
            painter.Look = MapLook.Default with { Borders = BorderDisplay.ValuesOnly };
            painter.FlagOfState = id => id.EndsWith('3') ? null : id.EndsWith('1') || id.EndsWith('6') || id.EndsWith('8') ? cross : TwoHalves;
            viewport.FitTo(new BoundingBox(0, 0, 5000, 3000), 1000, 600, 0);
            using RenderTargetBitmap picture = MapImages.Paint(painter, shapes, viewport, 1000, 600);
            MapImages.Save(picture, "flags-as-fill.png");
        }
    }

    private static long Time(MapPainter painter, ProvinceShapes shapes, Viewport viewport, int width = 1000, int height = 600)
    {
        Stopwatch watch = Stopwatch.StartNew();
        using RenderTargetBitmap picture = MapImages.Paint(painter, shapes, viewport, width, height);
        MapImages.PixelAt(picture, 0, 0);  // reading a pixel waits until the drawing is done
        return watch.ElapsedMilliseconds;
    }
}
