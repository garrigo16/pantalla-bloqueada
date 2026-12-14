using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// Autor: Miquel Garrigo
internal sealed class FarmVisitors
{
    internal const int MaximumHens = 7, MaximumPeople = 3;

    internal struct Pose
    {
        internal Point Feet;
        internal int Character, Frame;
        internal FarmDirection Facing;
        internal FarmVisitorKind Kind;
        internal bool Peck;
        internal double Opacity, Door, WindowX, WindowOpacity, Water;
    }

    private sealed class Visit
    {
        internal readonly FarmVisitRoute Route;
        internal readonly int Character;
        internal readonly double Starts;
        internal double Ends { get { return Starts + Route.Duration; } }

        internal Visit(FarmVisitRoute route, int character, double starts)
        {
            Route = route;
            Character = character;
            Starts = starts;
        }

        internal Pose GetPose(double seconds)
        {
            double walk = seconds - Starts, remaining = walk;
            foreach (var leg in Route.Legs)
            {
                if (remaining >= leg.Duration) { remaining -= leg.Duration; continue; }

                double progress = remaining / leg.Duration;
                bool peck = leg.Motion == FarmVisitMotion.Peck;
                double steps = Route.Kind == FarmVisitorKind.Neighbor ? 7.5 : Route.Kind == FarmVisitorKind.Hen ? 7 : 6;
                var pose = new Pose {
                    Feet = leg.Start + (leg.End - leg.Start) * progress,
                    Character = Character, Kind = Route.Kind, Peck = peck, Facing = leg.Facing,
                    Frame = peck ? (remaining % 1.65 < .62 ? (int)(remaining * 5) % 2 : 0) :
                        leg.Start == leg.End || leg.Motion == FarmVisitMotion.Swim ? 0 : (int)(walk * steps) % 4,
                    Opacity = 1
                };
                FinishTransition(leg, progress, remaining, ref pose);
                return pose;
            }
            return new Pose();
        }
    }

    private sealed class RouteDeck
    {
        private readonly FarmVisitRoute[] routes;
        private readonly int[] order;
        private int cursor, previous = -1, first;

        internal RouteDeck(FarmVisitRoute[] routes, int first = -1)
        {
            this.routes = routes;
            this.first = first;
            order = new int[routes.Length];
            cursor = routes.Length;
        }

        internal FarmVisitRoute Take(Random random, List<Visit> current)
        {
            if (cursor == order.Length)
            {
                for (int i = 0; i < order.Length; i++) order[i] = i;
                for (int i = order.Length - 1; i > 0; i--) Swap(i, random.Next(i + 1));
                if (first >= 0)
                {
                    Swap(0, Array.IndexOf(order, first));
                    first = -1;
                }
                else if (order[0] == previous) Swap(0, random.Next(1, order.Length));
                cursor = 0;
            }

            for (int index = cursor; index < order.Length; index++)
            {
                var route = routes[order[index]];
                if (current.Any(visit => visit.Route == route)) continue;
                Swap(cursor, index);
                previous = order[cursor++];
                return route;
            }
            return null;
        }

        private void Swap(int firstIndex, int secondIndex)
        {
            int value = order[firstIndex];
            order[firstIndex] = order[secondIndex];
            order[secondIndex] = value;
        }
    }

    private static readonly Geometry SceneClip = Frozen(new RectangleGeometry(FarmBackdrop.View));
    private static readonly Geometry DoorOpening = Frozen(Geometry.Parse("M317,234 H341 V295 L316,293 Z"));
    private static readonly Brush DoorInterior = Frozen(new LinearGradientBrush(Color.FromRgb(37, 26, 30),
        Color.FromRgb(105, 57, 34), new Point(0, .35), new Point(.8, 1)));
    private static readonly Brush Threshold = Frozen(new SolidColorBrush(Color.FromArgb(142, 223, 147, 70)));
    private static readonly Geometry WindowPanes = Frozen(Geometry.Parse(
        "M218,249 H228 V259 H215 Z M233,249 H251 V260 H233 Z M255,249 H269 L274,260 H255 Z " +
        "M215,263 H228 V277 H213 Z M233,263 H251 V277 H233 Z M255,263 H275 V267 L257,269 V277 H255 Z"));
    private static readonly Brush Shadow = Frozen(new RadialGradientBrush(Color.FromArgb(131, 41, 28, 31),
        Color.FromArgb(0, 41, 28, 31)));

