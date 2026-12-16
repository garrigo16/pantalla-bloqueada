using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Autor: Miquel Garrigo
internal sealed class ZanarkandBackdrop
{
    internal const int Width = 1672, Height = 941;
    internal static readonly Rect View = new Rect(0, 0, Width, Height);
    private static readonly Int32Rect SkyArea = new Int32Rect(0, 0, Width, 328);
    private static readonly Int32Rect LakeArea = new Int32Rect(426, 484, 670, 144);
    private static readonly Int32Rect FireArea = new Int32Rect(1244, 688, 88, 66);
    private const int WaterStripHeight = 3, FireStripHeight = 2;

    private readonly BitmapSource landscape, clouds;
    private readonly BitmapSource[] waterRows = new BitmapSource[LakeArea.Height / WaterStripHeight];
    private readonly BitmapSource[] fireRows = new BitmapSource[FireArea.Height / FireStripHeight];
    private readonly ImageBrush cloudsMask, waterMask, fireMask;

    internal ZanarkandBackdrop()
    {
        landscape = Load("Lago.png");
        if (landscape.PixelWidth != Width || landscape.PixelHeight != Height)
            throw new InvalidDataException("El fondo de Zanarkand tiene un tamaño inesperado.");

        clouds = Crop(landscape, new Int32Rect(0, 0, Width, SkyArea.Height + 3));
        cloudsMask = Mask(SkyArea, new PointCollection
        {
            new Point(-30, -30), new Point(1702, -30), new Point(1702, 159), new Point(1642, 141),
            new Point(1556, 96), new Point(1498, 101), new Point(1392, 126), new Point(1344, 161),
            new Point(1296, 122), new Point(1223, 139), new Point(1159, 182), new Point(1092, 192),
            new Point(1045, 235), new Point(992, 254), new Point(913, 277), new Point(833, 292),
            new Point(751, 270), new Point(639, 233), new Point(602, 188), new Point(510, 133),
            new Point(417, 85), new Point(329, 90), new Point(264, 115), new Point(251, 58),
            new Point(258, -10), new Point(145, -8), new Point(91, 47), new Point(50, 89), new Point(-30, 172)
        }, 19);

        // Start the fading mask inside the shore so moving samples cannot pull in the rocks.
        waterMask = Mask(LakeArea, new PointCollection
        {
            new Point(430, 498), new Point(580, 493), new Point(785, 488), new Point(1091, 486),
            new Point(1085, 500), new Point(1063, 518), new Point(1030, 531), new Point(987, 543),
            new Point(957, 559), new Point(928, 574), new Point(897, 589), new Point(862, 602),
            new Point(823, 610), new Point(771, 619), new Point(716, 626), new Point(682, 615),
            new Point(648, 608), new Point(633, 600), new Point(641, 592), new Point(625, 577),
            new Point(577, 580), new Point(555, 574), new Point(566, 558), new Point(534, 549),
            new Point(506, 543), new Point(493, 521), new Point(488, 510), new Point(434, 506)
        }, 16);
        for (int i = 0; i < waterRows.Length; i++)
            waterRows[i] = Crop(landscape, new Int32Rect(LakeArea.X, LakeArea.Y + i * WaterStripHeight,
                LakeArea.Width, WaterStripHeight));

        fireMask = Mask(FireArea, new PointCollection
        {
            new Point(1267, 688), new Point(1301, 688), new Point(1315, 704), new Point(1320, 723),
            new Point(1324, 743), new Point(1318, 754), new Point(1257, 754), new Point(1249, 743),
            new Point(1250, 725), new Point(1257, 707)
        }, 12);
        for (int i = 0; i < fireRows.Length; i++)
            fireRows[i] = Crop(landscape, new Int32Rect(FireArea.X, FireArea.Y + i * FireStripHeight,
                FireArea.Width, FireStripHeight));
    }

