// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

// Threshold of the dot product of adjacent edge directions to be considered convergent.
public static class ShapeConstants
{
    public const double CORNER_DOT_EPSILON = .000001;
}

// Moves control points slightly more than necessary to account for floating-point errors
file static class ShapeInternal
{
    public const double DECONVERGE_OVERSHOOT = 1.11111111111111111;
}

/// <summary>Vector shape representation.</summary>
public class Shape
{
    public struct Bounds
    {
        public double L, B, R, T;
    }

    /// <summary>The list of contours the shape consists of.</summary>
    public List<Contour> Contours { get; } = new();

    /// <summary>
    /// Specifies whether the shape uses top-to-bottom Y coordinates.
    /// Deprecated - use GetYAxisOrientation / SetYAxisOrientation instead.
    /// </summary>
    public bool InverseYAxis { get; set; }

    public Shape()
    {
        InverseYAxis = false;
    }

    /// <summary>Adds a contour.</summary>
    public void AddContour(Contour contour)
    {
        Contours.Add(contour);
    }

    /// <summary>Adds a blank contour and returns its reference.</summary>
    public Contour AddContour()
    {
        var contour = new Contour();
        Contours.Add(contour);
        return contour;
    }

    /// <summary>Normalizes the shape geometry for distance field generation.</summary>
    public void Normalize()
    {
        foreach (var contour in Contours)
        {
            if (contour.Edges.Count == 1)
            {
                contour.Edges[0].EdgeSegment!.SplitInThirds(out var p0, out var p1, out var p2);
                contour.Edges.Clear();
                contour.Edges.Add(new EdgeHolder(p0));
                contour.Edges.Add(new EdgeHolder(p1));
                contour.Edges.Add(new EdgeHolder(p2));
            }
            else if (contour.Edges.Count > 0)
            {
                // Push apart convergent edge segments
                EdgeHolder? prevEdge = contour.Edges[^1];
                for (int i = 0; i < contour.Edges.Count; i++)
                {
                    var edge = contour.Edges[i];
                    Vector2 prevDir = prevEdge!.EdgeSegment!.Direction(1).Normalize();
                    Vector2 curDir = edge.EdgeSegment!.Direction(0).Normalize();

                    if (Vector2Utils.DotProduct(prevDir, curDir) < ShapeConstants.CORNER_DOT_EPSILON - 1)
                    {
                        double factor = ShapeInternal.DECONVERGE_OVERSHOOT
                            * Math.Sqrt(1 - (ShapeConstants.CORNER_DOT_EPSILON - 1) * (ShapeConstants.CORNER_DOT_EPSILON - 1))
                            / (ShapeConstants.CORNER_DOT_EPSILON - 1);
                        Vector2 axis = factor * (curDir - prevDir).Normalize();

                        if (ConvergentCurveOrdering.Compute(prevEdge.EdgeSegment!, edge.EdgeSegment!) < 0)
                            axis = -axis;

                        DeconvergeEdge(prevEdge, 1, axis.GetOrthogonal(true));
                        DeconvergeEdge(edge, 0, axis.GetOrthogonal(false));
                    }
                    prevEdge = edge;
                }
            }
        }
    }

    /// <summary>Performs basic checks to determine if the object represents a valid shape.</summary>
    public bool Validate()
    {
        foreach (var contour in Contours)
        {
            if (contour.Edges.Count > 0)
            {
                Vector2 corner = contour.Edges[^1].EdgeSegment!.Point(1);
                foreach (var edge in contour.Edges)
                {
                    if (edge.EdgeSegment == null)
                        return false;
                    if (edge.EdgeSegment.Point(0) != corner)
                        return false;
                    corner = edge.EdgeSegment.Point(1);
                }
            }
        }
        return true;
    }

    /// <summary>Adjusts the bounding box to fit the shape.</summary>
    public void Bound(ref double xMin, ref double yMin, ref double xMax, ref double yMax)
    {
        foreach (var contour in Contours)
            contour.Bound(ref xMin, ref yMin, ref xMax, ref yMax);
    }

    /// <summary>Adjusts the bounding box to fit the shape border's mitered corners.</summary>
    public void BoundMiters(ref double xMin, ref double yMin, ref double xMax, ref double yMax,
        double border, double miterLimit, int polarity)
    {
        foreach (var contour in Contours)
            contour.BoundMiters(ref xMin, ref yMin, ref xMax, ref yMax, border, miterLimit, polarity);
    }

    /// <summary>Computes the minimum bounding box that fits the shape, optionally with a (mitered) border.</summary>
    public Bounds GetBounds(double border = 0, double miterLimit = 0, int polarity = 0)
    {
        const double LARGE_VALUE = 1e240;
        double l = LARGE_VALUE, b = LARGE_VALUE, r = -LARGE_VALUE, t = -LARGE_VALUE;
        Bound(ref l, ref b, ref r, ref t);
        if (border > 0)
        {
            l -= border; b -= border;
            r += border; t += border;
            if (miterLimit > 0)
                BoundMiters(ref l, ref b, ref r, ref t, border, miterLimit, polarity);
        }
        return new Bounds { L = l, B = b, R = r, T = t };
    }

