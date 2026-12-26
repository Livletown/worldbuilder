// PaperTexture.cs
//
// WHAT: a picture of old paper: a colour with soft stains and a fine grain.
// It can be laid side by side for ever without a visible seam ("tileable").
//
// WHY DRAWN BY THE APP: no picture to download, no licence to follow, and
// any paper colour can be asked for.
//
// HOW: "value noise" (any textbook on computer graphics, for example Ebert
// and others, "Texturing and Modeling"): random numbers on a grid, blended
// smoothly between its points. Three grids, from wide stains to small ones,
// are added up. The grids wrap round, so the right edge continues the left one.

using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Worldbuilder.Model.TerrainStyles;
using Color = Avalonia.Media.Color;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Makes a tileable picture of old paper (see the file header).</summary>
public static class PaperTexture
{
    /// <summary>The picture's side, in pixels.</summary>
    public const int Side = 512;

    /// <summary>Makes the picture.</summary>
    /// <param name="paper">The paper's colour.</param>
    /// <param name="strength">How visible stains and grain are: 1 as on old paper, 0 a plain colour.</param>
    /// <returns>A square picture that can be repeated in both directions.</returns>
    public static Bitmap Make(Color paper, double strength)
    {
        double[] wide = Grid(4, 1);
        double[] middle = Grid(11, 2);
        double[] small = Grid(37, 3);
        SeededRandom grain = new SeededRandom(4, 4);
        byte[] pixels = new byte[Side * Side * 4];
        for (int y = 0; y < Side; y++)
        {
            for (int x = 0; x < Side; x++)
            {
                double stain = (0.55 * At(wide, 4, x, y)) + (0.3 * At(middle, 11, x, y)) + (0.15 * At(small, 37, x, y));
                double light = strength * (((stain - 0.5) * 0.17) + grain.NextBetween(-0.014, 0.014));
                int at = ((y * Side) + x) * 4;

                // Stains are browner, not greyer: blue is changed most, red least.
                pixels[at] = Shade(paper.R, light * 0.75);
                pixels[at + 1] = Shade(paper.G, light);
                pixels[at + 2] = Shade(paper.B, light * 1.5);
                pixels[at + 3] = 255;
            }
        }

        WriteableBitmap picture = new WriteableBitmap(new PixelSize(Side, Side), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Opaque);
        using (ILockedFramebuffer target = picture.Lock())
        {
            for (int row = 0; row < Side; row++)
            {
                Marshal.Copy(pixels, row * Side * 4, target.Address + (row * target.RowBytes), Side * 4);
            }
        }

        return picture;
    }

    // Random numbers from 0 to 1 on a grid of cells by cells.
    private static double[] Grid(int cells, ulong stream)
    {
        SeededRandom random = new SeededRandom(31, stream);
        double[] values = new double[cells * cells];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = random.NextDouble();
        }

        return values;
    }

    // The grid's value at a pixel, blended between its four neighbours.
    private static double At(double[] grid, int cells, int x, int y)
    {
        double across = (double)x * cells / Side;
        double down = (double)y * cells / Side;
        int left = (int)across;
        int top = (int)down;
        double tx = Smooth(across - left);
        double ty = Smooth(down - top);
        int right = (left + 1) % cells;
        int bottom = (top + 1) % cells;
        double above = (grid[(top * cells) + left] * (1 - tx)) + (grid[(top * cells) + right] * tx);
        double below = (grid[(bottom * cells) + left] * (1 - tx)) + (grid[(bottom * cells) + right] * tx);
        return (above * (1 - ty)) + (below * ty);
    }

    // Slow at both ends, so the grid's squares do not show.
    private static double Smooth(double t)
    {
        return t * t * (3 - (2 * t));
    }

    private static byte Shade(byte part, double light)
    {
        return (byte)Math.Clamp((int)Math.Round(part * (1 + light)), 0, 255);
    }
}
