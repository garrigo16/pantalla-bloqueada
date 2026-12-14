using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

// Autor: Miquel Garrigo
internal enum FarmDirection { Down, Right, Up, Left }
internal enum FarmVisitorKind { Neighbor, Hen, Duck, Pet }
internal enum FarmVisitMotion { Walk, Look, Peck, EnterHouse, Indoors, LeaveHouse, LeaveCoop, EnterCoop, EnterWater, Swim, LeaveWater }

internal sealed class FarmVisitRoute
{
    internal sealed class Leg
    {
        internal readonly Point Start, End;
        internal readonly double Duration;
        internal readonly FarmDirection Facing;
        internal readonly FarmVisitMotion Motion;

        internal Leg(Point start, Point end, FarmVisitorKind kind, FarmVisitMotion motion)
        {
            Start = start;
            End = end;
            Motion = motion;
            var travel = end - start;
            double pace = kind == FarmVisitorKind.Neighbor ? 18 : kind == FarmVisitorKind.Pet ? 15 : 10;
            double speed = motion == FarmVisitMotion.Swim ? 19 : 17 + pace * ScaleAt(start + travel * .5);
            Duration = travel.Length / speed;
            if (motion == FarmVisitMotion.EnterHouse || motion == FarmVisitMotion.LeaveHouse)
                Duration = Math.Max(.88, Duration);
            Facing = Math.Abs(travel.X) >= .9 * Math.Abs(travel.Y)
                ? (travel.X > 0 ? FarmDirection.Right : FarmDirection.Left)
                : (travel.Y > 0 ? FarmDirection.Down : FarmDirection.Up);
        }

        internal Leg(Point stop, FarmDirection facing, double seconds, FarmVisitMotion motion)
        {
            Start = End = stop;
            Duration = seconds;
            Facing = facing;
            Motion = motion;
        }
    }

    // The feet follow the illustration, including the painted steps, doors and fence line.
    private static readonly Point[] MainLane = {
        new Point(401, 817), new Point(469, 666), new Point(491, 632), new Point(516, 595),
        new Point(542, 555), new Point(564, 512), new Point(578, 470), new Point(566, 436),
        new Point(543, 410), new Point(521, 392), new Point(516, 375)
    };
    private static readonly Point[] CoopLane = {
        new Point(637, 306), new Point(650, 327), new Point(632, 339),
        new Point(588, 347), new Point(547, 359), new Point(516, 375)
    };
    internal static readonly FarmVisitRoute[] People = {
        new FarmVisitRoute(MainLane, MainLane.Length, FarmDirection.Up, 4.5, FarmVisitorKind.Neighbor, false,
            new Point(547, 359), new Point(588, 347), new Point(630, 338), new Point(661, 338),
            new Point(704, 342), new Point(749, 347), new Point(791, 349)),
        new FarmVisitRoute(MainLane, 7, FarmDirection.Left, 3.8, FarmVisitorKind.Neighbor, false),
        new FarmVisitRoute(MainLane, MainLane.Length, FarmDirection.Up, 3.2, FarmVisitorKind.Neighbor, false,
            new Point(547, 359), new Point(584, 349), new Point(625, 339)),
        new FarmVisitRoute(MainLane, MainLane.Length, FarmDirection.Up, 8.6, FarmVisitorKind.Neighbor, true,
            new Point(481, 372), new Point(438, 363), new Point(397, 355), new Point(367, 352),
            new Point(342, 346), new Point(341, 330), new Point(333, 313), new Point(329, 294))
    };
    internal static readonly FarmVisitRoute[] Hens = {
        HenTrail(2, FarmDirection.Right, 1.8, new Point(680, 334)), // Corral.
        HenTrail(3, FarmDirection.Left, 2.2, new Point(608, 334)), // Barriles.
        HenTrail(2, FarmDirection.Left, 2.6, new Point(691, 340), new Point(723, 343), new Point(752, 345)), // Valla.
        HenTrail(2, FarmDirection.Right, 2.4, new Point(687, 340), new Point(731, 346), new Point(761, 347), new Point(777, 352)), // Estanque.
        HenTrail(6, FarmDirection.Left, 2, new Point(481, 371), new Point(450, 365), new Point(424, 361)), // Borde norte del huerto.
        HenTrail(6, FarmDirection.Left, 1.9, new Point(481, 372), new Point(438, 363), new Point(397, 355),
            new Point(367, 352), new Point(348, 347)), // Porche.
        HenTrail(6, FarmDirection.Right, 2.3, new Point(522, 391), new Point(541, 410)), // Coles.
        HenTrail(6, FarmDirection.Left, 2.6, new Point(521, 392), new Point(543, 410), new Point(566, 436),
            new Point(579, 467)), // Girasoles.
        HenTrail(6, FarmDirection.Right, 2.8, new Point(521, 392), new Point(543, 410), new Point(566, 436),
            new Point(578, 470), new Point(568, 513)), // Calabazas, desde el camino.
        HenTrail(6, FarmDirection.Left, 2.1, new Point(521, 392), new Point(543, 410), new Point(566, 436),
            new Point(578, 470), new Point(564, 512), new Point(542, 555), new Point(528, 578)) // Camino de entrada.
    };

