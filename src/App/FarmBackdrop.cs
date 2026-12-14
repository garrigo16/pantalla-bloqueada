using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Autor: Miquel Garrigo
internal sealed class FarmBackdrop
{
    internal const int Width = 1184, Height = 666;
    private const int WaterFrames = 30, BreezeFrames = 17;
    internal static readonly Rect View = new Rect(0, 0, Width, Height);
    internal static readonly Geometry Pond = Shape(
        "M831,302 L859,292 885,286 926,283 975,283 1021,287 1066,292 1119,301 1154,313 1141,325 " +
        "1119,336 1078,341 1036,342 997,342 956,341 919,338 883,332 847,318 Z");
    private readonly BitmapSource landscape;
    private readonly Patch pond, westCrops, eastCrops;
    private readonly Patch[] canopies;

    internal FarmBackdrop()
    {
        var image = LoadBitmap("FarmBackdrop.jpg");
        if (image.PixelWidth != Width || image.PixelHeight != Height)
            throw new InvalidDataException("El fondo de la granja tiene un tamaño inesperado.");
        var decoded = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var source = new int[Width * Height];
        decoded.CopyPixels(source, Width * 4, 0);
        ClearPaintedSmoke(source);
        landscape = Freeze(source, Width, Height);

        pond = new Patch(source, Pond, WaterFrames, (row, frame) =>
        {
            double phase = frame * 2 * Math.PI / WaterFrames;
            return 3 * Math.Sin(row * .27 - phase) + Math.Cos(row * .13 + 2 * phase);
        });
        westCrops = Wind(source, "M96,395 L133,387 166,383 196,389 235,460 249,510 218,508 168,502 118,489 Z");
        eastCrops = Wind(source, "M659,367 L701,364 734,371 758,382 791,445 762,449 727,438 701,423 672,411 Z");
        canopies = new[] {
            Canopy(source, "M0,0 H496 V30 L433,39 354,57 298,68 255,105 231,132 151,135 115,115 63,143 22,130 0,101 Z", 5.6),
            Canopy(source, "M411,201 L442,169 494,156 534,160 572,179 593,208 571,236 533,244 503,232 472,245 437,230 Z", 3.7),
            Canopy(source, "M579,219 L604,195 647,183 677,199 684,222 666,244 641,238 610,245 582,233 Z", 3),
            Canopy(source, "M708,208 L740,182 781,176 822,183 850,204 843,231 805,249 774,240 744,251 711,235 Z", 3.5),
            Canopy(source, "M839,218 L862,197 899,194 921,209 928,229 904,246 875,247 850,237 Z", 2.8),
            Canopy(source, "M996,211 L1016,190 1052,174 1085,178 1117,193 1139,215 1116,244 1086,247 1055,251 1019,242 Z", 3.8)
        };
    }

    private static Patch Wind(int[] source, string outline)
    {
        var clip = Shape(outline);
        var bounds = clip.Bounds;
        return new Patch(source, clip, BreezeFrames, (row, frame) =>
        {
            double height = (bounds.Bottom - row) / bounds.Height;
            return 2.4 * height * Bend(frame);
        });
    }

    private static Patch Canopy(int[] source, string outline, double amplitude)
    {
        var clip = Shape(outline);
        var bounds = clip.Bounds;
        return new Patch(source, clip, BreezeFrames, (row, frame) =>
        {
            double height = (bounds.Bottom - row) / bounds.Height;
            double tip = bounds.Top == 0 ? 1 : Math.Min(1, (row - bounds.Top) / 8);
            return amplitude * Bend(frame) * (.36 + .64 * height) * tip * Math.Min(1, (bounds.Bottom - row) / 12);
        }, (x, y, drift) =>
        {
            double edge = Math.Min(x - bounds.Left, bounds.Right - x);
            int shift = (int)Math.Round(drift * Math.Min(1, edge / 10));
            int position = y * Width + x;
            int pixel = source[position];
            if (shift == 0) return pixel;
            int moved = source[position - shift];
            // Move the leaf pattern and its silhouette against the sky, keeping woody parts fixed.
            if (IsLeaf(pixel)) return IsLeaf(moved) || IsSky(moved) ? moved : pixel;
            return IsSky(pixel) && IsLeaf(moved) ? moved : pixel;
        });
    }

