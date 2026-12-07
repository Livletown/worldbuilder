// SvgFlagReaderTests.cs
//
// WHAT: the small SVG reader for flags (format 1.20, SvgFlagReader.cs and
// SvgFlagStyle.cs): a flag's size comes from its viewBox (or width and
// height); rectangles, paths, polygons, circles, groups, transforms,
// styles, fill rules and a gradient's first colour are drawn in the right
// places (pixels checked); text is left out; files that are not SVG, have
// no size or carry a DTD are refused. And FlagPictures keeps only real
// pictures, and gives each flag its size at a height.

using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class SvgFlagReaderTests
{
    // A 300 x 200 flag: blue left third (a rect), white middle (a path in a
    // group with a style), red right third (a polygon moved by a transform),
    // a green circle in the middle, a text that is left out, and an
    // even-odd ring drawn in black at the top left.
    private const string Tricolour = """
        <?xml version="1.0" encoding="UTF-8"?>
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 200" width="900" height="600">
          <defs>
            <linearGradient id="g"><stop offset="0" stop-color="#ffffff"/><stop offset="1" stop-color="#000000"/></linearGradient>
          </defs>
          <rect width="100" height="200" fill="#0055a4"/>
          <g style="fill:url(#g); stroke:none">
            <path d="M100,0 H200 V200 H100 Z"/>
          </g>
          <polygon points="0,0 100,0 100,200 0,200" fill="rgb(239, 65, 53)" transform="translate(200 0)"/>
          <circle cx="150" cy="150" r="20" fill="green"/>
          <text x="10" y="10" fill="yellow">Liberty</text>
          <path fill-rule="evenodd" fill="#000" d="M10,10 h40 v40 h-40 z M20,20 h20 v20 h-20 z"/>
        </svg>
        """;

    [AvaloniaFact]
    public void A_simple_flag_is_drawn_with_its_shapes_in_their_places()
    {
        DrawingImage? flag = SvgFlagReader.Read(Encoding.UTF8.GetBytes(Tricolour));
        Assert.NotNull(flag);
        Assert.Equal(new Size(300, 200), flag!.Size);

        using RenderTargetBitmap image = Draw(flag, 300, 200);
        Assert.True(MapImages.Near(Color.FromRgb(0x00, 0x55, 0xa4), MapImages.PixelAt(image, 70, 100)), "blue left");
        Assert.True(MapImages.Near(Colors.White, MapImages.PixelAt(image, 150, 60)), "white middle (the gradient's first stop)");
        Assert.True(MapImages.Near(Color.FromRgb(239, 65, 53), MapImages.PixelAt(image, 250, 100)), "red right, moved by its transform");
        Assert.True(MapImages.Near(Color.FromRgb(0, 128, 0), MapImages.PixelAt(image, 150, 150)), "green circle");
        Assert.True(MapImages.Near(Colors.Black, MapImages.PixelAt(image, 14, 14)), "the ring is black");
        Assert.True(MapImages.Near(Color.FromRgb(0x00, 0x55, 0xa4), MapImages.PixelAt(image, 30, 30)), "the ring's hole (even-odd) shows the blue");
        MapImages.Save(image, "svg-flag-0.32.0.png");
    }

    [AvaloniaFact]
    public void Width_and_height_give_the_size_when_there_is_no_view_box_and_transforms_combine_in_svg_order()
    {
        // rotate(90) then translate: SVG applies the right-most transform first,
        // so the 40 x 10 bar is first moved to x = 20..60, then turned onto y = 20..60.
        const string svg = """
            <svg xmlns="http://www.w3.org/2000/svg" width="80px" height="80px">
              <rect width="80" height="80" fill="white"/>
              <rect width="40" height="10" fill="#ff0000" transform="rotate(90) translate(20 -45)"/>
            </svg>
            """;
        DrawingImage? flag = SvgFlagReader.Read(Encoding.UTF8.GetBytes(svg));
        Assert.Equal(new Size(80, 80), flag!.Size);
        using RenderTargetBitmap image = Draw(flag, 80, 80);
        Assert.True(MapImages.Near(Colors.Red, MapImages.PixelAt(image, 40, 40)), "turned bar crosses the middle downwards");
        Assert.True(MapImages.Near(Colors.Red, MapImages.PixelAt(image, 40, 25)));
        Assert.True(MapImages.Near(Colors.White, MapImages.PixelAt(image, 25, 40)), "not across");
    }

    [Theory]
    [InlineData("not a picture at all")]
    [InlineData("<html><body/></html>")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><rect width=\"1\" height=\"1\"/></svg>")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 0 10\"/>")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"50%\" height=\"10\"/>")]
    [InlineData("<?xml version=\"1.0\"?><!DOCTYPE svg [<!ENTITY a \"aaaa\">]><svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 3 2\"/>")]
    public void Files_that_are_not_simple_svg_pictures_with_a_size_are_refused(string text)
    {
        Assert.Null(SvgFlagReader.Read(Encoding.UTF8.GetBytes(text)));
    }

    [Fact]
    public void Colours_numbers_and_styles_are_read_as_svg_writes_them()
    {
        Assert.Equal(Color.FromRgb(255, 0, 0), SvgFlagStyle.Colour("#f00"));
        Assert.Equal(Color.FromArgb(0x80, 0x11, 0x22, 0x33), SvgFlagStyle.Colour("#11223380"));
        Assert.Equal(Color.FromRgb(255, 128, 0), SvgFlagStyle.Colour("rgb(100%, 50%, 0%)"));
        Assert.Null(SvgFlagStyle.Colour("nonsense"));
        Assert.Equal(new double[] { 0, -1.5, 300, 0.5, 1e3 }, SvgFlagStyle.Numbers("0,-1.5 300 .5 1e3").ToArray());
        Assert.Equal(12, SvgFlagStyle.Length("12px"));
        Assert.Null(SvgFlagStyle.Length("auto"));
        Assert.Equal("#fff", SvgFlagStyle.StyleValue("stroke: none ; fill:#fff", "fill"));
        Assert.Null(SvgFlagStyle.Transform("unknown(3)"));
        Assert.Equal(Matrix.CreateTranslation(5, 0), SvgFlagStyle.Transform("translate(5)"));
    }

    [AvaloniaFact]
    public void Flag_pictures_keeps_only_real_pictures_and_sizes_them_at_a_height()
    {
        FlagPictures pictures = new FlagPictures();
        Assert.True(pictures.TryAdd("flag-a.svg", Encoding.UTF8.GetBytes(Tricolour)));
        Assert.False(pictures.TryAdd("flag-b.png", new byte[] { 1, 2, 3 }));
        Assert.False(pictures.TryAdd("flag-c.svg", Encoding.UTF8.GetBytes("<html/>")));
        Assert.False(pictures.TryAdd("flag-d.gif", Encoding.UTF8.GetBytes(Tricolour)));
        Assert.Equal(new[] { "flag-b.png", "flag-c.svg" }, pictures.AddAll(new System.Collections.Generic.Dictionary<string, byte[]>
        {
            ["flag-b.png"] = new byte[] { 1 },
            ["flag-c.svg"] = new byte[] { 2 },
        }).ToArray());
        Assert.Single(pictures.Bytes);
        IImage flag = pictures.Find("flag-a.svg")!;
        Assert.Equal(new Size(30, 20), FlagPictures.SizeAtHeight(flag, 20));
        Assert.Null(pictures.Find("flag-b.png"));
        Assert.Null(pictures.Find(null));

        // A PNG made here reads back.
        using RenderTargetBitmap png = Draw(flag, 30, 20);
        using System.IO.MemoryStream stream = new System.IO.MemoryStream();
        png.Save(stream, new PngBitmapEncoderOptions());
        Assert.True(pictures.TryAdd("flag-e.png", stream.ToArray()));
        Assert.Equal(new Size(30, 20), pictures.Find("flag-e.png")!.Size);
    }

    [AvaloniaFact]
    public void Deeply_nested_groups_are_read_only_to_a_safe_depth()
    {
        StringBuilder svg = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\">");
        svg.Append("<rect width=\"10\" height=\"10\" fill=\"blue\"/>");
        for (int i = 0; i < 5000; i++)
        {
            svg.Append("<g>");
        }

        svg.Append("<rect width=\"10\" height=\"10\" fill=\"red\"/>");
        for (int i = 0; i < 5000; i++)
        {
            svg.Append("</g>");
        }

        svg.Append("</svg>");
        DrawingImage? flag = SvgFlagReader.Read(Encoding.UTF8.GetBytes(svg.ToString()));
        Assert.NotNull(flag);
        using RenderTargetBitmap image = Draw(flag!, 10, 10);
        Assert.True(MapImages.Near(Colors.Blue, MapImages.PixelAt(image, 5, 5)), "the red square, too deep, is left out");
    }

    [Fact]
    public void A_picture_the_app_named_is_kept_to_be_saved_even_when_it_cannot_be_drawn()
    {
        byte[] percentOnly = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100%\" height=\"100%\"/>");
        string name = Worldbuilder.Model.Characters.StateFlag.NameFor(percentOnly, ".svg");
        FlagPictures pictures = new FlagPictures();
        Assert.Equal(new[] { name, "flag-000000000000.svg" }.OrderBy(text => text, System.StringComparer.Ordinal).ToArray(),
            pictures.AddAll(new System.Collections.Generic.Dictionary<string, byte[]> { [name] = percentOnly, ["flag-000000000000.svg"] = percentOnly }).ToArray());
        Assert.Null(pictures.Find(name));             // not shown
        Assert.True(pictures.Bytes.ContainsKey(name)); // but saved
        Assert.False(pictures.Bytes.ContainsKey("flag-000000000000.svg"));  // not its own name: not kept
    }

    // The picture drawn over the whole of a new image of this size.
    private static RenderTargetBitmap Draw(IImage picture, int width, int height)
    {
        RenderTargetBitmap image = new RenderTargetBitmap(new PixelSize(width, height));
        using (DrawingContext context = image.CreateDrawingContext())
        {
            context.FillRectangle(Brushes.White, new Rect(0, 0, width, height));
            context.DrawImage(picture, new Rect(0, 0, width, height));
        }

        return image;
    }
}
