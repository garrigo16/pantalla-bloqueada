using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gdi = System.Drawing;
using GdiImage = System.Drawing.Imaging;

// Autor: Miquel Garrigo
internal sealed class ZanarkandCast
{
    private readonly BitmapSource equipment = ZanarkandBackdrop.Load("Equipo.png");
    private readonly Walker tidus = new Walker();
    private readonly Actor[] actors =
    {
        new Actor("Yuna.gif", new Rect(1153.02, 674.13, 55.84, 50.87), new Rect(-76.93, -34.74, 198.53, 167.51), true),
        new Actor("Auron.gif", new Rect(1349.17, 670.33, 94.1, 55.67), new Rect(-82.17, -37.11, 212.06, 139.17),
            false, "M0,0 H61.16 V55.67 H0 Z"),
        new Actor("Rikku.gif", new Rect(1074.04, 731.59, 52.42, 55.41), new Rect(-94.35, -50.92, 239.62, 142.27), true),
        new Actor("Wakka.gif", new Rect(1426.01, 718.69, 61.31, 69.31), new Rect(-73.3, -23.99, 213.25, 126.62), false),
        new Actor("Kimahri.gif", new Rect(1338.97, 745.17, 99.46, 84.83), new Rect(-89.22, -58.5, 263.27, 178.44), false),
        new Actor("Lulu.gif", new Rect(1178.04, 765.11, 62.01, 64.89), new Rect(-76.43, -34.61, 230.72, 136.99), true)
    };

    internal void Draw(DrawingContext dc, double seconds)
    {
        tidus.Draw(dc, seconds);
        dc.DrawImage(equipment, new Rect(990, 721, 50, 76));
        foreach (var actor in actors) actor.Draw(dc, seconds);
    }

    private sealed class Walker
    {
        private const double Pace = 17, LookoutPause = 10, CampPause = 18, PaceRamp = 1.6;
        private const int RestFrame = 6;
        // Follow the bare earth around the exposed slabs and enter the camp from the east.
        private static readonly Point[] Route =
        {
            new Point(1360, 414), new Point(1346, 419), new Point(1336, 437), new Point(1335, 455),
            new Point(1322, 475), new Point(1331, 488), new Point(1366, 483), new Point(1396, 487),
            new Point(1415, 493), new Point(1449, 500), new Point(1458, 513), new Point(1449, 526),
            new Point(1422, 539), new Point(1397, 548), new Point(1370, 561), new Point(1345, 581),
            new Point(1320, 596), new Point(1307, 604), new Point(1292, 621), new Point(1287, 640),
            new Point(1307, 657), new Point(1347, 674), new Point(1388, 688), new Point(1410, 709),
            new Point(1419, 730), new Point(1410, 748)
        };
        private static readonly int[] Footsteps = { 0, 1, 0, 2 };
        private static readonly Brush Shadow = MakeShadow();
        private readonly double[] distances = new double[Route.Length];
        private readonly DrawingGroup[] frames = new DrawingGroup[RestFrame + 1];

        internal Walker()
        {
            for (int i = 1; i < Route.Length; i++)
                distances[i] = distances[i - 1] + (Route[i] - Route[i - 1]).Length;
            var sheet = ZanarkandBackdrop.Load("TidusPaseo.png");
            for (int i = 0; i < frames.Length; i++)
            {
                var frame = new CroppedBitmap(sheet, new Int32Rect(i * 32, 0, 32, 32));
                frame.Freeze();
                var drawing = new DrawingGroup { Opacity = .87 };
                RenderOptions.SetBitmapScalingMode(drawing, BitmapScalingMode.NearestNeighbor);
                drawing.Children.Add(new ImageDrawing(frame, new Rect(-16, -28, 32, 32)));
                drawing.Freeze();
                frames[i] = drawing;
            }
        }

