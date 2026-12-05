// BackgroundImageTests.cs
//
// WHAT: tests of the background image (for tracing) and of see-through
// province colours in MapPainter: the image shows where there is no
// province, and through provinces when their colours are made see-through.
//
// WHY: tracing over a scanned or drawn map is step 4's last feature; if the
// image were hidden by the provinces, it would be useless.

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

public sealed class BackgroundImageTests
{
    private static readonly Color ImageColour = Color.FromRgb(0x20, 0xA0, 0x40);

    [AvaloniaFact]
    public void The_image_shows_outside_provinces_and_through_see_through_ones()
    {
        // One square province from (0, 0) to (50, 100): the left half of a 100 x 100 picture.
        ProvinceMap map = new ProvinceMap();
        map.AddLine(new[] { new Position(0, 0), new Position(50, 0), new Position(50, 100), new Position(0, 100), new Position(0, 0) }, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        MapPainter painter = new MapPainter
        {
            BackgroundImage = SolidImage(ImageColour),
            BackgroundImageArea = new Rect(0, 0, 100, 100),
        };
        Color provinceColour = painter.Colouring.ColourOf(map.Provinces[0]);

        // Solid colours: the province hides the image; the image shows on the right.
        RenderTargetBitmap solid = MapImages.Paint(painter, shapes, new Viewport(), 100, 100);
        Assert.True(MapImages.Near(provinceColour, MapImages.PixelAt(solid, 25, 50)));
        Assert.True(MapImages.Near(ImageColour, MapImages.PixelAt(solid, 75, 50)));

        // Invisible colours: the image shows everywhere.
        painter.FillOpacity = 0;
        RenderTargetBitmap clear = MapImages.Paint(painter, shapes, new Viewport(), 100, 100);
        Assert.True(MapImages.Near(ImageColour, MapImages.PixelAt(clear, 25, 50)));

        // Half: a mix of both.
        painter.FillOpacity = 0.5;
        RenderTargetBitmap half = MapImages.Paint(painter, shapes, new Viewport(), 100, 100);
        Color mixed = MapImages.PixelAt(half, 25, 50);
        Assert.False(MapImages.Near(ImageColour, mixed));
        Assert.False(MapImages.Near(provinceColour, mixed));
    }

    [AvaloniaFact]
    public void Without_an_image_the_background_colour_shows()
    {
        MapPainter painter = new MapPainter();
        ProvinceShapes shapes = new ProvinceShapes(new ProvinceMap());
        RenderTargetBitmap image = MapImages.Paint(painter, shapes, new Viewport(), 20, 20);
        Assert.True(MapImages.Near(MapPainter.BackgroundColour, MapImages.PixelAt(image, 10, 10)));
    }

    // A 10 x 10 image of one colour.
    private static RenderTargetBitmap SolidImage(Color colour)
    {
        RenderTargetBitmap image = new RenderTargetBitmap(new PixelSize(10, 10));
        using (DrawingContext context = image.CreateDrawingContext())
        {
            context.FillRectangle(new SolidColorBrush(colour), new Rect(0, 0, 10, 10));
        }

        return image;
    }
}
