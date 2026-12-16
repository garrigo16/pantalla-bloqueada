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
    private const int WispCount = 15;
    private const int TrailSamples = 11;
    private const double SampleDelay = .085, TrailLength = 47;
    private static readonly double[] TintStops = { 0, .20, .43, .69, .86, 1 };
    private static readonly Color[] Tints = { White, Blue, Pink, Green, Blue, White };

    private static readonly Drift[] Sparks =
    {
        new Drift(76.68, 78.3, -.55, -3.2, 12.8, 7.9),
        new Drift(76.89, 77.9, .85, -3.9, 17.1, 5.8),
        new Drift(77.02, 78.6, 1.2, -2.7, 23.3, 5.3)
    };

    internal static void Draw(DrawingContext dc, double seconds)
    {
        dc.PushOpacity(.62 + .18 * Math.Sin(seconds * 3.7) + .09 * Math.Sin(seconds * 8.1));
        dc.DrawEllipse(Fire, null, new Point(1286, 757), 153, 72);
        dc.Pop();

        foreach (var spark in Sparks)
        {
            double phase = (seconds + spark.Offset) % spark.Period / 2.2;
            if (phase >= 1) continue;
            var drift = new Vector(2.4 * Math.Sin(Math.PI * phase), 0);
            dc.PushOpacity(Math.Sin(Math.PI * phase) * (1 - .5 * phase));
            dc.DrawEllipse(Ember, null, spark.Origin + phase * spark.Travel + drift, 3 - 1.5 * phase, 2.6 - phase);
            dc.Pop();
        }

        var points = new Point[TrailSamples + 1];
        var distance = new double[points.Length];
        for (int wisp = 0; wisp < WispCount; wisp++)
        {
            double period = 47 + (wisp * 13 % 34);
            double time = seconds + wisp * 11.37 + 8;
            int cycle = (int)(time / period);
            double elapsed = time % period;
            DrawFlight(dc, new Flight(wisp, cycle), elapsed, period, time, points, distance);
        }
    }

    private static void DrawFlight(DrawingContext dc, Flight flight, double age, double period,
        double time, Point[] points, double[] distance)
    {
        double phase = age / period;
        Point head = flight.Position(phase);
        const double margin = TrailLength + 12;
        if (head.X < -margin || head.Y < -margin || head.X > ZanarkandBackdrop.Width + margin ||
            head.Y > ZanarkandBackdrop.Height + margin) return;
        double alpha = Ease(Math.Min(1, Math.Min(phase, 1 - phase) * 13)) * .84;
        int count = 0;
        points[0] = head;
        for (int i = 1; i <= TrailSamples && age >= i * SampleDelay; i++)
        {
            Point older = flight.Position((age - i * SampleDelay) / period);
            Vector step = older - points[count];
            double length = step.Length;
            if (length < .05) continue;
            double remaining = TrailLength - distance[count];
            points[count + 1] = length > remaining ? points[count] + step * (remaining / length) : older;
            distance[count + 1] = distance[count] + Math.Min(length, remaining);
            count++;
            if (remaining <= length) break;
        }

        dc.PushOpacity(alpha);
        if (count > 0) DrawTrail(dc, points, distance, count, time);
        dc.DrawEllipse(Halo, null, head, 11, 11);
        dc.DrawEllipse(Core, null, head, 1.9, 1.9);
        dc.Pop();
    }

    private static void DrawTrail(DrawingContext dc, Point[] points, double[] distance, int count, double time)
    {
        double total = distance[count];
        for (int i = count; i > 0; i--)
        {
            double from = distance[i - 1] / total, to = distance[i] / total;
            var brush = new LinearGradientBrush(TrailTint(from, time), TrailTint(to, time), points[i - 1], points[i])
            {
                MappingMode = BrushMappingMode.Absolute
            };
            brush.Freeze();
            var pen = new Pen(brush, 2.9 - .95 * (from + to)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            dc.DrawLine(pen, points[i - 1], points[i]);
        }
    }

    private static Color TrailTint(double fraction, double time)
    {
        double phase = fraction + .075 * Math.Sin(time * 1.24) * Math.Sin(Math.PI * fraction);
        int i = Segment(TintStops, phase);
        double t = Ease((phase - TintStops[i]) / (TintStops[i + 1] - TintStops[i]));
        Color a = Tints[i], b = Tints[i + 1];
        byte alpha = (byte)(190 * Math.Pow(1 - fraction, .78));
        return Color.FromArgb(alpha, (byte)Blend(a.R, b.R, t), (byte)Blend(a.G, b.G, t), (byte)Blend(a.B, b.B, t));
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

    private struct Flight
    {
        private readonly Point start, first, second, end;
        private readonly int seed;
        private readonly double curl, paceFrequency, horizontalFrequency, verticalFrequency;

        internal Flight(int wisp, int cycle)
        {
            seed = unchecked(wisp * 3943 + cycle * 18743);
            int entry = (int)(Sample(seed) * 4);
            int exit = (entry + 1 + (int)(Sample(seed + 11) * 3)) % 4;
            start = Edge(entry, Sample(seed + 19));
            end = Edge(exit, Sample(seed + 31));
            first = Attract(start, seed + 43);
            second = Attract(end, seed + 61);
            curl = Sample(seed + 83) * 2 * Math.PI;
            paceFrequency = 26 + 20 * Sample(seed + 91);
            horizontalFrequency = 13 + 6 * Sample(seed + 119);
            verticalFrequency = 14 + 7 * Sample(seed + 137);
        }

        internal Point Position(double t)
        {
            // Vary the pace between the same entry and exit, then add smooth changes of heading.
            double correction = Math.Sin(t * paceFrequency + curl) -
                Blend(Math.Sin(curl), Math.Sin(paceFrequency + curl), t);
            double progress = t + .5 * correction / paceFrequency;
            double u = 1 - progress, a = u * u * u, b = 3 * u * u * progress;
            double c = 3 * u * progress * progress, d = progress * progress * progress;
            double sway = 4 * t * (1 - t);
            double dx = 22 * DriftAt(t * horizontalFrequency, seed + 101) + 8 * Math.Sin(t * 15 + curl);
            double dy = 16 * DriftAt(t * verticalFrequency + .38, seed + 139) + 6 * Math.Cos(t * 12 + curl);
            return new Point(a * start.X + b * first.X + c * second.X + d * end.X + sway * dx,
                a * start.Y + b * first.Y + c * second.Y + d * end.Y + sway * dy);
        }

        private static double DriftAt(double t, int seed)
        {
            int step = (int)t;
            int left = unchecked(seed + step * 271);
            return 2 * Blend(Sample(left), Sample(unchecked(left + 271)), Ease(t - step)) - 1;
        }

        private static Point Edge(int side, double offset)
        {
            const double margin = 30;
            double x = offset * ZanarkandBackdrop.Width, y = offset * ZanarkandBackdrop.Height;
            switch (side)
            {
                case 0: return new Point(-margin, y);
                case 1: return new Point(x, -margin);
                case 2: return new Point(ZanarkandBackdrop.Width + margin, y);
                default: return new Point(x, ZanarkandBackdrop.Height + margin);
            }
        }

        private static Point Attract(Point edge, int seed)
        {
            var inside = new Point(Sample(seed) * ZanarkandBackdrop.Width, Sample(seed + 7) * ZanarkandBackdrop.Height);
            return edge + (inside - edge) * .76;
        }

        private static double Sample(int seed)
        {
            uint hash = unchecked((uint)seed + 0x9e3779b9u);
            hash = unchecked((hash ^ (hash >> 16)) * 0x21f0aaadu);
            hash = unchecked((hash ^ (hash >> 15)) * 0x735a2d97u);
            return (hash ^ (hash >> 15)) / 4294967296.0;
        }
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
