using System;
using System.Windows;

// Autor: Miquel Garrigo
internal sealed partial class LunarBackdropMotion
{
    // Coordinates follow the shoreline and reed beds of the bundled 480 × 270 scene.
    private static readonly Point[] Shoreline =
    {
        new Point(35, 136), new Point(45, 162), new Point(67, 170), new Point(93, 171),
        new Point(120, 173), new Point(130, 172), new Point(136, 168), new Point(149, 168),
        new Point(159, 172), new Point(166, 181), new Point(185, 187), new Point(223, 194),
        new Point(258, 194), new Point(265, 186), new Point(275, 183), new Point(288, 185),
        new Point(295, 175), new Point(305, 172), new Point(323, 172), new Point(336, 175),
        new Point(342, 182), new Point(354, 183), new Point(363, 185), new Point(371, 192),
        new Point(399, 193), new Point(420, 184), new Point(443, 159), new Point(480, 159)
    };
    private static readonly Rect LeftReeds = new Rect(106, 137, 37, 39);
    private static readonly Rect RightReeds = new Rect(356, 155, 52, 43);

    private static Patch CreateWater(int[] pixels, int width, int height)
    {
        double sx = (double)width / LunarBackdrop.Width, sy = (double)height / LunarBackdrop.Height;
        var bounds = RasterBounds(new Rect(35, 125, 445, 73), sx, sy);
        int columns = bounds.Width, rows = bounds.Height;
        var patch = new Patch(SceneBounds(bounds, sx, sy), WaterFrames);

        var source = new int[columns * rows];
        var ripple = new float[source.Length];
        var reed = new float[source.Length];
        for (int x = 0; x < columns; x++)
        {
            double sceneX = (bounds.X + x) / sx;
            double shore = ShoreAt(sceneX);
            for (int y = 0; y < rows; y++)
            {
                double sceneY = (bounds.Y + y) / sy;
                int index = y * columns + x;
                int colour = pixels[(bounds.Y + y) * width + bounds.X + x];
                source[index] = colour;
                if (sceneY <= shore && IsWater(colour, sceneX, sceneY))
                    ripple[index] = (float)Math.Min(1, Math.Max(0, (sceneY - 125) / 11));
                // The beds are disjoint, so the sign selects a breeze phase.
                reed[index] = (float)(3.4 * ReedBend(LeftReeds, sceneX, sceneY) -
                    3.9 * ReedBend(RightReeds, sceneX, sceneY));
            }
        }

        var frame = new int[source.Length];
        for (int step = 0; step < WaterFrames; step++)
        {
            double phase = Turn * step / WaterFrames;
            double leftWind = Math.Sin(phase + .3);
            double rightWind = Math.Sin(phase - .75);
            for (int y = 0; y < rows; y++)
            {
                double wave = Math.Sin(phase - y / sy * .22);
                double shine = 7.5 * Math.Sin(phase - y / sy * .16 + .7);
                double crossWave = .36 * Math.Cos(phase - y / sy * .18);
                for (int x = 0; x < columns; x++)
                {
                    int index = y * columns + x;
                    double stem = reed[index];
                    double wind = stem >= 0 ? leftWind : -rightWind;
                    int bentX = ClampCoordinate(x + (int)Math.Round(stem * wind * sx), columns);
                    int bentIndex = y * columns + bentX;
                    int colour = source[bentIndex];
                    double strength = ripple[bentIndex];
                    if (strength > 0)
                    {
                        double side = 2.0 * x / (columns - 1) - 1;
                        int dx = (int)Math.Round((2.7 * wave + crossWave * side) * strength * sx);
                        int dy = (int)Math.Round(.26 * wave * strength * sy);
                        int sample = ClampCoordinate(y + dy, rows) * columns + ClampCoordinate(bentX + dx, columns);
                        // A wave can sample the lake, but must not pull a reed or a rock across the bank.
                        if (ripple[sample] > 0) colour = source[sample];
                        double reflection = Math.Min(1, Math.Max(0, (((colour >> 8) & 255) - 65) / 111.0));
                        colour = Tint(colour, (int)Math.Round(shine * reflection * strength));
                    }
                    frame[index] = colour;
                }
            }
            patch.Frames[step] = Freeze(frame, columns, rows);
        }
        return patch;
    }

    private static bool IsWater(int colour, double x, double y)
    {
        // The moon adds pale highlights to the central blue area.
        if (x >= 238 && x <= 282 && y < 169) return true;
        int red = (colour >> 16) & 255, green = (colour >> 8) & 255, blue = colour & 255;
        return blue - green >= 16 && blue - red >= 29 && green < 104;
    }

    private static double ReedBend(Rect bed, double x, double y)
    {
        if (y <= bed.Top || y >= bed.Bottom) return 0;
        double side = 2 * (x - bed.Left) / bed.Width - 1;
        double across = Math.Max(0, 1 - side * side);
        double height = (bed.Bottom - y) / bed.Height;
        return across * across * height * height * Math.Min(1, (y - bed.Top) / 5);
    }

    private static double ShoreAt(double x)
    {
        for (int i = 1; i < Shoreline.Length; i++)
        {
            Point right = Shoreline[i];
            if (x > right.X) continue;
            Point left = Shoreline[i - 1];
            double t = (x - left.X) / (right.X - left.X);
            return left.Y + (right.Y - left.Y) * t;
        }
        return Shoreline[Shoreline.Length - 1].Y;
    }

    private static int ClampCoordinate(int value, int size) { return Math.Max(0, Math.Min(size - 1, value)); }
}
