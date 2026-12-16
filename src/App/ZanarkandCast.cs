using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Autor: Miquel Garrigo
internal sealed class ZanarkandCast
{
    private const int CellSize = 32, RestFrame = 6, FirstGesture = 13, SideWalk = 34, FrameCount = 36, LightLevels = 5;
    private const int EquipmentSize = 80;
    private static readonly Rect EquipmentBounds = new Rect(1005, 712, 82, 82);
    private const double CampCycle = 87;
    private static readonly Brush Shadow = MakeShadow();
    private static readonly CampMember[] Camp =
    {
        new CampMember(7, 1190, 719, 2.12, true),   // Yuna
        new CampMember(8, 1370, 720, 2.19, false),  // Auron
        new CampMember(9, 1100, 778, 2.04, true),   // Rikku
        new CampMember(10, 1459, 781, 2.19, false), // Wakka
        new CampMember(11, 1376, 823, 2.46, false), // Kimahri
        new CampMember(12, 1211, 822, 2.18, true)   // Lulu
    };
    private static readonly CampCue[] CampCues =
    {
        new CampCue(5.2, 9, Gesture.Blink),
        new CampCue(10.1, 7, Gesture.Glance),
        new CampCue(15.6, 8, Gesture.Bow),
        new CampCue(21.3, 10, Gesture.Blink),
        new CampCue(27.1, 12, Gesture.Glance),
        new CampCue(31.7, 11, Gesture.Bow),
        new CampCue(37.9, 7, Gesture.Blink),
        new CampCue(43.2, 9, Gesture.Bow),
        new CampCue(49.3, 10, Gesture.Glance),
        new CampCue(55.8, 12, Gesture.Blink),
        new CampCue(62.4, 8, Gesture.Glance),
        new CampCue(68.2, 11, Gesture.Blink),
        new CampCue(74.0, 7, Gesture.Bow),
        new CampCue(80.9, 9, Gesture.Blink)
    };
    private readonly BitmapSource[] equipment = LoadEquipment();
    private readonly DrawingGroup[,] sprites = LoadSprites();
    private readonly Walker tidus = new Walker();

    internal void Draw(DrawingContext dc, double seconds)
    {
        DrawEquipment(dc, seconds);
        CampCue? cue = FindCampCue(seconds);
        tidus.Draw(dc, seconds, this, cue.HasValue);
        foreach (var member in Camp)
        {
            int frame = cue.HasValue && cue.Value.Member == member.Frame
                ? GestureFrame(member.Frame, cue.Value.Kind) : member.Frame;
            DrawSprite(dc, frame, member.Feet, member.Scale, member.Flip, seconds);
        }
    }

    private enum Gesture { Blink, Bow, Glance }

    private struct CampCue
    {
        internal readonly double StartsAt;
        internal readonly int Member;
        internal readonly Gesture Kind;

        internal CampCue(double startsAt, int member, Gesture kind)
        {
            StartsAt = startsAt;
            Member = member;
            Kind = kind;
        }
    }

    private static CampCue? FindCampCue(double seconds)
    {
        double phase = seconds % CampCycle;
        foreach (var cue in CampCues)
        {
            double elapsed = phase - cue.StartsAt;
            if (elapsed < 0) break;
            if (elapsed < GestureLength(cue.Kind)) return cue;
        }
        return null;
    }

    private static double GestureLength(Gesture kind)
    {
        switch (kind)
        {
            case Gesture.Blink: return .16;
            case Gesture.Bow: return 1.18;
            default: return .94;
        }
    }

    private static int GestureFrame(int member, Gesture kind)
    {
        return FirstGesture + (member - RestFrame) * 3 + (int)kind;
    }

    private void DrawEquipment(DrawingContext dc, double seconds)
    {
        double lighting = LightingAt(new Point(1090, 765), seconds);
        int light = (int)lighting;
        double mix = lighting - light;
        dc.DrawImage(equipment[light], EquipmentBounds);
        if (mix > 0)
        {
            dc.PushOpacity(mix);
            dc.DrawImage(equipment[light + 1], EquipmentBounds);
            dc.Pop();
        }
    }

    private static double LightingAt(Point feet, double seconds)
    {
        double dx = feet.X - 1286, dy = (feet.Y - 758) * 1.3;
        double reach = Math.Max(0, 1 - Math.Sqrt(dx * dx + dy * dy) / 235);
        double flame = 1.14 + .09 * Math.Sin(seconds * 3.7) + .04 * Math.Sin(seconds * 8.1);
        return Math.Min(1, reach * flame) * (LightLevels - 1);
    }

