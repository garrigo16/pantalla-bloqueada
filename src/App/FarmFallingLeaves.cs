using System;
using System.Windows;
using System.Windows.Media;

// Autor: Miquel Garrigo
internal static class FarmFallingLeaves
{
    private const double Interval = 5.4;
    private static readonly Geometry Silhouette = Shape("M-4,0 H-3 V-1 H-2 V-2 H1 V-3 H4 V-1 H3 V1 H1 V2 H-2 V1 H-4 Z");
    private static readonly Geometry Vein = Shape("M-3,1 L-3,0 2,-2 3,-2 1,-.5 Z");
    private static readonly Brush Glint = Tint(116, 255, 201, 111);
    private static readonly Brush[] Colors = {
        Tint(255, 223, 125, 53), Tint(255, 191, 82, 44), Tint(255, 235, 155, 66), Tint(255, 198, 108, 48)
    };

    private sealed class Branch
    {
        internal readonly Point Origin;
        internal readonly double Ground, Scale;

        internal Branch(double x, double y, double ground, double scale)
        {
            Origin = new Point(x, y);
            Ground = ground;
            Scale = scale;
        }
    }

    private static readonly Branch[] Branches = {
        new Branch(148, 112, 320, 1.12), new Branch(214, 75, 339, 1.17),
        new Branch(488, 212, 267, .73), new Branch(550, 210, 268, .62),
        new Branch(635, 225, 253, .57), new Branch(747, 218, 278, .71),
        new Branch(876, 225, 258, .58), new Branch(1054, 223, 274, .69)
    };

    private sealed class Drop
    {
        internal Branch Branch;
        internal Brush Color;
        internal double Delay, Duration, Drift, Flutter;
    }

    private static readonly Drop[] Drops = MakeDrops();

    private static Drop[] MakeDrops()
    {
        var random = new Random(8243);
        var drops = new Drop[48];
        int previous = 0;
        for (int i = 0; i < drops.Length; i++)
        {
            int index = i == 0 ? 0 : (previous + random.Next(1, Branches.Length)) % Branches.Length;
            var branch = Branches[index];
            drops[i] = new Drop {
                Branch = branch, Color = Colors[random.Next(Colors.Length)],
                Delay = i == 0 ? .45 : .2 + random.NextDouble() * 1.45,
                Duration = 3.5 + 2.2 * branch.Scale + random.NextDouble() * .75,
                Drift = -15 + random.NextDouble() * 53,
                Flutter = random.NextDouble() * 2 * Math.PI
            };
            previous = index;
        }
        return drops;
    }

    internal static void Draw(DrawingContext dc, double seconds, double breeze)
    {
        int latest = (int)(seconds / Interval);
        for (int slot = Math.Max(0, latest - 1); slot <= latest; slot++)
        {
            var drop = Drops[slot % Drops.Length];
            double age = seconds - slot * Interval - drop.Delay;
            if (age <= 0 || age >= drop.Duration) continue;

            var branch = drop.Branch;
            double fall = age / drop.Duration;
            double wave = Math.Sin(age * 2.65 + drop.Flutter);
            double sway = 8.5 * branch.Scale * (wave - Math.Sin(drop.Flutter));
            double x = branch.Origin.X + fall * (drop.Drift + 18 * breeze) + sway;
            double y = branch.Origin.Y + (branch.Ground - branch.Origin.Y) * fall;
            double turn = Math.Sin(age * 5 + drop.Flutter);

            var pose = Matrix.Identity;
            pose.Scale(branch.Scale * (.44 + .56 * Math.Abs(turn)), branch.Scale);
            pose.Rotate(38 * turn + 16 * breeze);
            pose.Translate(Math.Round(x), Math.Round(y));
            dc.PushTransform(new MatrixTransform(pose));
            dc.PushOpacity(.92 * Math.Min(1, age / .3) * Math.Min(1, (drop.Duration - age) / .75));
            dc.DrawGeometry(drop.Color, null, Silhouette);
            dc.DrawGeometry(Glint, null, Vein);
            dc.Pop();
            dc.Pop();
        }
    }

    private static Geometry Shape(string path)
    {
        var geometry = Geometry.Parse(path);
        geometry.Freeze();
        return geometry;
    }

    private static Brush Tint(byte alpha, byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze();
        return brush;
    }
}
