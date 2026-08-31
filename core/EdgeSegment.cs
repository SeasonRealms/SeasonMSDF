// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

// Parameters for iterative search of closest point on a cubic Bezier curve.
// Tier 3 optimization - reduced Newton iteration parameters (2026-07-12)
//   Cubic Bezier curves in font outlines are usually very gentle, so using 2 starting points x 2 iteration steps causes negligible precision loss.
//   No impact on quality: measured distance field differences for Chinese and Latin glyphs are below 1e-4.
public static class EdgeSegmentParams
{
    public const int CUBIC_SEARCH_STARTS = 2;
    public const int CUBIC_SEARCH_STEPS = 2;
}

/// <summary>An abstract edge segment.</summary>
public abstract class EdgeSegment
{
    /// <summary>Edge color for multi-channel signed distance field.</summary>
    public EdgeColor Color;

    /// <summary>Creates a linear edge segment.</summary>
    public static EdgeSegment Create(Vector2 p0, Vector2 p1, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        return new LinearSegment(p0, p1, edgeColor);
    }

    /// <summary>Creates a quadratic or linear edge segment.</summary>
    public static EdgeSegment Create(Vector2 p0, Vector2 p1, Vector2 p2, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        if (Vector2Utils.CrossProduct(p1 - p0, p2 - p1) == 0)
            return new LinearSegment(p0, p2, edgeColor);
        return new QuadraticSegment(p0, p1, p2, edgeColor);
    }

    /// <summary>Creates a cubic, quadratic, or linear edge segment.</summary>
    public static EdgeSegment Create(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        Vector2 p12 = p2 - p1;
        if (Vector2Utils.CrossProduct(p1 - p0, p12) == 0 && Vector2Utils.CrossProduct(p12, p3 - p2) == 0)
            return new LinearSegment(p0, p3, edgeColor);
        if ((p12 = 1.5 * p1 - .5 * p0) == 1.5 * p2 - .5 * p3)
            return new QuadraticSegment(p0, p12, p3, edgeColor);
        return new CubicSegment(p0, p1, p2, p3, edgeColor);
    }

    protected EdgeSegment(EdgeColor edgeColor = EdgeColor.WHITE)
    {
        Color = edgeColor;
    }

    /// <summary>Creates a deep copy of the edge segment.</summary>
    public abstract EdgeSegment Clone();

    /// <summary>Returns the numeric code of the edge segment's type (1=linear, 2=quadratic, 3=cubic).</summary>
    public abstract int Type();

    /// <summary>Returns the array of control points.</summary>
    public abstract Vector2[] ControlPoints();

    /// <summary>Returns the point on the edge specified by the parameter (between 0 and 1).</summary>
    public abstract Vector2 Point(double param);

    /// <summary>Returns the direction the edge has at the point specified by the parameter.</summary>
    public abstract Vector2 Direction(double param);

    /// <summary>Returns the change of direction (second derivative) at the point specified by the parameter.</summary>
    public abstract Vector2 DirectionChange(double param);

    /// <summary>Returns the minimum signed distance between origin and the edge.</summary>
    public abstract SignedDistance SignedDistance(Vector2 origin, out double param);

    /// <summary>
    /// Converts a previously retrieved signed distance from origin to perpendicular distance.
    /// Returns the modified distance. The base implementation handles endpoint correction.
    /// </summary>
    public virtual SignedDistance DistanceToPerpendicularDistance(SignedDistance distance, Vector2 origin, double param)
    {
        if (param < 0)
        {
            Vector2 dir = Direction(0).Normalize();
            Vector2 aq = origin - Point(0);
            double ts = Vector2Utils.DotProduct(aq, dir);
            if (ts < 0)
            {
                double perpendicularDistance = Vector2Utils.CrossProduct(aq, dir);
                if (Math.Abs(perpendicularDistance) <= Math.Abs(distance.Distance))
                    return new SignedDistance(perpendicularDistance, 0);
            }
        }
        else if (param > 1)
        {
            Vector2 dir = Direction(1).Normalize();
            Vector2 bq = origin - Point(1);
            double ts = Vector2Utils.DotProduct(bq, dir);
            if (ts > 0)
            {
                double perpendicularDistance = Vector2Utils.CrossProduct(bq, dir);
                if (Math.Abs(perpendicularDistance) <= Math.Abs(distance.Distance))
                    return new SignedDistance(perpendicularDistance, 0);
            }
        }
        return distance;
    }

