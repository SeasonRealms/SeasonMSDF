// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// A single closed contour of a shape.
/// Mirrors msdfgen's Contour.h / Contour.cpp.
/// </summary>
public class Contour
{
    /// <summary>The sequence of edges that make up the contour.</summary>
    public List<EdgeHolder> Edges { get; } = new();

    /// <summary>Adds an edge to the contour.</summary>
    public void AddEdge(EdgeHolder edge)
    {
        Edges.Add(edge);
    }

    /// <summary>Creates a new empty edge in the contour and returns its holder.</summary>
    public EdgeHolder AddEdge()
    {
        var holder = new EdgeHolder();
        Edges.Add(holder);
        return holder;
    }

    /// <summary>Adjusts the bounding box to fit the contour.</summary>
    public void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        foreach (var edge in Edges)
        {
            if (edge.EdgeSegment != null)
                edge.EdgeSegment.Bound(ref xMin, ref yMin, ref xMax, ref yMax);
        }
    }

    /// <summary>Adjusts the bounding box to fit the contour border's mitered corners.</summary>
    public void BoundMiters(ref double xMin, ref double yMin, ref double xMax, ref double yMax,
        double border, double miterLimit, int polarity)
    {
        if (Edges.Count == 0)
            return;

        Vector2 prevDir = Edges[^1].EdgeSegment!.Direction(1).Normalize(true);
        foreach (var edge in Edges)
        {
            var seg = edge.EdgeSegment!;
            Vector2 dir = -seg.Direction(0).Normalize(true);
            if (polarity * Vector2Utils.CrossProduct(prevDir, dir) >= 0)
            {
                double miterLen = miterLimit;
                double q = .5 * (1 - Vector2Utils.DotProduct(prevDir, dir));
                if (q > 0)
                    miterLen = Math.Min(1 / Math.Sqrt(q), miterLimit);
                Vector2 miter = seg.Point(0) + border * miterLen * (prevDir + dir).Normalize(true);
                BoundPoint(ref xMin, ref yMin, ref xMax, ref yMax, miter);
            }
            prevDir = seg.Direction(1).Normalize(true);
        }
    }

    /// <summary>Computes the winding of the contour. Returns 1 if positive, -1 if negative.</summary>
    public int Winding()
    {
        if (Edges.Count == 0)
            return 0;

        double total = 0;
        if (Edges.Count == 1)
        {
            Vector2 a = Edges[0].EdgeSegment!.Point(0);
            Vector2 b = Edges[0].EdgeSegment!.Point(1.0 / 3);
            Vector2 c = Edges[0].EdgeSegment!.Point(2.0 / 3);
            total += Shoelace(a, b);
            total += Shoelace(b, c);
            total += Shoelace(c, a);
        }
        else if (Edges.Count == 2)
        {
            Vector2 a = Edges[0].EdgeSegment!.Point(0);
            Vector2 b = Edges[0].EdgeSegment!.Point(.5);
            Vector2 c = Edges[1].EdgeSegment!.Point(0);
            Vector2 d = Edges[1].EdgeSegment!.Point(.5);
            total += Shoelace(a, b);
            total += Shoelace(b, c);
            total += Shoelace(c, d);
            total += Shoelace(d, a);
        }
        else
        {
            Vector2 prev = Edges[^1].EdgeSegment!.Point(0);
            foreach (var edge in Edges)
            {
                Vector2 cur = edge.EdgeSegment!.Point(0);
                total += Shoelace(prev, cur);
                prev = cur;
            }
        }
        return Arithmetic.Sign(total);
    }

    /// <summary>Reverses the sequence of edges on the contour.</summary>
    public void Reverse()
    {
        for (int i = Edges.Count / 2; i > 0; --i)
            EdgeHolder.Swap(Edges[i - 1], Edges[Edges.Count - i]);

        foreach (var edge in Edges)
            edge.EdgeSegment?.Reverse();
    }

    private static double Shoelace(Vector2 a, Vector2 b)
    {
        return (b.X - a.X) * (a.Y + b.Y);
    }

    private static void BoundPoint(ref double xMin, ref double yMin, ref double xMax, ref double yMax, Vector2 p)
    {
        if (p.X < xMin) xMin = p.X;
        if (p.Y < yMin) yMin = p.Y;
        if (p.X > xMax) xMax = p.X;
        if (p.Y > yMax) yMax = p.Y;
    }
}