    private static bool IsLeaf(int color)
    {
        int red = (color >> 16) & 255, green = (color >> 8) & 255, blue = color & 255;
        return (red >= 100 && red - green >= 18 && green - blue >= 14) ||
            (green >= 65 && green - red >= 7 && green - blue >= 13);
    }

    private static bool IsSky(int color)
    {
        int red = (color >> 16) & 255, green = (color >> 8) & 255, blue = color & 255;
        return blue - red >= 12 && blue - green >= 7;
    }

    private static double Bend(int frame) { return 2.0 * frame / (BreezeFrames - 1) - 1; }

    internal static double Breeze(double seconds)
    {
        double phase = seconds * 2 * Math.PI / 5.2;
        return .82 * Math.Sin(phase) + .18 * Math.Sin(2 * phase);
    }

    internal void Draw(DrawingContext dc, double seconds, double breeze)
    {
        dc.DrawImage(landscape, View);
        pond.Draw(dc, (int)(seconds * WaterFrames / 4.3) % WaterFrames);
        int windFrame = (int)Math.Round((breeze + 1) * (BreezeFrames - 1) / 2);
        westCrops.Draw(dc, windFrame);
        eastCrops.Draw(dc, windFrame);
        foreach (var canopy in canopies) canopy.Draw(dc, windFrame);
    }

    private sealed class Patch
    {
        private readonly Geometry clip;
        private readonly Rect area;
        private readonly BitmapSource[] frames;

        internal Patch(int[] source, Geometry clip, int count, Func<int, int, double> displacement,
            Func<int, int, double, int> sample = null)
        {
            this.clip = clip;
            area = clip.Bounds;
            int columns = (int)area.Width, rows = (int)area.Height;
            int left = (int)area.Left, top = (int)area.Top;
            frames = new BitmapSource[count];
            var pixels = new int[columns * rows];
            for (int step = 0; step < count; step++)
            {
                for (int row = 0; row < rows; row++)
                {
                    int y = top + row;
                    double drift = displacement(y, step);
                    if (sample == null)
                        Array.Copy(source, y * Width + left - (int)Math.Round(drift), pixels, row * columns, columns);
                    else
                        for (int column = 0; column < columns; column++)
                            pixels[row * columns + column] = sample(left + column, y, drift);
                }
                frames[step] = Freeze(pixels, columns, rows);
            }
        }

        internal void Draw(DrawingContext dc, int index)
        {
            dc.PushClip(clip);
            dc.DrawImage(frames[index], area);
            dc.Pop();
        }
    }

    private static void ClearPaintedSmoke(int[] pixels)
    {
        // The narrow sky patch under the moving plume contains no foreground objects.
        const int left = 297, right = 404;
        for (int y = 60; y < 145; y++)
        {
            int edge = y * Width;
            int first = pixels[edge + left], last = pixels[edge + right];
            for (int x = left + 1; x < right; x++)
            {
                double blend = (x - left) / (double)(right - left);
                int pixel = pixels[edge + x];
                int red = Blend(first, last, 16, blend), green = Blend(first, last, 8, blend);
                if (((pixel >> 16) & 255) > red + 9 && ((pixel >> 8) & 255) > green + 10)
                    pixels[edge + x] = unchecked((int)0xff000000) | (red << 16) | (green << 8) | Blend(first, last, 0, blend);
            }
        }
    }

    private static int Blend(int left, int right, int shift, double blend)
    {
        return (int)Math.Round(((left >> shift) & 255) * (1 - blend) + ((right >> shift) & 255) * blend);
    }

    private static Geometry Shape(string path)
    {
        var geometry = Geometry.Parse(path);
        geometry.Freeze();
        return geometry;
    }

    private static BitmapSource Freeze(int[] pixels, int width, int height)
    {
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    internal static BitmapSource LoadBitmap(string name)
    {
        using (var stream = typeof(FarmBackdrop).Assembly.GetManifestResourceStream(name))
        {
            if (stream == null) throw new InvalidDataException("Falta un recurso de la granja: " + name);
            var bitmap = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