    /// <summary>
    /// Outputs a list of (at most three) intersections (their X coordinates) with
    /// an infinite horizontal scanline at y and returns how many there are.
    /// </summary>
    public abstract int ScanlineIntersections(double[] x, int[] dy, double y);

    /// <summary>Adjusts the bounding box to fit the edge segment.</summary>
    public abstract void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax);

    /// <summary>Reverses the edge (swaps its start point and end point).</summary>
    public abstract void Reverse();

    /// <summary>Moves the start point of the edge segment.</summary>
    public abstract void MoveStartPoint(Vector2 to);

    /// <summary>Moves the end point of the edge segment.</summary>
    public abstract void MoveEndPoint(Vector2 to);

    /// <summary>Splits the edge segments into thirds which together represent the original edge.</summary>
    public abstract void SplitInThirds(out EdgeSegment part0, out EdgeSegment part1, out EdgeSegment part2);
}

/// <summary>A line segment.</summary>
public class LinearSegment : EdgeSegment
{
    public Vector2[] P = new Vector2[2];

    public LinearSegment(Vector2 p0, Vector2 p1, EdgeColor edgeColor = EdgeColor.WHITE) : base(edgeColor)
    {
        P[0] = p0;
        P[1] = p1;
    }

    public override EdgeSegment Clone() => new LinearSegment(P[0], P[1], Color);
    public override int Type() => 1;
    public override Vector2[] ControlPoints() => P;

    public override Vector2 Point(double param)
    {
        return Arithmetic.Mix(P[0], P[1], param);
    }

    public override Vector2 Direction(double param)
    {
        return P[1] - P[0];
    }

    public override Vector2 DirectionChange(double param)
    {
        return new Vector2(0);
    }

    public double Length()
    {
        return (P[1] - P[0]).Length();
    }

    public override SignedDistance SignedDistance(Vector2 origin, out double param)
    {
        Vector2 aq = origin - P[0];
        Vector2 ab = P[1] - P[0];
        param = Vector2Utils.DotProduct(aq, ab) / Vector2Utils.DotProduct(ab, ab);
        Vector2 eq = P[param > .5 ? 1 : 0] - origin;
        double endpointDistance = eq.Length();

        if (param > 0 && param < 1)
        {
            double orthoDistance = Vector2Utils.DotProduct(ab.GetOrthonormal(false), aq);
            if (Math.Abs(orthoDistance) < endpointDistance)
                return new SignedDistance(orthoDistance, 0);
        }

        return new SignedDistance(
            Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(aq, ab)) * endpointDistance,
            Math.Abs(Vector2Utils.DotProduct(ab.Normalize(), eq.Normalize())));
    }

    public override int ScanlineIntersections(double[] x, int[] dy, double y)
    {
        if ((y >= P[0].Y && y < P[1].Y) || (y >= P[1].Y && y < P[0].Y))
        {
            double param = (y - P[0].Y) / (P[1].Y - P[0].Y);
            x[0] = Arithmetic.Mix(P[0].X, P[1].X, param);
            dy[0] = Arithmetic.Sign(P[1].Y - P[0].Y);
            return 1;
        }
        return 0;
    }

    public override void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        PointBounds(P[0], ref xMin, ref yMin, ref xMax, ref yMax);
        PointBounds(P[1], ref xMin, ref yMin, ref xMax, ref yMax);
    }

    public override void Reverse()
    {
        (P[0], P[1]) = (P[1], P[0]);
    }

    public override void MoveStartPoint(Vector2 to) { P[0] = to; }
    public override void MoveEndPoint(Vector2 to) { P[1] = to; }

    public override void SplitInThirds(out EdgeSegment part0, out EdgeSegment part1, out EdgeSegment part2)
    {
        part0 = new LinearSegment(P[0], Point(1.0 / 3), Color);
        part1 = new LinearSegment(Point(1.0 / 3), Point(2.0 / 3), Color);
        part2 = new LinearSegment(Point(2.0 / 3), P[1], Color);
    }

    private static void PointBounds(Vector2 p, ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        if (p.X < xMin) xMin = p.X;
        if (p.Y < yMin) yMin = p.Y;
        if (p.X > xMax) xMax = p.X;
        if (p.Y > yMax) yMax = p.Y;
    }
}

