// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace SeasonMSDF;

/// <summary>
/// Finds the distance between a point and a Shape using the specified distance metric.
/// Maintains an internal edge cache for efficient sequential queries.
/// Mirrors msdfgen's ShapeDistanceFinder template class family.
/// </summary>
public class ShapeDistanceFinder
{
    /// <summary>Specifies which distance metric to compute.</summary>
    public enum DistanceMode
    {
        TrueDistance,             // SDF – exact distance
        PerpendicularDistance,    // PSDF – perpendicular distance
        MultiDistance,            // MSDF – per-channel perpendicular distance
        MultiAndTrueDistance      // MTSDF – per-channel + alpha true distance
    }

    private readonly Shape _shape;
    private readonly EdgeCache[] _caches;
    private int _cacheIndex;

    public ShapeDistanceFinder(Shape shape)
    {
        _shape = shape;
        _caches = new EdgeCache[shape.EdgeCount()];
    }

    // --- Public entry points ---

    /// <summary>Computes the signed distance (true or perpendicular) for SDF/PSDF output.</summary>
    public double ComputeDistance(Vector2 origin, DistanceMode mode = DistanceMode.TrueDistance, bool overlapSupport = false)
    {
        _cacheIndex = 0;
        if (mode == DistanceMode.PerpendicularDistance)
            return ComputePerpendicular(origin, overlapSupport);
        return ComputeTrue(origin, overlapSupport);
    }

    /// <summary>Computes per-channel distances for MSDF output.</summary>
    public MultiDistance ComputeMultiDistance(Vector2 origin, bool overlapSupport = false)
    {
        _cacheIndex = 0;
        return ComputeMulti(origin, overlapSupport);
    }

    /// <summary>Computes per-channel distances with alpha true-distance for MTSDF output.</summary>
    public MultiAndTrueDistance ComputeMultiAndTrueDistance(Vector2 origin, bool overlapSupport = false)
    {
        _cacheIndex = 0;
        return ComputeMultiAndTrue(origin, overlapSupport);
    }

    // --- Internal implementations ---

    private double ComputeTrue(Vector2 origin, bool overlapSupport)
    {
        var combinedSelector = new TrueDistanceSelector();
        combinedSelector.Reset(origin);

        if (!overlapSupport)
        {
            IterateAllEdges(origin, ref combinedSelector);
            return combinedSelector.Distance;
        }

        // Overlapping contour support
        var perContourSelectors = new List<TrueDistanceSelector>();
        int[] windings = GetWindings();
        perContourSelectors = CreateSelectors<TrueDistanceSelector>(origin);

        IteratePerContour<TrueDistanceSelector>(origin, perContourSelectors);

        return CombineOverlappingDouble(origin, perContourSelectors, windings,
            ref combinedSelector, s => s.Distance);
    }

    private double ComputePerpendicular(Vector2 origin, bool overlapSupport)
    {
        var combinedSelector = new PerpendicularDistanceSelector();
        combinedSelector.Reset(origin);

        if (!overlapSupport)
        {
            IterateAllEdges(origin, ref combinedSelector);
            return combinedSelector.Distance;
        }

        var perContourSelectors = CreateSelectors<PerpendicularDistanceSelector>(origin);
        int[] windings = GetWindings();

        IteratePerContour<PerpendicularDistanceSelector>(origin, perContourSelectors);

        return CombineOverlappingDouble(origin, perContourSelectors, windings,
            ref combinedSelector, s => s.Distance);
    }

    private MultiDistance ComputeMulti(Vector2 origin, bool overlapSupport)
    {
        var combinedSelector = new MultiDistanceSelector();
        combinedSelector.Reset(origin);

        if (!overlapSupport)
        {
            IterateAllEdges(origin, ref combinedSelector);
            return combinedSelector.Distance;
        }

        var perContourSelectors = CreateSelectors<MultiDistanceSelector>(origin);
        int[] windings = GetWindings();

        IteratePerContour<MultiDistanceSelector>(origin, perContourSelectors);

        return CombineOverlappingMulti(origin, perContourSelectors, windings,
            ref combinedSelector, s => s.Distance);
    }

    private MultiAndTrueDistance ComputeMultiAndTrue(Vector2 origin, bool overlapSupport)
    {
        var combinedSelector = new MultiAndTrueDistanceSelector();
        combinedSelector.Reset(origin);

        if (!overlapSupport)
        {
            IterateAllEdges(origin, ref combinedSelector);
            return combinedSelector.Distance;
        }

        var perContourSelectors = CreateSelectors<MultiAndTrueDistanceSelector>(origin);
        int[] windings = GetWindings();

        IteratePerContour<MultiAndTrueDistanceSelector>(origin, perContourSelectors);

        return CombineOverlappingMultiAndTrue(origin, perContourSelectors, windings,
            ref combinedSelector, s => s.Distance);
    }

    // --- Edge iteration ---