    /// <summary>Outputs the scanline that intersects the shape at y.</summary>
    public void Scanline(Scanline line, double y)
    {
        var intersections = new List<Scanline.Intersection>();
        double[] x = new double[3];
        int[] dy = new int[3];

        foreach (var contour in Contours)
        {
            foreach (var edge in contour.Edges)
            {
                if (edge.EdgeSegment == null) continue;
                int n = edge.EdgeSegment.ScanlineIntersections(x, dy, y);
                for (int i = 0; i < n; ++i)
                {
                    intersections.Add(new Scanline.Intersection { X = x[i], Direction = dy[i] });
                }
            }
        }
        line.SetIntersections(intersections);
    }

    /// <summary>Returns the total number of edge segments.</summary>
    public int EdgeCount()
    {
        int total = 0;
        foreach (var contour in Contours)
            total += contour.Edges.Count;
        return total;
    }

    private sealed class ScanIntersection
    {
        public double X;
        public int Direction;
        public int ContourIndex;
    }

    /// <summary>
    /// Assumes its contours are unoriented (even-odd fill rule).
    /// Attempts to orient them to conform to the non-zero winding rule.
    /// </summary>
    public void OrientContours()
    {
        double ratio = .5 * (Math.Sqrt(5) - 1); // irrational number to avoid corner intersections
        int[] orientations = new int[Contours.Count];
        var intersections = new List<ScanIntersection>();

        for (int i = 0; i < Contours.Count; ++i)
        {
            if (orientations[i] != 0 || Contours[i].Edges.Count == 0)
                continue;

            // Find a Y that crosses the contour
            double y0 = Contours[i].Edges[0].EdgeSegment!.Point(0).Y;
            double y1 = y0;
            for (int e = 0; e < Contours[i].Edges.Count && y0 == y1; ++e)
                y1 = Contours[i].Edges[e].EdgeSegment!.Point(1).Y;
            for (int e = 0; e < Contours[i].Edges.Count && y0 == y1; ++e)
                y1 = Contours[i].Edges[e].EdgeSegment!.Point(ratio).Y;
            double y = Arithmetic.Mix(y0, y1, ratio);

            // Scanline through whole shape at Y
            double[] xs = new double[3];
            int[] dys = new int[3];
            for (int j = 0; j < Contours.Count; ++j)
            {
                foreach (var edge in Contours[j].Edges)
                {
                    if (edge.EdgeSegment == null) continue;
                    int n = edge.EdgeSegment.ScanlineIntersections(xs, dys, y);
                    for (int k = 0; k < n; ++k)
                    {
                        intersections.Add(new ScanIntersection { X = xs[k], Direction = dys[k], ContourIndex = j });
                    }
                }
            }

            if (intersections.Count > 0)
            {
                intersections.Sort((a, b) => Arithmetic.Sign(a.X - b.X));
                // Disqualify multiple intersections at same X
                for (int j = 1; j < intersections.Count; ++j)
                    if (intersections[j].X == intersections[j - 1].X)
                        intersections[j].Direction = intersections[j - 1].Direction = 0;

                // Inspect scanline and deduce orientations
                for (int j = 0; j < intersections.Count; ++j)
                    if (intersections[j].Direction != 0)
                        orientations[intersections[j].ContourIndex] +=
                            2 * ((j & 1) ^ (intersections[j].Direction > 0 ? 1 : 0)) - 1;

                intersections.Clear();
            }
        }

        // Reverse contours that have the opposite orientation
        for (int i = 0; i < Contours.Count; ++i)
            if (orientations[i] < 0)
                Contours[i].Reverse();
    }

    /// <summary>Returns the orientation of the axis of the shape's Y coordinates.</summary>
    public YAxisOrientation GetYAxisOrientation()
    {
        return InverseYAxis ? YAxisDefaults.NONDEFAULT_ORIENTATION : YAxisDefaults.DEFAULT_ORIENTATION;
    }

    /// <summary>Sets the orientation of the axis of the shape's Y coordinates.</summary>
    public void SetYAxisOrientation(YAxisOrientation yAxisOrientation)
    {
        InverseYAxis = yAxisOrientation != YAxisDefaults.DEFAULT_ORIENTATION;
    }

    private static void DeconvergeEdge(EdgeHolder edgeHolder, int param, Vector2 vector)
    {
        var seg = edgeHolder.EdgeSegment;
        if (seg == null) return;

        switch (seg.Type())
        {
            case 2: // QuadraticSegment
                var quad = (QuadraticSegment)seg;
                var cubic = quad.ConvertToCubic();
                edgeHolder.EdgeSegment = cubic;
                seg = cubic;
                goto case 3;
            case 3: // CubicSegment
                var cs = (CubicSegment)seg;
                if (param == 0)
                    cs.P[1] += (cs.P[1] - cs.P[0]).Length() * vector;
                else if (param == 1)
                    cs.P[2] += (cs.P[2] - cs.P[3]).Length() * vector;
                break;
        }
    }
}
