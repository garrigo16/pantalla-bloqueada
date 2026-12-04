using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Autor: Miquel Garrigo
internal sealed partial class LunarScene
{
    private sealed class GyaradosVisit
    {
        private const double Rise = 1250, Hold = 2100, Dive = 1200;
        private const double SubmergedAt = Rise + Hold + Dive;
        private const double LastRipple = SubmergedAt - 620;
        private const double RingLife = 1450, RingSpacing = 215, SpriteScale = 1.10;
        private static readonly Pen Ripple = MakeRipple();
        private readonly LunarFrame[] poses;
        private readonly Point surface;
        private readonly RectangleGeometry aboveWater;
        private readonly Dictionary<LunarFrame, BitmapSource> lit = new Dictionary<LunarFrame, BitmapSource>();
        private readonly double start;
        internal double End { get { return start + LastRipple + 2 * RingSpacing + RingLife; } }

        internal GyaradosVisit(LunarFrame[] poses, Point surface, double start)
        {
            this.poses = poses;
            this.surface = surface;
            this.start = start;
            aboveWater = new RectangleGeometry(new Rect(0, 0, View.Width, surface.Y));
            aboveWater.Freeze();
        }

        internal void Draw(DrawingContext dc, double clock)
        {
            double elapsed = clock - start;
            DrawRipples(dc, elapsed);
            DrawRipples(dc, elapsed - LastRipple);

            double submersion = Math.Min(1, Math.Min(elapsed / Rise, (SubmergedAt - elapsed) / Dive));
            if (submersion <= 0) return;
            double ease = submersion * submersion * (3 - 2 * submersion);
            double visible = ease * (36 + 1.1 * Math.Sin(elapsed / 310));
            // RearUp frames 3–10 stay raised, with enough movement to breathe while surfacing.
            var pose = poses[3 + (int)(elapsed / 175) % 8];
            BitmapSource sprite;
            if (!lit.TryGetValue(pose, out sprite))
            {
                sprite = ApplyMoonlight(pose, surface, false, false);
                lit.Add(pose, sprite);
            }
            double inkTop = pose.Bottom - pose.InkHeight;
            dc.PushClip(aboveWater);
            dc.DrawImage(sprite, new Rect(Math.Round(surface.X - pose.Center * SpriteScale),
                Math.Round(surface.Y - visible - inkTop * SpriteScale),
                Math.Round(pose.Width * SpriteScale), Math.Round(pose.Height * SpriteScale)));
            dc.Pop();
        }

        private void DrawRipples(DrawingContext dc, double elapsed)
        {
            for (int ring = 0; ring < 3; ring++)
            {
                double age = (elapsed - ring * RingSpacing) / RingLife;
                if (age <= 0 || age >= 1) continue;
                double spread = 1 - (1 - age) * (1 - age);
                double fade = (1 - age) * Math.Min(1, age * 10);
                dc.PushOpacity(fade * (.56 - .1 * ring));
                dc.DrawEllipse(null, Ripple, surface, 6 + 30 * spread, 1.6 + 5.5 * spread);
                dc.Pop();
            }
        }

        private static Pen MakeRipple()
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(184, 133, 186, 218)), 1.0);
            pen.Freeze();
            return pen;
        }
    }

    private readonly LunarClip gyarados = new LunarClip("0130", "RearUp", 88, 160, 2, 6, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2);
    private GyaradosVisit surfacing;
    private int untilGyarados;

    private void BeginGyarados()
    {
        bool onLeft = random.Next(2) == 0;
        Point surface = new Point(onLeft ? Number(165, 187) : Number(326, 350), Number(144, 156));
        surfacing = new GyaradosVisit(gyarados.Frames[onLeft ? 1 : 7], surface, clock);
        untilGyarados = random.Next(3, 6);
    }
}