    private void IterateAllEdges<TSelector>(Vector2 origin, ref TSelector selector)
        where TSelector : IEdgeSelectorAccessor
    {
        foreach (var contour in _shape.Contours)
        {
            if (contour.Edges.Count == 0) continue;

            int edgeCount = contour.Edges.Count;
            EdgeSegment? prevEdge = edgeCount >= 2
                ? contour.Edges[edgeCount - 2].EdgeSegment
                : contour.Edges[0].EdgeSegment;
            EdgeSegment? curEdge = contour.Edges[^1].EdgeSegment;

            for (int i = 0; i < edgeCount; i++)
            {
                EdgeSegment? nextEdge = contour.Edges[i].EdgeSegment;
                ref EdgeCache cache = ref _caches[_cacheIndex++];
                selector.AddEdge(ref cache, prevEdge, curEdge, nextEdge);
                prevEdge = curEdge;
                curEdge = nextEdge;
            }
        }
    }

    private List<TSelector> CreateSelectors<TSelector>(Vector2 origin)
        where TSelector : IEdgeSelectorAccessor, new()
    {
        var list = new List<TSelector>(_shape.Contours.Count);
        for (int i = 0; i < _shape.Contours.Count; i++)
        {
            var sel = new TSelector();
            sel.Reset(origin);
            list.Add(sel);
        }
        return list;
    }

    private void IteratePerContour<TSelector>(Vector2 origin, List<TSelector> selectors)
        where TSelector : IEdgeSelectorAccessor
    {
        int contourIdx = 0;
        foreach (var contour in _shape.Contours)
        {
            if (contour.Edges.Count == 0) { contourIdx++; continue; }

            var selector = selectors[contourIdx];
            int edgeCount = contour.Edges.Count;
            EdgeSegment? prevEdge = edgeCount >= 2
                ? contour.Edges[edgeCount - 2].EdgeSegment
                : contour.Edges[0].EdgeSegment;
            EdgeSegment? curEdge = contour.Edges[^1].EdgeSegment;

            for (int i = 0; i < edgeCount; i++)
            {
                EdgeSegment? nextEdge = contour.Edges[i].EdgeSegment;
                ref EdgeCache cache = ref _caches[_cacheIndex++];
                selector.AddEdge(ref cache, prevEdge, curEdge, nextEdge);
                prevEdge = curEdge;
                curEdge = nextEdge;
            }
            contourIdx++;
        }
    }

    private int[] GetWindings()
    {
        int[] windings = new int[_shape.Contours.Count];
        for (int i = 0; i < _shape.Contours.Count; i++)
            windings[i] = _shape.Contours[i].Winding();
        return windings;
    }

    // --- Overlap combining (double distance) ---

    private double CombineOverlappingDouble<TSelector>(Vector2 origin, List<TSelector> selectors, int[] windings,
        ref TSelector combined, Func<TSelector, double> getDist)
        where TSelector : IEdgeSelectorAccessor, new()
    {
        int n = selectors.Count;
        combined.Reset(origin);
        var inner = CreateOne<TSelector>(origin);
        var outer = CreateOne<TSelector>(origin);

        for (int i = 0; i < n; i++)
        {
            double d = getDist(selectors[i]);
            combined.Merge(selectors[i]);
            if (windings[i] > 0 && d >= 0) inner.Merge(selectors[i]);
            if (windings[i] < 0 && d <= 0) outer.Merge(selectors[i]);
        }

        double shapeDist = getDist(combined);
        double innerDist = getDist(inner);
        double outerDist = getDist(outer);

        double distance;
        int winding;

        if (innerDist >= 0 && Math.Abs(innerDist) <= Math.Abs(outerDist))
        {
            distance = innerDist;
            winding = 1;
            for (int i = 0; i < n; i++)
                if (windings[i] > 0)
                {
                    double d = getDist(selectors[i]);
                    if (Math.Abs(d) < Math.Abs(outerDist) && d > distance)
                        distance = d;
                }
        }
        else if (outerDist <= 0 && Math.Abs(outerDist) < Math.Abs(innerDist))
        {
            distance = outerDist;
            winding = -1;
            for (int i = 0; i < n; i++)
                if (windings[i] < 0)
                {
                    double d = getDist(selectors[i]);
                    if (Math.Abs(d) < Math.Abs(innerDist) && d < distance)
                        distance = d;
                }
        }
        else
            return shapeDist;

        for (int i = 0; i < n; i++)
            if (windings[i] != winding)
            {
                double d = getDist(selectors[i]);
                if (d * distance >= 0 && Math.Abs(d) < Math.Abs(distance))
                    distance = d;
            }

        return distance == shapeDist ? shapeDist : distance;
    }

    private static T CreateOne<T>(Vector2 origin) where T : IEdgeSelectorAccessor, new()
    {
        var sel = new T();
        sel.Reset(origin);
        return sel;
    }

    // --- Overlap combining (MultiDistance) ---