        internal void Draw(DrawingContext dc, double seconds)
        {
            double length = distances[distances.Length - 1], travel = length / Pace + PaceRamp;
            double t = seconds % (LookoutPause + CampPause + 2 * travel);
            double down = t - LookoutPause, up = down - travel - CampPause;
            bool climbing = up >= 0;
            bool sitting = down >= travel && !climbing;
            double walked = WalkDistance(climbing ? up : down, travel, length);
            double distance = climbing ? length - walked : walked;
            int leg = 1;
            while (leg + 1 < Route.Length && distance > distances[leg]) leg++;
            double fraction = (distance - distances[leg - 1]) / (distances[leg] - distances[leg - 1]);
            Point feet = Route[leg - 1] + (Route[leg] - Route[leg - 1]) * fraction;
            double scale = 1.55 + .52 * distance / length;
            int step = Footsteps[(int)(walked / 5.2) % Footsteps.Length];
            int direction = climbing || down < 0 ? 3 : 0;

            dc.DrawEllipse(Shadow, null, feet + new Vector(0, -.5), 5.5 * scale, 2 * scale);
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, feet.X, feet.Y));
            dc.DrawDrawing(frames[sitting ? RestFrame : direction + step]);
            dc.Pop();
        }

        private static double WalkDistance(double elapsed, double travel, double length)
        {
            double seconds = Math.Max(0, Math.Min(travel, elapsed));
            if (seconds < PaceRamp) return Pace * seconds * seconds / (2 * PaceRamp);
            double remaining = travel - seconds;
            if (remaining < PaceRamp) return length - Pace * remaining * remaining / (2 * PaceRamp);
            return Pace * (seconds - PaceRamp / 2);
        }

        private static Brush MakeShadow()
        {
            var brush = new RadialGradientBrush(Color.FromArgb(155, 18, 12, 16), Colors.Transparent);
            brush.Freeze();
            return brush;
        }
    }

    private sealed class Actor
    {
        private readonly BitmapSource[] frames;
        private readonly double[] frameEnds;
        private readonly Geometry clip;
        private readonly MatrixTransform position;
        private readonly Rect sprite;

        internal Actor(string name, Rect bounds, Rect sprite, bool flip, string outline = null)
        {
            this.sprite = sprite;
            clip = outline == null ? new RectangleGeometry(new Rect(0, 0, bounds.Width, bounds.Height)) : Geometry.Parse(outline);
            clip.Freeze();
            position = new MatrixTransform(flip ? -1 : 1, 0, 0, 1, flip ? bounds.Right : bounds.Left, bounds.Top);
            position.Freeze();

            using (var stream = ZanarkandBackdrop.Open(name))
            using (var image = Gdi.Image.FromStream(stream))
            {
                var dimension = new GdiImage.FrameDimension(image.FrameDimensionsList[0]);
                var delays = Array.Find(image.PropertyItems, property => property.Id == 0x5100);
                frames = new BitmapSource[image.GetFrameCount(dimension)];
                frameEnds = new double[frames.Length];
                double time = 0;
                for (int i = 0; i < frames.Length; i++)
                {
                    if (frames.Length > 1) image.SelectActiveFrame(dimension, i);
                    frames[i] = ShadeFrame(image, .85f);
                    int delay = delays != null && delays.Value.Length >= (i + 1) * 4 ? BitConverter.ToInt32(delays.Value, i * 4) : 10;
                    time += Math.Max(2, delay) / 100.0;
                    frameEnds[i] = time;
                }
            }
        }

        internal void Draw(DrawingContext dc, double seconds)
        {
            double time = seconds % frameEnds[frameEnds.Length - 1];
            int frame = 0;
            while (frame + 1 < frameEnds.Length && time >= frameEnds[frame]) frame++;

            dc.PushTransform(position);
            dc.PushClip(clip);
            dc.DrawImage(frames[frame], sprite);
            dc.Pop();
            dc.Pop();
        }

        private static BitmapSource ShadeFrame(Gdi.Image image, float brightness)
        {
            var format = GdiImage.PixelFormat.Format32bppPArgb;
            var bounds = new Gdi.Rectangle(0, 0, image.Width, image.Height);
            using (var bitmap = new Gdi.Bitmap(bounds.Width, bounds.Height, format))
            {
                using (var graphics = Gdi.Graphics.FromImage(bitmap))
                using (var shading = new GdiImage.ImageAttributes())
                {
                    graphics.CompositingMode = Gdi.Drawing2D.CompositingMode.SourceCopy;
                    shading.SetColorMatrix(new GdiImage.ColorMatrix(new[]
                    {
                        new[] { brightness * .84f, .07f, .05f, 0, 0 },
                        new[] { .12f, brightness * .84f, .09f, 0, 0 },
                        new[] { .03f, .02f, brightness * .83f, 0, 0 },
                        new[] { 0f, 0f, 0f, 1f, 0f },
                        new[] { 0f, 0f, 0f, 0f, 1f }
                    }));
                    graphics.DrawImage(image, bounds, 0, 0, bounds.Width, bounds.Height, Gdi.GraphicsUnit.Pixel, shading);
                }

                var data = bitmap.LockBits(bounds, GdiImage.ImageLockMode.ReadOnly, format);
                try
                {
                    var pixels = new byte[data.Stride * bounds.Height];
                    Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                    var frame = BitmapSource.Create(bounds.Width, bounds.Height, 96, 96,
                        PixelFormats.Pbgra32, null, pixels, data.Stride);
                    frame.Freeze();
                    return frame;
                }
                finally { bitmap.UnlockBits(data); }
            }
        }
    }
}