    private void DrawSprite(DrawingContext dc, int frame, Point feet, double scale, bool flip, double seconds)
    {
        double lighting = LightingAt(feet, seconds);
        int light = (int)lighting;
        double mix = lighting - light;

        dc.DrawEllipse(Shadow, null, feet + new Vector(0, -.5), 6.3 * scale, 2 * scale);
        dc.PushTransform(new MatrixTransform(flip ? -scale : scale, 0, 0, scale, feet.X, feet.Y));
        dc.DrawDrawing(sprites[frame, light]);
        if (mix > 0)
        {
            dc.PushOpacity(mix);
            dc.DrawDrawing(sprites[frame, light + 1]);
            dc.Pop();
        }
        dc.Pop();
    }

    private static BitmapSource[] LoadEquipment()
    {
        var source = ZanarkandBackdrop.Load("Equipo.png");
        if (source.PixelWidth != EquipmentSize || source.PixelHeight != EquipmentSize * LightLevels)
            throw new InvalidDataException("La hoja de equipo de Zanarkand tiene un tamaño inesperado.");
        var frames = new BitmapSource[LightLevels];
        for (int light = 0; light < LightLevels; light++)
        {
            var frame = new CroppedBitmap(source, new Int32Rect(0, light * EquipmentSize, EquipmentSize, EquipmentSize));
            frame.Freeze();
            frames[light] = frame;
        }
        return frames;
    }

    private static DrawingGroup[,] LoadSprites()
    {
        var sheet = ZanarkandBackdrop.Load("Reparto.png");
        if (sheet.PixelWidth != FrameCount * CellSize || sheet.PixelHeight != LightLevels * CellSize)
            throw new InvalidDataException("La hoja de personajes de Zanarkand tiene un tamaño inesperado.");
        var result = new DrawingGroup[FrameCount, LightLevels];
        for (int light = 0; light < LightLevels; light++)
        {
            for (int pose = 0; pose < FrameCount; pose++)
            {
                var frame = new CroppedBitmap(sheet, new Int32Rect(pose * CellSize, light * CellSize, CellSize, CellSize));
                frame.Freeze();
                var drawing = new DrawingGroup();
                RenderOptions.SetBitmapScalingMode(drawing, BitmapScalingMode.NearestNeighbor);
                drawing.Children.Add(new ImageDrawing(frame, new Rect(-16, -28, CellSize, CellSize)));
                drawing.Freeze();
                result[pose, light] = drawing;
            }
        }
        return result;
    }

    private static Brush MakeShadow()
    {
        var brush = new RadialGradientBrush(Color.FromArgb(150, 18, 12, 16), Colors.Transparent);
        brush.Freeze();
        return brush;
    }

    private struct CampMember
    {
        internal readonly int Frame;
        internal readonly Point Feet;
        internal readonly double Scale;
        internal readonly bool Flip;

        internal CampMember(int frame, double x, double y, double scale, bool flip)
        {
            Frame = frame;
            Feet = new Point(x, y);
            Scale = scale;
            Flip = flip;
        }
    }

    private sealed class Walker
    {
        private const double Pace = 17, LookoutPause = 10, CampPause = 18, PaceRamp = 1.6;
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
        private readonly double[] distances = new double[Route.Length];

        internal Walker()
        {
            for (int i = 1; i < Route.Length; i++)
                distances[i] = distances[i - 1] + (Route[i] - Route[i - 1]).Length;
        }

        internal void Draw(DrawingContext dc, double seconds, ZanarkandCast cast, bool anotherGesture)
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
            Vector directionOnPath = Route[leg] - Route[leg - 1];
            Point feet = Route[leg - 1] + directionOnPath * fraction;
            double scale = 1.55 + .52 * distance / length;
            int step = Footsteps[(int)(walked / 5.2) % Footsteps.Length];
            int direction = climbing || down < 0 ? 3 : 0;

            int frame = sitting ? SittingPose(down - travel, anotherGesture) : direction + step;
            bool sideView = down >= 0 && down < travel && Math.Abs(directionOnPath.X) >= .3 * Math.Abs(directionOnPath.Y);
            if (sideView) frame = SideWalk + Math.Min(step, 1);
            cast.DrawSprite(dc, frame, feet, scale, sideView && directionOnPath.X > 0, seconds);
        }

        private static int SittingPose(double elapsed, bool anotherGesture)
        {
            if (anotherGesture) return RestFrame;
            if (elapsed >= 4.4 && elapsed < 4.4 + GestureLength(Gesture.Blink))
                return GestureFrame(RestFrame, Gesture.Blink);
            if (elapsed >= 11.6 && elapsed < 11.6 + GestureLength(Gesture.Glance))
                return GestureFrame(RestFrame, Gesture.Glance);
            return RestFrame;
        }

        private static double WalkDistance(double elapsed, double travel, double length)
        {
            double seconds = Math.Max(0, Math.Min(travel, elapsed));
            if (seconds < PaceRamp) return Pace * seconds * seconds / (2 * PaceRamp);
            double remaining = travel - seconds;
            if (remaining < PaceRamp) return length - Pace * remaining * remaining / (2 * PaceRamp);
            return Pace * (seconds - PaceRamp / 2);
        }

    }
}