    private static readonly Pen DuckWake = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(164, 178, 215)), 1.2));

    private readonly Random random;
    private readonly RouteDeck personRoutes = new RouteDeck(FarmVisitRoute.People, 3);
    private readonly RouteDeck henRoutes = new RouteDeck(FarmVisitRoute.Hens);
    private readonly RouteDeck duckRoutes = new RouteDeck(FarmVisitRoute.Ducks);
    private readonly RouteDeck petRoutes = new RouteDeck(FarmVisitRoute.Pets);
    private readonly List<Visit> people = new List<Visit>(MaximumPeople);
    private readonly List<Visit> hens = new List<Visit>(MaximumHens);
    private readonly List<Visit> ducks = new List<Visit>(2);
    private readonly List<Visit> pets = new List<Visit>(1);
    private readonly List<Pose> visible = new List<Pose>(MaximumHens + MaximumPeople + 3);
    private readonly HashSet<int> neighborsSeen = new HashSet<int>();
    private int previousPerson = -1, previousColor = -1, lastColor = -1, hensToStart;
    private double nextPerson, nextHen, nextDuck, nextPet;

    internal FarmVisitors() : this(new Random()) { }

    internal FarmVisitors(Random random)
    {
        this.random = random;
        nextHen = Delay(1.8, 3.2);
        nextPerson = Delay(5, 8);
        nextDuck = Delay(4.5, 11);
        nextPet = Delay(8, 17);
    }

    internal void GetPoses(double seconds, List<Pose> poses)
    {
        hens.RemoveAll(visit => seconds >= visit.Ends);
        people.RemoveAll(visit => seconds >= visit.Ends);
        ducks.RemoveAll(visit => seconds >= visit.Ends);
        pets.RemoveAll(visit => seconds >= visit.Ends);
        AdvanceFlock(seconds);
        AdvancePeople(seconds);
        AdvanceDucks(seconds);
        AdvancePet(seconds);

        poses.Clear();
        foreach (var visit in people) poses.Add(visit.GetPose(seconds));
        foreach (var visit in hens) poses.Add(visit.GetPose(seconds));
        foreach (var visit in ducks) poses.Add(visit.GetPose(seconds));
        foreach (var visit in pets) poses.Add(visit.GetPose(seconds));
        poses.Sort((a, b) => a.Feet.Y.CompareTo(b.Feet.Y));
    }

    private void AdvanceFlock(double seconds)
    {
        if (seconds < nextHen) return;
        if (hensToStart == 0) hensToStart = random.Next(3, MaximumHens + 1);
        var route = henRoutes.Take(random, hens);
        if (route == null) return;

        int color;
        do { color = random.Next(FarmSprites.HenColors); }
        while (color == lastColor || color == previousColor);
        previousColor = lastColor;
        lastColor = color;
        hens.Add(new Visit(route, color, seconds));

        hensToStart--;
        nextHen = hensToStart > 0 ? seconds + Delay(.95, 1.35) : hens.Max(visit => visit.Ends) + Delay(4.5, 10);
    }

    private void AdvancePeople(double seconds)
    {
        if (seconds < nextPerson || people.Count == MaximumPeople) return;
        if (people.Count == MaximumPeople - 1 && random.NextDouble() > .38)
        {
            nextPerson = seconds + Delay(5, 9);
            return;
        }

        if (neighborsSeen.Count == FarmSprites.PeopleCount) neighborsSeen.Clear();
        var available = Enumerable.Range(0, FarmSprites.PeopleCount)
            .Where(person => person != previousPerson && !neighborsSeen.Contains(person)
                && !people.Any(visit => visit.Character == person)).ToArray();
        if (available.Length == 0) return;

        var route = personRoutes.Take(random, people);
        if (route == null) return;
        int character = available[random.Next(available.Length)];
        people.Add(new Visit(route, character, seconds));
        neighborsSeen.Add(character);
        previousPerson = character;
        nextPerson = seconds + Delay(7, 14);
    }

    private void AdvanceDucks(double seconds)
    {
        if (seconds < nextDuck || ducks.Count == 2) return;
        var route = duckRoutes.Take(random, ducks);
        if (route == null) return;
        ducks.Add(new Visit(route, 0, seconds));
        nextDuck = ducks.Count == 1 && random.NextDouble() < .4
            ? seconds + Delay(6, 11)
            : ducks.Max(visit => visit.Ends) + Delay(9, 21);
    }

    private void AdvancePet(double seconds)
    {
        if (seconds < nextPet || pets.Count > 0) return;
        var visit = new Visit(petRoutes.Take(random, pets), random.Next(FarmSprites.PetCount), seconds);
        pets.Add(visit);
        nextPet = visit.Ends + Delay(7, 17);
    }

    private double Delay(double minimum, double maximum)
    {
        return minimum + (maximum - minimum) * random.NextDouble();
    }

    private static void FinishTransition(FarmVisitRoute.Leg leg, double progress, double elapsed, ref Pose pose)
    {
        switch (leg.Motion)
        {
            case FarmVisitMotion.EnterHouse:
                pose.Door = Smooth(progress / .45);
                pose.Opacity = 1 - Smooth((progress - .48) / .52);
                break;
            case FarmVisitMotion.Indoors:
                pose.Door = Math.Max(1 - Smooth(elapsed / .6), 1 - Smooth((leg.Duration - elapsed) / .6));
                pose.Opacity = 0;
                LookOut(progress, elapsed, ref pose);
                break;
            case FarmVisitMotion.LeaveHouse:
                pose.Door = 1 - Smooth((progress - .55) / .45);
                pose.Opacity = Smooth(progress / .52);
                break;
            case FarmVisitMotion.LeaveCoop:
                pose.Opacity = Smooth(progress * 2.2);
                break;
            case FarmVisitMotion.EnterCoop:
                pose.Opacity = Smooth((1 - progress) * 2.2);
                break;
            case FarmVisitMotion.EnterWater:
                pose.Water = Smooth((progress - .28) / .72);
                break;
            case FarmVisitMotion.Swim:
                pose.Water = 1;
                break;
            case FarmVisitMotion.LeaveWater:
                pose.Water = Smooth((.72 - progress) / .72);
                break;
        }
    }

    private static void LookOut(double progress, double elapsed, ref Pose pose)
    {
        if (progress < .17 || progress > .83) return;
        double approach = Smooth((progress - .17) / .21);
        double retreat = Smooth((progress - .62) / .21);
        pose.WindowX = 279 - 38 * approach + 38 * retreat;
        pose.WindowOpacity = .87 * Smooth((progress - .17) / .10) * Smooth((.83 - progress) / .10);
        pose.Facing = progress < .38 ? FarmDirection.Left : progress > .62 ? FarmDirection.Right : FarmDirection.Down;
        pose.Frame = pose.Facing == FarmDirection.Down ? 0 : (int)(elapsed * 7.5) % 4;
    }

    internal void Draw(DrawingContext dc, double seconds, FarmSprites sprites)
    {
        GetPoses(seconds, visible);
        if (visible.Count == 0) return;
        dc.PushClip(SceneClip);
        foreach (var pose in visible)
        {
            if (pose.Door > 0) DrawDoor(dc, pose.Door);
            if (pose.WindowOpacity > 0) DrawAtWindow(dc, pose, sprites);
        }
        foreach (var pose in visible)
            if (pose.Opacity > 0) DrawActor(dc, pose, sprites, seconds);
        dc.Pop();
    }

    private static void DrawDoor(DrawingContext dc, double opening)
    {
        dc.PushClip(DoorOpening);
        dc.PushTransform(new ScaleTransform(opening, 1, 316, 294));
        dc.DrawRectangle(DoorInterior, null, DoorOpening.Bounds);
        dc.DrawRectangle(Threshold, null, new Rect(316, 293, 25, 2));
        dc.Pop();
        dc.Pop();
    }

    private static void DrawAtWindow(DrawingContext dc, Pose pose, FarmSprites sprites)
    {
        var sprite = sprites.People[(int)pose.Facing, pose.Character * 4 + pose.Frame];
        dc.PushClip(WindowPanes);
        dc.PushOpacity(pose.WindowOpacity);
        const double height = 40;
        double width = Math.Round(sprite.WidthForHeight(height));
        sprite.Draw(dc, new Rect(Math.Round(pose.WindowX - width / 2), 245, width, height));
        dc.Pop();
        dc.Pop();
    }

    private static void DrawActor(DrawingContext dc, Pose pose, FarmSprites sprites, double seconds)
    {
        FarmSprite sprite;
        double size;
        switch (pose.Kind)
        {
            case FarmVisitorKind.Hen:
                sprite = sprites.Hen(pose.Character, pose.Facing, pose.Peck, pose.Frame);
                size = FarmSprites.ReferenceHenHeight;
                break;
            case FarmVisitorKind.Duck:
                sprite = sprites.Duck(pose.Facing, pose.Frame);
                size = FarmSprites.ReferenceDuckHeight;
                break;
            case FarmVisitorKind.Pet:
                sprite = sprites.Pet(pose.Character, pose.Facing, pose.Frame);
                size = pose.Character == 0 ? 30 : 37;
                break;
            default:
                sprite = sprites.People[(int)pose.Facing, pose.Character * 4 + pose.Frame];
                size = FarmSprites.ReferencePersonHeight;
                break;
        }
        double height = Math.Round(size * FarmVisitRoute.ScaleAt(pose.Feet));
        double width = Math.Round(sprite.WidthForHeight(height));
        double x = Math.Round(pose.Feet.X), y = Math.Round(pose.Feet.Y);
        bool flip = pose.Kind == FarmVisitorKind.Hen && pose.Facing == FarmDirection.Right;
        dc.PushOpacity(pose.Opacity);
        if (pose.Water < 1)
        {
            dc.PushOpacity(1 - pose.Water);
            dc.DrawEllipse(Shadow, null, new Point(x + width * .07, y - 1), width * .40, width * .14);
            dc.Pop();
        }
        if (pose.Water > 0)
        {
            DrawWake(dc, pose, seconds, width);
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, FarmBackdrop.Width, y + 1)));
        }
        if (flip) dc.PushTransform(new ScaleTransform(-1, 1, x, y));
        double depth = pose.Water * (height * .27 + Math.Sin(seconds * 6 + x * .02));
        sprite.Draw(dc, new Rect(Math.Round(x - width / 2), Math.Round(y - height + depth), width, height));
        if (flip) dc.Pop();
        if (pose.Water > 0) dc.Pop();
        dc.Pop();
    }

    private static void DrawWake(DrawingContext dc, Pose pose, double seconds, double width)
    {
        double backwards = pose.Facing == FarmDirection.Right ? -1 : pose.Facing == FarmDirection.Left ? 1 : 0;
        double vertical = pose.Facing == FarmDirection.Down ? -1 : pose.Facing == FarmDirection.Up ? 1 : 0;
        dc.PushClip(FarmBackdrop.Pond);
        for (int ring = 0; ring < 2; ring++)
        {
            double age = (seconds * .95 + ring * .5 + pose.Feet.Y * .03) % 1;
            double offset = width * (.17 + age * .44);
            var center = new Point(pose.Feet.X + backwards * offset, pose.Feet.Y + vertical * offset * .3);
            dc.PushOpacity(pose.Water * (1 - age) * .55);
            dc.DrawEllipse(null, DuckWake, center, width * (.28 + age * .7), 1.3 + age * 2.9);
            dc.Pop();
        }
        dc.Pop();
    }

    private static double Smooth(double value)
    {
        value = Math.Max(0, Math.Min(1, value));
        return value * value * (3 - 2 * value);
    }

    private static T Frozen<T>(T value) where T : Freezable
    {
        value.Freeze();
        return value;
    }
}