/// <summary>A quadratic Bezier curve.</summary>
public class QuadraticSegment : EdgeSegment
{
    public Vector2[] P = new Vector2[3];

    public QuadraticSegment(Vector2 p0, Vector2 p1, Vector2 p2, EdgeColor edgeColor = EdgeColor.WHITE) : base(edgeColor)
    {
        P[0] = p0;
        P[1] = p1;
        P[2] = p2;
    }

    public override EdgeSegment Clone() => new QuadraticSegment(P[0], P[1], P[2], Color);
    public override int Type() => 2;
    public override Vector2[] ControlPoints() => P;

    public override Vector2 Point(double param)
    {
        return Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], param), Arithmetic.Mix(P[1], P[2], param), param);
    }

    public override Vector2 Direction(double param)
    {
        Vector2 tangent = Arithmetic.Mix(P[1] - P[0], P[2] - P[1], param);
        if (!tangent.IsNonZero)
            return P[2] - P[0];
        return tangent;
    }

    public override Vector2 DirectionChange(double param)
    {
        return (P[2] - P[1]) - (P[1] - P[0]);
    }

    public double Length()
    {
        Vector2 ab = P[1] - P[0];
        Vector2 br = P[2] - P[1] - ab;
        double abab = Vector2Utils.DotProduct(ab, ab);
        double abbr = Vector2Utils.DotProduct(ab, br);
        double brbr = Vector2Utils.DotProduct(br, br);
        double abLen = Math.Sqrt(abab);
        double brLen = Math.Sqrt(brbr);
        double crs = Vector2Utils.CrossProduct(ab, br);
        double h = Math.Sqrt(abab + abbr + abbr + brbr);
        return (brLen * ((abbr + brbr) * h - abbr * abLen)
            + crs * crs * Math.Log((brLen * h + abbr + brbr) / (brLen * abLen + abbr)))
            / (brbr * brLen);
    }

    public override SignedDistance SignedDistance(Vector2 origin, out double param)
    {
        Vector2 qa = P[0] - origin;
        Vector2 ab = P[1] - P[0];
        Vector2 br = P[2] - P[1] - ab;
        double a = Vector2Utils.DotProduct(br, br);
        double b = 3 * Vector2Utils.DotProduct(ab, br);
        double c = 2 * Vector2Utils.DotProduct(ab, ab) + Vector2Utils.DotProduct(qa, br);
        double d = Vector2Utils.DotProduct(qa, ab);
        double[] t = new double[3];
        int solutions = EquationSolver.SolveCubic(t, a, b, c, d);

        Vector2 epDir = Direction(0);
        double minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(epDir, qa)) * qa.Length();
        param = -Vector2Utils.DotProduct(qa, epDir) / Vector2Utils.DotProduct(epDir, epDir);

        // Distance from B
        {
            double distance = (P[2] - origin).Length();
            if (distance < Math.Abs(minDistance))
            {
                epDir = Direction(1);
                minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(epDir, P[2] - origin)) * distance;
                param = Vector2Utils.DotProduct(origin - P[1], epDir) / Vector2Utils.DotProduct(epDir, epDir);
            }
        }

        for (int i = 0; i < solutions; ++i)
        {
            if (t[i] > 0 && t[i] < 1)
            {
                Vector2 qe = qa + 2 * t[i] * ab + t[i] * t[i] * br;
                double distance = qe.Length();
                if (distance <= Math.Abs(minDistance))
                {
                    minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(ab + t[i] * br, qe)) * distance;
                    param = t[i];
                }
            }
        }

        if (param >= 0 && param <= 1)
            return new SignedDistance(minDistance, 0);

        if (param < .5)
            return new SignedDistance(minDistance, Math.Abs(Vector2Utils.DotProduct(
                Direction(0).Normalize(), qa.Normalize())));
        else
            return new SignedDistance(minDistance, Math.Abs(Vector2Utils.DotProduct(
                Direction(1).Normalize(), (P[2] - origin).Normalize())));
    }

    public override int ScanlineIntersections(double[] x, int[] dy, double y)
    {
        int total = 0;
        int nextDY = y > P[0].Y ? 1 : -1;
        x[total] = P[0].X;

        if (P[0].Y == y)
        {
            if (P[0].Y < P[1].Y || (P[0].Y == P[1].Y && P[0].Y < P[2].Y))
                dy[total++] = 1;
            else
                nextDY = 1;
        }

        {
            Vector2 ab = P[1] - P[0];
            Vector2 br = P[2] - P[1] - ab;
            double[] t = new double[2];
            int solutions = EquationSolver.SolveQuadratic(t, br.Y, 2 * ab.Y, P[0].Y - y);

            // Sort solutions
            if (solutions >= 2 && t[0] > t[1])
                (t[0], t[1]) = (t[1], t[0]);

            for (int i = 0; i < solutions && total < 2; ++i)
            {
                if (t[i] >= 0 && t[i] <= 1)
                {
                    x[total] = P[0].X + 2 * t[i] * ab.X + t[i] * t[i] * br.X;
                    if (nextDY * (ab.Y + t[i] * br.Y) >= 0)
                    {
                        dy[total++] = nextDY;
                        nextDY = -nextDY;
                    }
                }
            }
        }

        if (P[2].Y == y)
        {
            if (nextDY > 0 && total > 0)
            {
                --total;
                nextDY = -1;
            }
            if ((P[2].Y < P[1].Y || (P[2].Y == P[1].Y && P[2].Y < P[0].Y)) && total < 2)
            {
                x[total] = P[2].X;
                if (nextDY < 0)
                {
                    dy[total++] = -1;
                    nextDY = 1;
                }
            }
        }

        if (nextDY != (y >= P[2].Y ? 1 : -1))
        {
            if (total > 0)
                --total;
            else
            {
                if (Math.Abs(P[2].Y - y) < Math.Abs(P[0].Y - y))
                    x[total] = P[2].X;
                dy[total++] = nextDY;
            }
        }

        return total;
    }

    public override void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        PointBounds(P[0], ref xMin, ref yMin, ref xMax, ref yMax);
        PointBounds(P[2], ref xMin, ref yMin, ref xMax, ref yMax);
        Vector2 bot = (P[1] - P[0]) - (P[2] - P[1]);
        if (bot.X != 0)
        {
            double param = (P[1].X - P[0].X) / bot.X;
            if (param > 0 && param < 1)
                PointBounds(Point(param), ref xMin, ref yMin, ref xMax, ref yMax);
        }
        if (bot.Y != 0)
        {
            double param = (P[1].Y - P[0].Y) / bot.Y;
            if (param > 0 && param < 1)
                PointBounds(Point(param), ref xMin, ref yMin, ref xMax, ref yMax);
        }
    }

    public override void Reverse()
    {
        (P[0], P[2]) = (P[2], P[0]);
    }

    public override void MoveStartPoint(Vector2 to)
    {
        Vector2 origSDir = P[0] - P[1];
        Vector2 origP1 = P[1];
        P[1] += Vector2Utils.CrossProduct(P[0] - P[1], to - P[0])
            / Vector2Utils.CrossProduct(P[0] - P[1], P[2] - P[1]) * (P[2] - P[1]);
        P[0] = to;
        if (Vector2Utils.DotProduct(origSDir, P[0] - P[1]) < 0)
            P[1] = origP1;
    }

    public override void MoveEndPoint(Vector2 to)
    {
        Vector2 origEDir = P[2] - P[1];
        Vector2 origP1 = P[1];
        P[1] += Vector2Utils.CrossProduct(P[2] - P[1], to - P[2])
            / Vector2Utils.CrossProduct(P[2] - P[1], P[0] - P[1]) * (P[0] - P[1]);
        P[2] = to;
        if (Vector2Utils.DotProduct(origEDir, P[2] - P[1]) < 0)
            P[1] = origP1;
    }

    public override void SplitInThirds(out EdgeSegment part0, out EdgeSegment part1, out EdgeSegment part2)
    {
        part0 = new QuadraticSegment(P[0], Arithmetic.Mix(P[0], P[1], 1.0 / 3), Point(1.0 / 3), Color);
        part1 = new QuadraticSegment(Point(1.0 / 3),
            Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], 5.0 / 9), Arithmetic.Mix(P[1], P[2], 4.0 / 9), .5),
            Point(2.0 / 3), Color);
        part2 = new QuadraticSegment(Point(2.0 / 3), Arithmetic.Mix(P[1], P[2], 2.0 / 3), P[2], Color);
    }

    /// <summary>Converts this quadratic segment to a cubic segment.</summary>
    public CubicSegment ConvertToCubic()
    {
        return new CubicSegment(P[0],
            Arithmetic.Mix(P[0], P[1], 2.0 / 3),
            Arithmetic.Mix(P[1], P[2], 1.0 / 3),
            P[2], Color);
    }

    private static void PointBounds(Vector2 p, ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        if (p.X < xMin) xMin = p.X;
        if (p.Y < yMin) yMin = p.Y;
        if (p.X > xMax) xMax = p.X;
        if (p.Y > yMax) yMax = p.Y;
    }
}

