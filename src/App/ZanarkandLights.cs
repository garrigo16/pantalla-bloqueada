using System;
using System.Windows;
using System.Windows.Media;

// Autor: Miquel Garrigo
internal static class ZanarkandLights
{
    private static readonly Color White = Color.FromRgb(249, 254, 255);
    private static readonly Color Blue = Color.FromRgb(131, 210, 255);
    private static readonly Color Pink = Color.FromRgb(255, 172, 217);
    private static readonly Color Green = Color.FromRgb(163, 246, 204);
    private static readonly Brush Core = Solid(Color.FromRgb(233, 252, 255));
    private static readonly Brush Halo = Glow(Color.FromArgb(125, 117, 194, 250));
    private static readonly Brush Fire = Glow(Color.FromArgb(76, 243, 164, 72));
    private static readonly Brush Ember = Glow(Color.FromArgb(220, 255, 194, 116));
    private static readonly double[] PathTimes = { 0, .24, .52, .77, 1 };
    private static readonly double[] Across = { 0, .52, -.28, .66, 1 };
    private static readonly double[] Up = { 0, .21, .53, .82, 1 };
    private static readonly double[] Brightness = { 0, .46, .92, .58, 0 };
    private static readonly double[] Trail = { .72, .62, .51, .40, .29, .19, .09 };
    private static readonly double[] TintTimes = { 0, .12, .34, .57, .80, 1 };
    private static readonly Color[] Tints = { White, White, Blue, Pink, Green, White };

    private static readonly Drift[] Wisps =
    {
        new Drift(28, 58, 4.5, -8, 17.2, 7.4), new Drift(39, 60, -3.2, -12, 19.1, 9.5),
        new Drift(46, 52, 3.1, -9.7, 13.5, 2.8), new Drift(53, 57, -4.1, -9, 16.1, 11.9),
        new Drift(59, 55, 2.8, -11, 18.7, 8.1), new Drift(64, 46, -3.3, -9.2, 14.2, 9.7),
        new Drift(70, 56, 3.6, -12.2, 18.3, 5.2), new Drift(62, 66, -5.3, -8.4, 15.9, 4.2),
        new Drift(78, 60, 4.7, -8.3, 17.4, 9.3)
    };

    private static readonly Drift[] Sparks =
    {
        new Drift(76.4, 78.9, -1.9, -3.8, 4.7, 1.7), new Drift(76.8, 78.9, 1.6, -4.8, 5.4, 3.6),
        new Drift(77.2, 78.9, 2.1, -3.5, 4.1, .9), new Drift(76.7, 78.9, -.8, -4.4, 6.5, 5.5)
    };

    internal static void Draw(DrawingContext dc, double seconds)
    {
        dc.PushOpacity(.62 + .18 * Math.Sin(seconds * 3.7) + .09 * Math.Sin(seconds * 8.1));
        dc.DrawEllipse(Fire, null, new Point(1286, 757), 153, 72);
        dc.Pop();

        foreach (var spark in Sparks)
        {
            double phase = (seconds + spark.Offset) % spark.Period / spark.Period;
            dc.PushOpacity(Math.Sin(Math.PI * phase) * .85);
            dc.DrawEllipse(Ember, null, spark.Origin + phase * spark.Travel, 3.5 - 2 * phase, 3 - phase);
            dc.Pop();
        }

        foreach (var wisp in Wisps)
        {
            double time = seconds + wisp.Offset;
            for (int i = Trail.Length - 1; i >= 0; i--)
            {
                double positionDelay = (i + 1) * .15;
                DrawWisp(dc, wisp, time - positionDelay, Trail[i], Tint(time + 1.5 * positionDelay));
            }
            DrawWisp(dc, wisp, time, 1, Core);
        }
    }

    private static void DrawWisp(DrawingContext dc, Drift drift, double time, double intensity, Brush brush)
    {
        double phase = time % drift.Period / drift.Period;
        int i = Segment(PathTimes, phase);
        double t = Ease((phase - PathTimes[i]) / (PathTimes[i + 1] - PathTimes[i]));
        double alpha = Blend(Brightness[i], Brightness[i + 1], t);
        var point = drift.Origin + new Vector(drift.Travel.X * Blend(Across[i], Across[i + 1], t),
            drift.Travel.Y * Blend(Up[i], Up[i + 1], t));
        dc.PushOpacity(intensity * alpha);
        if (intensity == 1) dc.DrawEllipse(Halo, null, point, 11, 11);
        dc.DrawEllipse(brush, null, point, 1.9, 1.9);
        dc.Pop();
    }

    private static Brush Tint(double time)
    {
        double phase = time % 6 / 6;
        int i = Segment(TintTimes, phase);
        double t = Ease((phase - TintTimes[i]) / (TintTimes[i + 1] - TintTimes[i]));
        Color a = Tints[i], b = Tints[i + 1];
        return Solid(Color.FromRgb((byte)Blend(a.R, b.R, t), (byte)Blend(a.G, b.G, t), (byte)Blend(a.B, b.B, t)));
    }

    private static int Segment(double[] stops, double t)
    {
        int i = 0;
        while (i + 2 < stops.Length && t >= stops[i + 1]) i++;
        return i;
    }

    private static double Ease(double t) { return t * t * (3 - 2 * t); }
    private static double Blend(double a, double b, double t) { return a + (b - a) * t; }

    private static Brush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Brush Glow(Color color)
    {
        var brush = new RadialGradientBrush(color, Color.FromArgb(0, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    private struct Drift
    {
        internal readonly Point Origin;
        internal readonly Vector Travel;
        internal readonly double Period, Offset;

        internal Drift(double x, double y, double dx, double dy, double period, double offset)
        {
            Origin = new Point(x * ZanarkandBackdrop.Width / 100, y * ZanarkandBackdrop.Height / 100);
            Travel = new Vector(dx * ZanarkandBackdrop.Width / 100, dy * ZanarkandBackdrop.Width / 100);
            Period = period;
            Offset = offset;
        }
    }
}