    internal void Draw(DrawingContext dc, double seconds)
    {
        dc.DrawImage(landscape, View);
        if (seconds == 0) return;

        double wind = 16 * Math.Sin(seconds * .088) + 2.4 * Math.Sin(seconds * .24);
        double lift = 1.5 * Math.Sin(seconds * .12);
        dc.PushOpacityMask(cloudsMask);
        dc.DrawImage(clouds, new Rect(wind, lift, clouds.PixelWidth, clouds.PixelHeight));
        dc.Pop();

        dc.PushOpacityMask(waterMask);
        for (int i = 0; i < waterRows.Length; i++)
        {
            int row = i * WaterStripHeight;
            double depth = (double)row / LakeArea.Height;
            double shift = (.75 + depth * .85) * Math.Sin(row * .135 - seconds * 1.05) +
                .32 * Math.Sin(row * .201 - seconds * 1.34 + .85);
            dc.DrawImage(waterRows[i], new Rect(LakeArea.X - shift, LakeArea.Y + row, LakeArea.Width, WaterStripHeight));
        }
        dc.Pop();
        DrawFire(dc, seconds);
    }

    private void DrawFire(DrawingContext dc, double seconds)
    {
        const double center = 1286;
        double sway = 4 * Math.Sin(seconds * 1.65) + 1.9 * Math.Sin(seconds * 2.67 + .8);
        double lift = 4.2 * Math.Sin(seconds * 1.31) + 1.6 * Math.Sin(seconds * 2.41);
        double width = .08 * Math.Sin(seconds * 1.82 + .4);
        dc.PushOpacityMask(fireMask);
        for (int i = 0; i < fireRows.Length; i++)
        {
            double y = FireArea.Y + i * FireStripHeight;
            double height = FireHeight(y), next = FireHeight(y + FireStripHeight);
            double shift = height * (sway + 1.45 * Math.Sin(seconds * 2.8 + y * .21));
            double stretch = 1 + width * height;
            dc.DrawImage(fireRows[i], new Rect(center + (FireArea.X - center) * stretch + shift, y - lift * height,
                FireArea.Width * stretch, FireStripHeight + lift * (height - next)));
        }
        dc.Pop();
    }

    private static double FireHeight(double row)
    {
        return Math.Pow(Math.Max(0, (FireArea.Y + FireArea.Height - row) / FireArea.Height), 1.32);
    }

    internal static Stream Open(string name)
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Zanarkand." + name);
        if (stream == null) throw new InvalidDataException("Falta un recurso de Zanarkand: " + name);
        return stream;
    }

    internal static BitmapSource Load(string name)
    {
        using (var stream = Open(name))
        {
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            frame.Freeze();
            return frame;
        }
    }

    private static BitmapSource Crop(BitmapSource source, Int32Rect bounds)
    {
        var image = new CroppedBitmap(source, bounds);
        image.Freeze();
        return image;
    }

    private static ImageBrush Mask(Int32Rect area, PointCollection shape, int feather)
    {
        int width = area.Width, height = area.Height;
        var distances = new int[width * height];
        for (int row = 0; row < height; row++)
        {
            double y = area.Y + row + .5;
            for (int x = 0; x < width; x++)
            {
                double position = area.X + x + .5;
                bool inside = false;
                for (int i = 0, j = shape.Count - 1; i < shape.Count; j = i++)
                {
                    Point a = shape[i], b = shape[j];
                    if ((a.Y > y) != (b.Y > y) && position < a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y))
                        inside = !inside;
                }
                distances[row * width + x] = inside ? feather : 0;
            }
        }

        // Two passes give the distance to the nearest boundary inside the mask.
        var pixels = new int[distances.Length];
        for (int i = 0; i < distances.Length; i++)
        {
            if (i % width > 0) distances[i] = Math.Min(distances[i], distances[i - 1] + 1);
            if (i >= width) distances[i] = Math.Min(distances[i], distances[i - width] + 1);
        }
        for (int i = distances.Length - 1; i >= 0; i--)
        {
            if (i % width < width - 1) distances[i] = Math.Min(distances[i], distances[i + 1] + 1);
            if (i + width < distances.Length) distances[i] = Math.Min(distances[i], distances[i + width] + 1);
            int alpha = 255 * Math.Max(0, distances[i] - 2) / (feather - 2);
            pixels[i] = alpha << 24;
        }
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
        bitmap.Freeze();
        var brush = new ImageBrush(bitmap)
        {
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(area.X, area.Y, width, height)
        };
        brush.Freeze();
        return brush;
    }
}