    internal static readonly FarmVisitRoute[] Pets = {
        new FarmVisitRoute(MainLane, 7, FarmDirection.Left, 2.4, FarmVisitorKind.Pet, false),
        new FarmVisitRoute(MainLane, MainLane.Length, FarmDirection.Up, 3.2, FarmVisitorKind.Pet, false,
            new Point(481, 372), new Point(438, 363), new Point(397, 355), new Point(362, 351)),
        new FarmVisitRoute(MainLane, MainLane.Length, FarmDirection.Right, 2.8, FarmVisitorKind.Pet, false,
            new Point(547, 359), new Point(588, 347), new Point(630, 338), new Point(670, 338),
            new Point(728, 344), new Point(754, 351))
    };

    internal static readonly FarmVisitRoute[] Ducks = {
        DuckTrail(309, new Point(1139, 309), new Point(1082, 319), new Point(1014, 328),
            new Point(945, 318), new Point(902, 306), new Point(967, 296), new Point(1041, 299), new Point(1136, 310)),
        DuckTrail(316, new Point(1138, 316), new Point(1090, 306), new Point(1045, 298),
            new Point(992, 305), new Point(1008, 324), new Point(1070, 330), new Point(1136, 318))
    };

    internal readonly Leg[] Legs;
    internal readonly double Duration;
    internal readonly FarmVisitorKind Kind;

    private FarmVisitRoute(Leg[] legs, FarmVisitorKind kind)
    {
        Kind = kind;
        Legs = legs;
        Duration = legs.Sum(leg => leg.Duration);
    }

    private FarmVisitRoute(Point[] lane, int pathLength, FarmDirection lookout, double wait, FarmVisitorKind kind, bool house,
        params Point[] turnoff) : this(RoundTrip(lane.Take(pathLength).Concat(turnoff).ToArray(), lookout, wait, kind, house), kind)
    { }

    private static Leg[] RoundTrip(Point[] points, FarmDirection lookout, double wait, FarmVisitorKind kind, bool house)
    {
        bool hen = kind == FarmVisitorKind.Hen;
        int end = points.Length - 1;
        var outward = TrailSide(points, 1, kind, house);
        var returnPath = TrailSide(points, -1, kind, house);
        var legs = new List<Leg>(points.Length * 2 - 1);
        for (int i = 1; i <= end; i++)
        {
            var motion = house && i == end ? FarmVisitMotion.EnterHouse :
                hen && i == 1 ? FarmVisitMotion.LeaveCoop : FarmVisitMotion.Walk;
            legs.Add(new Leg(outward[i - 1], outward[i], kind, motion));
        }
        legs.Add(new Leg(points[end], lookout, wait, house ? FarmVisitMotion.Indoors :
            hen ? FarmVisitMotion.Peck : FarmVisitMotion.Look));
        for (int i = end; i > 0; i--)
        {
            var motion = house && i == end ? FarmVisitMotion.LeaveHouse :
                hen && i == 1 ? FarmVisitMotion.EnterCoop : FarmVisitMotion.Walk;
            legs.Add(new Leg(returnPath[i], returnPath[i - 1], kind, motion));
        }
        return legs.ToArray();
    }

    private static FarmVisitRoute DuckTrail(double shoreY, params Point[] water)
    {
        const FarmVisitorKind kind = FarmVisitorKind.Duck;
        var outside = new Point(1210, shoreY);
        var bank = new Point(1157, shoreY);
        // The eastern bank is behind the fence and gives a clear approach to the water.
        var legs = new List<Leg>(water.Length + 3) {
            new Leg(outside, bank, kind, FarmVisitMotion.Walk),
            new Leg(bank, water[0], kind, FarmVisitMotion.EnterWater)
        };
        for (int i = 1; i < water.Length; i++)
            legs.Add(new Leg(water[i - 1], water[i], kind, FarmVisitMotion.Swim));
        legs.Add(new Leg(water[water.Length - 1], bank, kind, FarmVisitMotion.LeaveWater));
        legs.Add(new Leg(bank, outside, kind, FarmVisitMotion.Walk));
        return new FarmVisitRoute(legs.ToArray(), kind);
    }

    private static Point[] TrailSide(Point[] center, int side, FarmVisitorKind kind, bool house)
    {
        var path = (Point[])center.Clone();
        for (int i = 1; i < path.Length - 1; i++)
        {
            // Keep both directions on the narrow steps at the coop and porch.
            if ((kind == FarmVisitorKind.Hen && i == 1) || (house && center[i].X < 358)) continue;
            var tangent = center[i + 1] - center[i - 1];
            if (tangent.LengthSquared == 0) continue;
            var across = new Vector(-tangent.Y, tangent.X);
            across.Normalize();
            double width = kind == FarmVisitorKind.Neighbor ? Math.Min(13, 10 * ScaleAt(center[i])) : 6 * ScaleAt(center[i]);
            path[i] += across * (side * width);
        }
        return path;
    }

    private static FarmVisitRoute HenTrail(int pathLength, FarmDirection lookout, double pause, params Point[] turnoff)
    {
        return new FarmVisitRoute(CoopLane, pathLength, lookout, pause + 3.8, FarmVisitorKind.Hen, false, turnoff);
    }

    internal static double ScaleAt(Point feet)
    {
        // The porch and stairs are raised above their position on the meadow.
        double porchDepth = 350 - Math.Max(0, feet.X - 342) * .24;
        double groundY = Math.Max(feet.Y, porchDepth);
        double depth = Math.Max(0, Math.Min(1, (groundY - 306) / (FarmBackdrop.Height - 306)));
        // Match the door at the house and the two fence lines, with faster growth near the camera.
        double height = 43 + 34 * depth + 42 * Math.Pow(depth, 1.8);
        return height / FarmSprites.ReferencePersonHeight;
    }
}
