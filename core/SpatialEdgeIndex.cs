// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

// ═══════════════════════════════════════════════════════════════
// Performance Optimization Tier 3 - Spatial Bucket Index (2026-07-12)
//   Assign each edge to uniform grid cells based on its bounding box.
//   During queries, only check edges in cells near the query point, greatly reducing unnecessary distance calculations.
//   No impact on quality (the spatial index only performs early culling and does not affect distance precision).
// ═══════════════════════════════════════════════════════════════

namespace Season.MSDF;

/// <summary>
/// Spatial hash grid index that assigns edges in the Shape to uniform grid cells.
/// Used to quickly cull distant edges during per-pixel SDF distance evaluation.
/// Built for each GenerateMTSDF call, with an O(E) cost that is far smaller than the saved O(W*H*E) work.
/// </summary>
public class SpatialEdgeIndex
{
    /// <summary>Flattened edge reference: (contourIndex, edgeIndex).</summary>
    public readonly struct EdgeRef
    {
        public readonly int ContourIndex;
        public readonly int EdgeIndex;
        public EdgeRef(int contourIndex, int edgeIndex) { ContourIndex = contourIndex; EdgeIndex = edgeIndex; }
    }

    private readonly double _cellSize;
    private readonly double _invCellSize;
    private readonly Dictionary<ulong, List<int>> _grid;
    private readonly EdgeRef[] _flatEdges;

    /// <param name="shape">The already-colored Shape.</param>
    /// <param name="cellSize">Grid cell size in EM units. Recommended range: 0.05 to 0.15, inversely proportional to glyphScale.</param>
    public SpatialEdgeIndex(Shape shape, double cellSize = 0.1)
    {
        _cellSize = cellSize;
        _invCellSize = 1.0 / cellSize;
        _grid = new Dictionary<ulong, List<int>>();

        // First count the edges and collect all of them.
        int totalEdges = shape.EdgeCount();
        _flatEdges = new EdgeRef[totalEdges];

        int flatIdx = 0;
        for (int ci = 0; ci < shape.Contours.Count; ci++)
        {
            var contour = shape.Contours[ci];
            for (int ei = 0; ei < contour.Edges.Count; ei++)
            {
                _flatEdges[flatIdx] = new EdgeRef(ci, ei);
                var seg = contour.Edges[ei].EdgeSegment;
                if (seg == null) { flatIdx++; continue; }

                double xMin = double.MaxValue, yMin = double.MaxValue;
                double xMax = double.MinValue, yMax = double.MinValue;
                seg.Bound(ref xMin, ref yMin, ref xMax, ref yMax);

                int cx0 = (int)Math.Floor(xMin * _invCellSize);
                int cy0 = (int)Math.Floor(yMin * _invCellSize);
                int cx1 = (int)Math.Floor(xMax * _invCellSize);
                int cy1 = (int)Math.Floor(yMax * _invCellSize);

                for (int cy = cy0; cy <= cy1; cy++)
                    for (int cx = cx0; cx <= cx1; cx++)
                    {
                        ulong key = HashCell(cx, cy);
                        if (!_grid.TryGetValue(key, out var list))
                            _grid[key] = list = new List<int>();
                        list.Add(flatIdx);
                    }

                flatIdx++;
            }
        }
    }

    /// <summary>
    /// Gets the candidate edge list within the given radius around the query point.
    /// Returns EdgeRef entries that can be accessed directly through shape.Contours[ref.ContourIndex].Edges[ref.EdgeIndex].
    /// </summary>
    public void QueryEdges(Vector2 point, double radius, List<EdgeRef> results)
    {
        results.Clear();
        int cx0 = (int)Math.Floor((point.X - radius) * _invCellSize);
        int cy0 = (int)Math.Floor((point.Y - radius) * _invCellSize);
        int cx1 = (int)Math.Floor((point.X + radius) * _invCellSize);
        int cy1 = (int)Math.Floor((point.Y + radius) * _invCellSize);

        var seen = new HashSet<int>();
        for (int cy = cy0; cy <= cy1; cy++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                if (_grid.TryGetValue(HashCell(cx, cy), out var list))
                {
                    foreach (int idx in list)
                    {
                        if (seen.Add(idx))
                            results.Add(_flatEdges[idx]);
                    }
                }
            }
    }

    /// <summary>Gets the grid cell range covered by the query point's bounding box.</summary>
    public void GetCellRange(Vector2 point, double radius,
        out int cx0, out int cy0, out int cx1, out int cy1)
    {
        cx0 = (int)Math.Floor((point.X - radius) * _invCellSize);
        cy0 = (int)Math.Floor((point.Y - radius) * _invCellSize);
        cx1 = (int)Math.Floor((point.X + radius) * _invCellSize);
        cy1 = (int)Math.Floor((point.Y + radius) * _invCellSize);
    }

    private static ulong HashCell(int x, int y)
    {
        unchecked { return ((ulong)(uint)x << 32) | (uint)y; }
    }
}
