// MapImages.cs
//
// WHAT: helpers for the renderer tests: draw a map into an in-memory image,
// read one pixel's colour, save an image under artifacts/visual-tests/.
// WHY: the renderer's job is pixels; the surest test is to look at them.

using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Drawing a map into an image, and reading it back.</summary>
internal static class MapImages
{
    /// <summary>Draws the map with the painter into a new image of the given size.</summary>
    public static RenderTargetBitmap Paint(MapPainter painter, ProvinceShapes shapes, Viewport viewport, int width, int height, string? highlightedId = null)
    {
        RenderTargetBitmap image = new RenderTargetBitmap(new PixelSize(width, height));
        using (DrawingContext context = image.CreateDrawingContext())
        {
            painter.Paint(context, shapes, viewport, new Size(width, height), highlightedId);
        }

        return image;
    }

    /// <summary>The colour of one pixel (images here are fully opaque).</summary>
    public static Color PixelAt(Bitmap image, int x, int y)
    {
        IntPtr buffer = Marshal.AllocHGlobal(4);
        try
        {
            image.CopyPixels(new PixelRect(x, y, 1, 1), buffer, 4, 4);
            byte[] bytes = new byte[4];
            Marshal.Copy(buffer, bytes, 0, 4);

            // The byte order depends on the computer: Skia uses red, green,
            // blue, alpha on macOS, and blue, green, red, alpha elsewhere.
            if (image.Format == PixelFormats.Rgba8888)
            {
                return Color.FromArgb(bytes[3], bytes[0], bytes[1], bytes[2]);
            }

            return Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0]);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>True if two colours differ by at most 2 in each channel (smoothing of edges, rounding).</summary>
    public static bool Near(Color first, Color second)
    {
        return Math.Abs(first.R - second.R) <= 2 && Math.Abs(first.G - second.G) <= 2 && Math.Abs(first.B - second.B) <= 2;
    }

    /// <summary>Saves an image as artifacts/visual-tests/<paramref name="fileName"/> and returns its path.</summary>
    public static string Save(Bitmap image, string fileName)
    {
        string folder = Path.Combine(RepositoryFolder(), "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        image.Save(path, new PngBitmapEncoderOptions());
        return path;
    }

    /// <summary>The repository's top folder: the first folder above the tests that holds global.json.</summary>
    public static string RepositoryFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "global.json")))
        {
            folder = folder.Parent;
        }

        if (folder == null)
        {
            throw new InvalidOperationException("Could not find the repository folder (no global.json above the tests).");
        }

        return folder.FullName;
    }
}