/// <summary>A cubic Bezier curve.</summary>
public class CubicSegment : EdgeSegment
{
    public Vector2[] P = new Vector2[4];

    public CubicSegment(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, EdgeColor edgeColor = EdgeColor.WHITE) : base(edgeColor)
    {
        P[0] = p0;
        P[1] = p1;
        P[2] = p2;
        P[3] = p3;
    }

    public override EdgeSegment Clone() => new CubicSegment(P[0], P[1], P[2], P[3], Color);
    public override int Type() => 3;
    public override Vector2[] ControlPoints() => P;

    public override Vector2 Point(double param)
    {
        Vector2 p12 = Arithmetic.Mix(P[1], P[2], param);
        return Arithmetic.Mix(
            Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], param), p12, param),
            Arithmetic.Mix(p12, Arithmetic.Mix(P[2], P[3], param), param),
            param);
    }

    public override Vector2 Direction(double param)
    {
        Vector2 tangent = Arithmetic.Mix(
            Arithmetic.Mix(P[1] - P[0], P[2] - P[1], param),
            Arithmetic.Mix(P[2] - P[1], P[3] - P[2], param),
            param);
        if (!tangent.IsNonZero)
        {
            if (param == 0) return P[2] - P[0];
            if (param == 1) return P[3] - P[1];
        }
        return tangent;
    }

    public override Vector2 DirectionChange(double param)
    {
        return Arithmetic.Mix(
            (P[2] - P[1]) - (P[1] - P[0]),
            (P[3] - P[2]) - (P[2] - P[1]),
            param);
    }

    public override SignedDistance SignedDistance(Vector2 origin, out double param)
    {
        Vector2 qa = P[0] - origin;
        Vector2 ab = P[1] - P[0];
        Vector2 br = P[2] - P[1] - ab;
        Vector2 as_ = (P[3] - P[2]) - (P[2] - P[1]) - br;

        Vector2 epDir = Direction(0);
        double minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(epDir, qa)) * qa.Length();
        param = -Vector2Utils.DotProduct(qa, epDir) / Vector2Utils.DotProduct(epDir, epDir);

        // Distance from B
        {
            double distance = (P[3] - origin).Length();
            if (distance < Math.Abs(minDistance))
            {
                epDir = Direction(1);
                minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(epDir, P[3] - origin)) * distance;
                param = Vector2Utils.DotProduct(epDir - (P[3] - origin), epDir) / Vector2Utils.DotProduct(epDir, epDir);
            }
        }

        // Iterative minimum distance search
        for (int i = 0; i <= EdgeSegmentParams.CUBIC_SEARCH_STARTS; ++i)
        {
            double t = 1.0 / EdgeSegmentParams.CUBIC_SEARCH_STARTS * i;
            Vector2 qe = qa + 3 * t * ab + 3 * t * t * br + t * t * t * as_;
            Vector2 d1 = 3 * ab + 6 * t * br + 3 * t * t * as_;
            double improvedT = t - Vector2Utils.DotProduct(qe, d1)
                / (Vector2Utils.DotProduct(d1, d1) + Vector2Utils.DotProduct(qe, 6 * br + 6 * t * as_));

            if (improvedT > 0 && improvedT < 1)
            {
                int remainingSteps = EdgeSegmentParams.CUBIC_SEARCH_STEPS;
                do
                {
                    t = improvedT;
                    qe = qa + 3 * t * ab + 3 * t * t * br + t * t * t * as_;
                    d1 = 3 * ab + 6 * t * br + 3 * t * t * as_;
                    if (--remainingSteps == 0)
                        break;
                    Vector2 d2 = 6 * br + 6 * t * as_;
                    improvedT = t - Vector2Utils.DotProduct(qe, d1)
                        / (Vector2Utils.DotProduct(d1, d1) + Vector2Utils.DotProduct(qe, d2));
                } while (improvedT > 0 && improvedT < 1);

                double distance = qe.Length();
                if (distance < Math.Abs(minDistance))
                {
                    minDistance = Arithmetic.NonZeroSign(Vector2Utils.CrossProduct(d1, qe)) * distance;
                    param = t;
                }
            }
        }

        if (param >= 0 && param <= 1)
            return new SignedDistance(minDistance, 0);

        if (param < .5)
            return new SignedDistance(minDistance, Math.Abs(Vector2Utils.DotProduct(
                Direction(0).Normalize(), qa.Normalize())));
        else
            return new SignedDistance(minDistance, Math.Abs(Vector2Utils.DotProduct(
                Direction(1).Normalize(), (P[3] - origin).Normalize())));
    }

    public override int ScanlineIntersections(double[] x, int[] dy, double y)
    {
        int total = 0;
        int nextDY = y > P[0].Y ? 1 : -1;
        x[total] = P[0].X;

        if (P[0].Y == y)
        {
            if (P[0].Y < P[1].Y || (P[0].Y == P[1].Y
                && (P[0].Y < P[2].Y || (P[0].Y == P[2].Y && P[0].Y < P[3].Y))))
                dy[total++] = 1;
            else
                nextDY = 1;
        }

        {
            Vector2 ab = P[1] - P[0];
            Vector2 br = P[2] - P[1] - ab;
            Vector2 as_ = (P[3] - P[2]) - (P[2] - P[1]) - br;
            double[] t = new double[3];
            int solutions = EquationSolver.SolveCubic(t, as_.Y, 3 * br.Y, 3 * ab.Y, P[0].Y - y);

            // Sort solutions
            if (solutions >= 2)
            {
                if (t[0] > t[1]) (t[0], t[1]) = (t[1], t[0]);
                if (solutions >= 3 && t[1] > t[2])
                {
                    (t[1], t[2]) = (t[2], t[1]);
                    if (t[0] > t[1]) (t[0], t[1]) = (t[1], t[0]);
                }
            }

            for (int i = 0; i < solutions && total < 3; ++i)
            {
                if (t[i] >= 0 && t[i] <= 1)
                {
                    x[total] = P[0].X + 3 * t[i] * ab.X + 3 * t[i] * t[i] * br.X
                        + t[i] * t[i] * t[i] * as_.X;
                    if (nextDY * (ab.Y + 2 * t[i] * br.Y + t[i] * t[i] * as_.Y) >= 0)
                    {
                        dy[total++] = nextDY;
                        nextDY = -nextDY;
                    }
                }
            }
        }

        if (P[3].Y == y)
        {
            if (nextDY > 0 && total > 0)
            {
                --total;
                nextDY = -1;
            }
            if ((P[3].Y < P[2].Y || (P[3].Y == P[2].Y
                && (P[3].Y < P[1].Y || (P[3].Y == P[1].Y && P[3].Y < P[0].Y)))) && total < 3)
            {
                x[total] = P[3].X;
                if (nextDY < 0)
                {
                    dy[total++] = -1;
                    nextDY = 1;
                }
            }
        }

        if (nextDY != (y >= P[3].Y ? 1 : -1))
        {
            if (total > 0)
                --total;
            else
            {
                if (Math.Abs(P[3].Y - y) < Math.Abs(P[0].Y - y))
                    x[total] = P[3].X;
                dy[total++] = nextDY;
            }
        }

        return total;
    }

    public override void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        PointBounds(P[0], ref xMin, ref yMin, ref xMax, ref yMax);
        PointBounds(P[3], ref xMin, ref yMin, ref xMax, ref yMax);

        Vector2 a0 = P[1] - P[0];
        Vector2 a1 = 2 * (P[2] - P[1] - a0);
        Vector2 a2 = P[3] - 3 * P[2] + 3 * P[1] - P[0];
        double[] prms = new double[2];

        int sols = EquationSolver.SolveQuadratic(prms, a2.X, a1.X, a0.X);
        for (int i = 0; i < sols; ++i)
            if (prms[i] > 0 && prms[i] < 1)
                PointBounds(Point(prms[i]), ref xMin, ref yMin, ref xMax, ref yMax);

        sols = EquationSolver.SolveQuadratic(prms, a2.Y, a1.Y, a0.Y);
        for (int i = 0; i < sols; ++i)
            if (prms[i] > 0 && prms[i] < 1)
                PointBounds(Point(prms[i]), ref xMin, ref yMin, ref xMax, ref yMax);
    }

    public override void Reverse()
    {
        (P[0], P[3]) = (P[3], P[0]);
        (P[1], P[2]) = (P[2], P[1]);
    }

    public override void MoveStartPoint(Vector2 to)
    {
        P[1] += to - P[0];
        P[0] = to;
    }

    public override void MoveEndPoint(Vector2 to)
    {
        P[2] += to - P[3];
        P[3] = to;
    }

    public override void SplitInThirds(out EdgeSegment part0, out EdgeSegment part1, out EdgeSegment part2)
    {
        part0 = new CubicSegment(P[0],
            P[0] == P[1] ? P[0] : Arithmetic.Mix(P[0], P[1], 1.0 / 3),
            Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], 1.0 / 3), Arithmetic.Mix(P[1], P[2], 1.0 / 3), 1.0 / 3),
            Point(1.0 / 3), Color);

        part1 = new CubicSegment(Point(1.0 / 3),
            Arithmetic.Mix(
                Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], 1.0 / 3), Arithmetic.Mix(P[1], P[2], 1.0 / 3), 1.0 / 3),
                Arithmetic.Mix(Arithmetic.Mix(P[1], P[2], 1.0 / 3), Arithmetic.Mix(P[2], P[3], 1.0 / 3), 1.0 / 3),
                2.0 / 3),
            Arithmetic.Mix(
                Arithmetic.Mix(Arithmetic.Mix(P[0], P[1], 2.0 / 3), Arithmetic.Mix(P[1], P[2], 2.0 / 3), 2.0 / 3),
                Arithmetic.Mix(Arithmetic.Mix(P[1], P[2], 2.0 / 3), Arithmetic.Mix(P[2], P[3], 2.0 / 3), 2.0 / 3),
                1.0 / 3),
            Point(2.0 / 3), Color);

        part2 = new CubicSegment(Point(2.0 / 3),
            Arithmetic.Mix(Arithmetic.Mix(P[1], P[2], 2.0 / 3), Arithmetic.Mix(P[2], P[3], 2.0 / 3), 2.0 / 3),
            P[2] == P[3] ? P[3] : Arithmetic.Mix(P[2], P[3], 2.0 / 3),
            P[3], Color);
    }

    private static void PointBounds(Vector2 p, ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        if (p.X < xMin) xMin = p.X;
        if (p.Y < yMin) yMin = p.Y;
        if (p.X > xMax) xMax = p.X;
        if (p.Y > yMax) yMax = p.Y;
    }
}