    private MultiDistance CombineOverlappingMulti<TSelector>(Vector2 origin, List<TSelector> selectors, int[] windings,
        ref TSelector combined, Func<TSelector, MultiDistance> getDist)
        where TSelector : IEdgeSelectorAccessor, new()
    {
        int n = selectors.Count;
        combined.Reset(origin);
        var inner = CreateOne<TSelector>(origin);
        var outer = CreateOne<TSelector>(origin);

        for (int i = 0; i < n; i++)
        {
            double d = Resolve(getDist(selectors[i]));
            combined.Merge(selectors[i]);
            if (windings[i] > 0 && d >= 0) inner.Merge(selectors[i]);
            if (windings[i] < 0 && d <= 0) outer.Merge(selectors[i]);
        }

        MultiDistance shapeDist = getDist(combined);
        MultiDistance innerDist = getDist(inner);
        MultiDistance outerDist = getDist(outer);
        double innerScalar = Resolve(innerDist);
        double outerScalar = Resolve(outerDist);

        MultiDistance distance;
        int winding;

        if (innerScalar >= 0 && Math.Abs(innerScalar) <= Math.Abs(outerScalar))
        {
            distance = innerDist;
            winding = 1;
            for (int i = 0; i < n; i++)
                if (windings[i] > 0)
                {
                    MultiDistance d = getDist(selectors[i]);
                    if (Math.Abs(Resolve(d)) < Math.Abs(outerScalar) && Resolve(d) > Resolve(distance))
                        distance = d;
                }
        }
        else if (outerScalar <= 0 && Math.Abs(outerScalar) < Math.Abs(innerScalar))
        {
            distance = outerDist;
            winding = -1;
            for (int i = 0; i < n; i++)
                if (windings[i] < 0)
                {
                    MultiDistance d = getDist(selectors[i]);
                    if (Math.Abs(Resolve(d)) < Math.Abs(innerScalar) && Resolve(d) < Resolve(distance))
                        distance = d;
                }
        }
        else
            return shapeDist;

        for (int i = 0; i < n; i++)
            if (windings[i] != winding)
            {
                MultiDistance d = getDist(selectors[i]);
                if (Resolve(d) * Resolve(distance) >= 0 && Math.Abs(Resolve(d)) < Math.Abs(Resolve(distance)))
                    distance = d;
            }

        return Resolve(distance) == Resolve(shapeDist) ? shapeDist : distance;
    }

    // --- Overlap combining (MultiAndTrueDistance) ---

    private MultiAndTrueDistance CombineOverlappingMultiAndTrue<TSelector>(Vector2 origin, List<TSelector> selectors, int[] windings,
        ref TSelector combined, Func<TSelector, MultiAndTrueDistance> getDist)
        where TSelector : IEdgeSelectorAccessor, new()
    {
        int n = selectors.Count;
        combined.Reset(origin);
        var inner = CreateOne<TSelector>(origin);
        var outer = CreateOne<TSelector>(origin);

        for (int i = 0; i < n; i++)
        {
            double d = Resolve(getDist(selectors[i]));
            combined.Merge(selectors[i]);
            if (windings[i] > 0 && d >= 0) inner.Merge(selectors[i]);
            if (windings[i] < 0 && d <= 0) outer.Merge(selectors[i]);
        }

        MultiAndTrueDistance shapeDist = getDist(combined);
        MultiAndTrueDistance innerDist = getDist(inner);
        MultiAndTrueDistance outerDist = getDist(outer);
        double innerScalar = Resolve(innerDist);
        double outerScalar = Resolve(outerDist);

        MultiAndTrueDistance distance;
        int winding;

        if (innerScalar >= 0 && Math.Abs(innerScalar) <= Math.Abs(outerScalar))
        {
            distance = innerDist;
            winding = 1;
            for (int i = 0; i < n; i++)
                if (windings[i] > 0)
                {
                    MultiAndTrueDistance d = getDist(selectors[i]);
                    if (Math.Abs(Resolve(d)) < Math.Abs(outerScalar) && Resolve(d) > Resolve(distance))
                        distance = d;
                }
        }
        else if (outerScalar <= 0 && Math.Abs(outerScalar) < Math.Abs(innerScalar))
        {
            distance = outerDist;
            winding = -1;
            for (int i = 0; i < n; i++)
                if (windings[i] < 0)
                {
                    MultiAndTrueDistance d = getDist(selectors[i]);
                    if (Math.Abs(Resolve(d)) < Math.Abs(innerScalar) && Resolve(d) < Resolve(distance))
                        distance = d;
                }
        }
        else
            return shapeDist;

        for (int i = 0; i < n; i++)
            if (windings[i] != winding)
            {
                MultiAndTrueDistance d = getDist(selectors[i]);
                if (Resolve(d) * Resolve(distance) >= 0 && Math.Abs(Resolve(d)) < Math.Abs(Resolve(distance)))
                    distance = d;
            }

        return Resolve(distance) == Resolve(shapeDist) ? shapeDist : distance;
    }

    private static double Resolve(MultiDistance d) => Arithmetic.Median(d.R, d.G, d.B);
    private static double Resolve(MultiAndTrueDistance d) => Arithmetic.Median(d.R, d.G, d.B);
}
