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
    private readonly Actor[] actors =
    {
        new Actor("Tidus.png", new Rect(1336.32, 367.72, 67, 46.32), new Rect(-45.5, -25.64, 132.35, 90.17),
            false, "M0,0 H38.19 V30.57 H50.25 V46.32 H0 Z"),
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
        dc.DrawImage(equipment, new Rect(990, 721, 50, 76));
        foreach (var actor in actors) actor.Draw(dc, seconds);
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
                    frames[i] = ShadeFrame(image, name == "Tidus.png" ? .75f : .85f);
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
