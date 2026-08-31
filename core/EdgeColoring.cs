// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

// Precision for edge length estimation.
file static class EdgeColoringParams
{
    public const int EDGE_LENGTH_PRECISION = 4;
    public const int EDGE_DISTANCE_PRECISION = 16;
    public const int MAX_RECOLOR_STEPS = 16;
}

/// <summary>
/// Edge coloring algorithms for multi-channel signed distance fields.
/// Assigns colors (RED/GREEN/BLUE) to edges so that nearby edges
/// have different colors, enabling high-quality corner reconstruction.
/// </summary>
public static class EdgeColoring
{
    private static readonly EdgeColor[] Colors3 = { EdgeColor.CYAN, EdgeColor.MAGENTA, EdgeColor.YELLOW };

    // --- Helpers ---

    private static int SymmetricalTrichotomy(int position, int n)
    {
        return (int)(3 + 2.875 * position / (n - 1) - 1.4375 + .5) - 3;
    }

    private static bool IsCorner(Vector2 aDir, Vector2 bDir, double crossThreshold)
    {
        return Vector2Utils.DotProduct(aDir, bDir) <= 0
            || Math.Abs(Vector2Utils.CrossProduct(aDir, bDir)) > crossThreshold;
    }

    private static double EstimateEdgeLength(EdgeSegment edge)
    {
        double len = 0;
        Vector2 prev = edge.Point(0);
        for (int i = 1; i <= EdgeColoringParams.EDGE_LENGTH_PRECISION; ++i)
        {
            Vector2 cur = edge.Point(1.0 / EdgeColoringParams.EDGE_LENGTH_PRECISION * i);
            len += (cur - prev).Length();
            prev = cur;
        }
        return len;
    }

    private static void SwitchColor(ref EdgeColor color, ref ulong seed)
    {
        int shifted = (int)color << (1 + (int)(seed & 1));
        seed >>= 1;
        color = (EdgeColor)((shifted | shifted >> 3) & (int)EdgeColor.WHITE);
    }

    private static void SwitchColor(ref EdgeColor color, ref ulong seed, EdgeColor banned)
    {
        EdgeColor combined = color & banned;
        if (combined == EdgeColor.RED || combined == EdgeColor.GREEN || combined == EdgeColor.BLUE)
            color = EdgeColor.WHITE ^ combined;
        else
            SwitchColor(ref color, ref seed);
    }

    // --- Simple edge coloring ---

    /// <summary>
    /// Assigns colors to edges using the simple coloring strategy.
    /// angleThreshold specifies the maximum angle (in radians) to be considered a corner.
    /// </summary>
    public static void EdgeColoringSimple(Shape shape, double angleThreshold, ulong seed = 0)
    {
        double crossThreshold = Math.Sin(angleThreshold);
        EdgeColor color = InitColor(ref seed);

        var corners = new List<int>();

        foreach (var contour in shape.Contours)
        {
            if (contour.Edges.Count == 0) continue;

            // Identify corners
            corners.Clear();
            Vector2 prevDirection = contour.Edges[^1].EdgeSegment!.Direction(1);
            int index = 0;
            foreach (var edge in contour.Edges)
            {
                if (IsCorner(prevDirection.Normalize(), edge.EdgeSegment!.Direction(0).Normalize(), crossThreshold))
                    corners.Add(index);
                prevDirection = edge.EdgeSegment!.Direction(1);
                index++;
            }

            // Smooth contour
            if (corners.Count == 0)
            {
                SwitchColor(ref color, ref seed);
                foreach (var edge in contour.Edges)
                    edge.EdgeSegment!.Color = color;
            }
            // "Teardrop" case
            else if (corners.Count == 1)
            {
                EdgeColor[] colors = new EdgeColor[3];
                SwitchColor(ref color, ref seed);
                colors[0] = color;
                colors[1] = EdgeColor.WHITE;
                SwitchColor(ref color, ref seed);
                colors[2] = color;
                int corner = corners[0];
                if (contour.Edges.Count >= 3)
                {
                    int m = contour.Edges.Count;
                    for (int i = 0; i < m; ++i)
                        contour.Edges[(corner + i) % m].EdgeSegment!.Color = colors[1 + SymmetricalTrichotomy(i, m)];
                }
                else if (contour.Edges.Count >= 1)
                {
                    EdgeSegment?[] parts = new EdgeSegment?[7];
                    contour.Edges[0].EdgeSegment!.SplitInThirds(
                        out parts[0 + 3 * corner]!,
                        out parts[1 + 3 * corner]!,
                        out parts[2 + 3 * corner]!);
                    if (contour.Edges.Count >= 2)
                    {
                        contour.Edges[1].EdgeSegment!.SplitInThirds(
                            out parts[3 - 3 * corner]!,
                            out parts[4 - 3 * corner]!,
                            out parts[5 - 3 * corner]!);
                        parts[0]!.Color = parts[1]!.Color = colors[0];
                        parts[2]!.Color = parts[3]!.Color = colors[1];
                        parts[4]!.Color = parts[5]!.Color = colors[2];
                    }
                    else
                    {
                        parts[0]!.Color = colors[0];
                        parts[1]!.Color = colors[1];
                        parts[2]!.Color = colors[2];
                    }
                    contour.Edges.Clear();
                    for (int i = 0; parts[i] != null; ++i)
                        contour.Edges.Add(new EdgeHolder(parts[i]!));
                }
            }
            // Multiple corners
            else
            {
                int cornerCount = corners.Count;
                int spline = 0;
                int start = corners[0];
                int m = contour.Edges.Count;
                SwitchColor(ref color, ref seed);
                EdgeColor initialColor = color;
                for (int i = 0; i < m; ++i)
                {
                    int idx = (start + i) % m;
                    if (spline + 1 < cornerCount && corners[spline + 1] == idx)
                    {
                        ++spline;
                        SwitchColor(ref color, ref seed,
                            (EdgeColor)((spline == cornerCount - 1 ? 1 : 0) * (int)initialColor));
                    }
                    contour.Edges[idx].EdgeSegment!.Color = color;
                }
            }
        }
    }

    // --- Ink trap edge coloring ---

    private struct InkTrapCorner
    {
        public int Index;
        public double PrevEdgeLengthEstimate;
        public bool Minor;
        public EdgeColor Color;
    }

    /// <summary>
    /// The "ink trap" coloring strategy is designed for better results with typefaces
    /// that use ink traps as a design feature.
    /// </summary>
    public static void EdgeColoringInkTrap(Shape shape, double angleThreshold, ulong seed = 0)
    {
        double crossThreshold = Math.Sin(angleThreshold);
        EdgeColor color = InitColor(ref seed);
        var corners = new List<InkTrapCorner>();

        foreach (var contour in shape.Contours)
        {
            if (contour.Edges.Count == 0) continue;

            double splineLength = 0;
            // Identify corners
            corners.Clear();
            Vector2 prevDirection = contour.Edges[^1].EdgeSegment!.Direction(1);
            int index = 0;
            foreach (var edge in contour.Edges)
            {
                if (IsCorner(prevDirection.Normalize(), edge.EdgeSegment!.Direction(0).Normalize(), crossThreshold))
                {
                    corners.Add(new InkTrapCorner { Index = index, PrevEdgeLengthEstimate = splineLength });
                    splineLength = 0;
                }
                splineLength += EstimateEdgeLength(edge.EdgeSegment!);
                prevDirection = edge.EdgeSegment!.Direction(1);
                index++;
            }

            // Smooth contour
            if (corners.Count == 0)
            {
                SwitchColor(ref color, ref seed);
                foreach (var edge in contour.Edges)
                    edge.EdgeSegment!.Color = color;
            }
            // "Teardrop" case
            else if (corners.Count == 1)
            {
                EdgeColor[] colors = new EdgeColor[3];
                SwitchColor(ref color, ref seed);
                colors[0] = color;
                colors[1] = EdgeColor.WHITE;
                SwitchColor(ref color, ref seed);
                colors[2] = color;
                int corner = corners[0].Index;
                if (contour.Edges.Count >= 3)
                {
                    int m = contour.Edges.Count;
                    for (int i = 0; i < m; ++i)
                        contour.Edges[(corner + i) % m].EdgeSegment!.Color = colors[1 + SymmetricalTrichotomy(i, m)];
                }
                else if (contour.Edges.Count >= 1)
                {
                    EdgeSegment?[] parts = new EdgeSegment?[7];
                    contour.Edges[0].EdgeSegment!.SplitInThirds(
                        out parts[0 + 3 * corner]!,
                        out parts[1 + 3 * corner]!,
                        out parts[2 + 3 * corner]!);
                    if (contour.Edges.Count >= 2)
                    {
                        contour.Edges[1].EdgeSegment!.SplitInThirds(
                            out parts[3 - 3 * corner]!,
                            out parts[4 - 3 * corner]!,
                            out parts[5 - 3 * corner]!);
                        parts[0]!.Color = parts[1]!.Color = colors[0];
                        parts[2]!.Color = parts[3]!.Color = colors[1];
                        parts[4]!.Color = parts[5]!.Color = colors[2];
                    }
                    else
                    {
                        parts[0]!.Color = colors[0];
                        parts[1]!.Color = colors[1];
                        parts[2]!.Color = colors[2];
                    }
                    contour.Edges.Clear();
                    for (int i = 0; parts[i] != null; ++i)
                        contour.Edges.Add(new EdgeHolder(parts[i]!));
                }
            }
            // Multiple corners
            else
            {
                int cornerCount = corners.Count;
                int majorCornerCount = cornerCount;
                if (cornerCount > 3)
                {
                    var first = corners[0];
                    first.PrevEdgeLengthEstimate += splineLength;
                    corners[0] = first;
                    for (int i = 0; i < cornerCount; ++i)
                    {
                        if (corners[i].PrevEdgeLengthEstimate > corners[(i + 1) % cornerCount].PrevEdgeLengthEstimate &&
                            corners[(i + 1) % cornerCount].PrevEdgeLengthEstimate < corners[(i + 2) % cornerCount].PrevEdgeLengthEstimate)
                        {
                            var c = corners[i];
                            c.Minor = true;
                            corners[i] = c;
                            --majorCornerCount;
                        }
                    }
                }
                EdgeColor initialColor = 0;
                for (int i = 0; i < cornerCount; ++i)
                {
                    if (!corners[i].Minor)
                    {
                        --majorCornerCount;
                        SwitchColor(ref color, ref seed,
                            (EdgeColor)((majorCornerCount == 0 ? 1 : 0) * (int)initialColor));
                        var c = corners[i];
                        c.Color = color;
                        corners[i] = c;
                        if (initialColor == 0)
                            initialColor = color;
                    }
                }
                for (int i = 0; i < cornerCount; ++i)
                {
                    if (corners[i].Minor)
                    {
                        EdgeColor nextColor = corners[(i + 1) % cornerCount].Color;
                        var c = corners[i];
                        c.Color = EdgeColor.WHITE ^ (color & nextColor);
                        corners[i] = c;
                    }
                    else
                    {
                        color = corners[i].Color;
                    }
                }
                int spline = 0;
                int start = corners[0].Index;
                color = corners[0].Color;
                int m = contour.Edges.Count;
                for (int i = 0; i < m; ++i)
                {
                    int idx = (start + i) % m;
                    if (spline + 1 < cornerCount && corners[spline + 1].Index == idx)
                        color = corners[++spline].Color;
                    contour.Edges[idx].EdgeSegment!.Color = color;
                }
            }
        }
    }

    // --- Edge coloring by distance ---

    private static double EdgeToEdgeDistance(EdgeSegment a, EdgeSegment b, int precision)
    {
        if (a.Point(0) == b.Point(0) || a.Point(0) == b.Point(1) ||
            a.Point(1) == b.Point(0) || a.Point(1) == b.Point(1))
            return 0;

        double iFac = 1.0 / precision;
        double minDistance = (b.Point(0) - a.Point(0)).Length();
        for (int i = 0; i <= precision; ++i)
        {
            double t = iFac * i;
            double d = Math.Abs(a.SignedDistance(b.Point(t), out _).Distance);
            minDistance = Math.Min(minDistance, d);
        }
        for (int i = 0; i <= precision; ++i)
        {
            double t = iFac * i;
            double d = Math.Abs(b.SignedDistance(a.Point(t), out _).Distance);
            minDistance = Math.Min(minDistance, d);
        }
        return minDistance;
    }

    private static double SplineToSplineDistance(EdgeSegment[] edgeSegments,
        int aStart, int aEnd, int bStart, int bEnd, int precision)
    {
        double minDistance = double.MaxValue;
        for (int ai = aStart; ai < aEnd; ++ai)
            for (int bi = bStart; bi < bEnd && minDistance > 0; ++bi)
            {
                double d = EdgeToEdgeDistance(edgeSegments[ai], edgeSegments[bi], precision);
                minDistance = Math.Min(minDistance, d);
            }
        return minDistance;
    }

    private static void ColorSecondDegreeGraph(int[] coloring, int[][] edgeMatrix, int vertexCount, ref ulong seed)
    {
        for (int i = 0; i < vertexCount; ++i)
        {
            int possibleColors = 7;
            for (int j = 0; j < i; ++j)
            {
                if (edgeMatrix[i][j] != 0)
                    possibleColors &= ~(1 << coloring[j]);
            }
            int color = 0;
            switch (possibleColors)
            {
                case 1: color = 0; break;
                case 2: color = 1; break;
                case 3: color = (int)(seed & 1); seed >>= 1; break;
                case 4: color = 2; break;
                case 5: color = (int)((seed & 1) == 0 ? 2 : 0); seed >>= 1; break;
                case 6: color = (int)(seed & 1) + 1; seed >>= 1; break;
                case 7: color = (int)((int)(seed % 3) + i) % 3; seed /= 3; break;
            }
            coloring[i] = color;
        }
    }

    private static int VertexPossibleColors(int[] coloring, int[] edgeVector, int vertexCount)
    {
        int usedColors = 0;
        for (int i = 0; i < vertexCount; ++i)
            if (edgeVector[i] != 0)
                usedColors |= 1 << coloring[i];
        return 7 & ~usedColors;
    }

    private static void UncolorSameNeighbors(Queue<int> uncolored, int[] coloring,
        int[][] edgeMatrix, int vertex, int vertexCount)
    {
        for (int i = vertex + 1; i < vertexCount; ++i)
        {
            if (edgeMatrix[vertex][i] != 0 && coloring[i] == coloring[vertex])
            {
                coloring[i] = -1;
                uncolored.Enqueue(i);
            }
        }
        for (int i = 0; i < vertex; ++i)
        {
            if (edgeMatrix[vertex][i] != 0 && coloring[i] == coloring[vertex])
            {
                coloring[i] = -1;
                uncolored.Enqueue(i);
            }
        }
    }

    private static readonly int[] FirstPossibleColor = { -1, 0, 1, 0, 2, 2, 1, 0 };

    private static bool TryAddEdge(int[] coloring, int[][] edgeMatrix, int vertexCount,
        int vertexA, int vertexB, int[] coloringBuffer)
    {
        edgeMatrix[vertexA][vertexB] = 1;
        edgeMatrix[vertexB][vertexA] = 1;
        if (coloring[vertexA] != coloring[vertexB])
            return true;

        int bPossibleColors = VertexPossibleColors(coloring, edgeMatrix[vertexB], vertexCount);
        if (bPossibleColors != 0)
        {
            coloring[vertexB] = FirstPossibleColor[bPossibleColors];
            return true;
        }

        Array.Copy(coloring, coloringBuffer, vertexCount);
        var uncolored = new Queue<int>();
        {
            int[] cbuf = coloringBuffer;
            cbuf[vertexB] = FirstPossibleColor[7 & ~(1 << coloring[vertexA])];
            UncolorSameNeighbors(uncolored, cbuf, edgeMatrix, vertexB, vertexCount);
            int step = 0;
            while (uncolored.Count > 0 && step < EdgeColoringParams.MAX_RECOLOR_STEPS)
            {
                int i = uncolored.Dequeue();
                int possibleColors = VertexPossibleColors(cbuf, edgeMatrix[i], vertexCount);
                if (possibleColors != 0)
                {
                    cbuf[i] = FirstPossibleColor[possibleColors];
                    continue;
                }
                do
                {
                    cbuf[i] = step++ % 3;
                } while (edgeMatrix[i][vertexA] != 0 && cbuf[i] == cbuf[vertexA]);
                UncolorSameNeighbors(uncolored, cbuf, edgeMatrix, i, vertexCount);
            }
        }
        if (uncolored.Count > 0)
        {
            edgeMatrix[vertexA][vertexB] = 0;
            edgeMatrix[vertexB][vertexA] = 0;
            return false;
        }
        Array.Copy(coloringBuffer, coloring, vertexCount);
        return true;
    }

    /// <summary>
    /// Coloring by distance uses different colors for edges that are close together.
    /// This is theoretically the best strategy but is much slower than the others.
    /// </summary>
    public static void EdgeColoringByDistance(Shape shape, double angleThreshold, ulong seed = 0)
    {
        double crossThreshold = Math.Sin(angleThreshold);
        var edgeSegments = new List<EdgeSegment>();
        var splineStarts = new List<int>();
        var corners = new List<int>();

        foreach (var contour in shape.Contours)
        {
            if (contour.Edges.Count == 0) continue;

            // Identify corners
            corners.Clear();
            Vector2 prevDirection = contour.Edges[^1].EdgeSegment!.Direction(1);
            int index = 0;
            foreach (var edge in contour.Edges)
            {
                if (IsCorner(prevDirection.Normalize(), edge.EdgeSegment!.Direction(0).Normalize(), crossThreshold))
                    corners.Add(index);
                prevDirection = edge.EdgeSegment!.Direction(1);
                index++;
            }

            splineStarts.Add(edgeSegments.Count);
            // Smooth contour
            if (corners.Count == 0)
            {
                foreach (var edge in contour.Edges)
                    edgeSegments.Add(edge.EdgeSegment!);
            }
            // "Teardrop" case
            else if (corners.Count == 1)
            {
                int corner = corners[0];
                if (contour.Edges.Count >= 3)
                {
                    int m = contour.Edges.Count;
                    for (int i = 0; i < m; ++i)
                    {
                        if (i == m / 2)
                            splineStarts.Add(edgeSegments.Count);
                        if (SymmetricalTrichotomy(i, m) != 0)
                            edgeSegments.Add(contour.Edges[(corner + i) % m].EdgeSegment!);
                        else
                            contour.Edges[(corner + i) % m].EdgeSegment!.Color = EdgeColor.WHITE;
                    }
                }
                else if (contour.Edges.Count >= 1)
                {
                    EdgeSegment?[] parts = new EdgeSegment?[7];
                    contour.Edges[0].EdgeSegment!.SplitInThirds(
                        out parts[0 + 3 * corner]!,
                        out parts[1 + 3 * corner]!,
                        out parts[2 + 3 * corner]!);
                    if (contour.Edges.Count >= 2)
                    {
                        contour.Edges[1].EdgeSegment!.SplitInThirds(
                            out parts[3 - 3 * corner]!,
                            out parts[4 - 3 * corner]!,
                            out parts[5 - 3 * corner]!);
                        edgeSegments.Add(parts[0]!);
                        edgeSegments.Add(parts[1]!);
                        parts[2]!.Color = parts[3]!.Color = EdgeColor.WHITE;
                        splineStarts.Add(edgeSegments.Count);
                        edgeSegments.Add(parts[4]!);
                        edgeSegments.Add(parts[5]!);
                    }
                    else
                    {
                        edgeSegments.Add(parts[0]!);
                        parts[1]!.Color = EdgeColor.WHITE;
                        splineStarts.Add(edgeSegments.Count);
                        edgeSegments.Add(parts[2]!);
                    }
                    contour.Edges.Clear();
                    for (int i = 0; parts[i] != null; ++i)
                        contour.Edges.Add(new EdgeHolder(parts[i]!));
                }
            }
            // Multiple corners
            else
            {
                int cornerCount = corners.Count;
                int spline = 0;
                int start = corners[0];
                int m = contour.Edges.Count;
                for (int i = 0; i < m; ++i)
                {
                    int idx = (start + i) % m;
                    if (spline + 1 < cornerCount && corners[spline + 1] == idx)
                    {
                        splineStarts.Add(edgeSegments.Count);
                        ++spline;
                    }
                    edgeSegments.Add(contour.Edges[idx].EdgeSegment!);
                }
            }
        }
        splineStarts.Add(edgeSegments.Count);

        int segmentCount = edgeSegments.Count;
        int splineCount = splineStarts.Count - 1;
        if (splineCount == 0) return;

        // Build distance matrix
        var distanceMatrixStorage = new double[splineCount * splineCount];
        var distanceMatrix = new double[splineCount][];
        for (int i = 0; i < splineCount; ++i)
            distanceMatrix[i] = new double[splineCount];

        for (int i = 0; i < splineCount; ++i)
        {
            distanceMatrix[i][i] = -1;
            for (int j = i + 1; j < splineCount; ++j)
            {
                double dist = SplineToSplineDistance(
                    edgeSegments.ToArray(),
                    splineStarts[i], splineStarts[i + 1],
                    splineStarts[j], splineStarts[j + 1],
                    EdgeColoringParams.EDGE_DISTANCE_PRECISION);
                distanceMatrix[i][j] = dist;
                distanceMatrix[j][i] = dist;
            }
        }

        // Collect and sort graph edges by distance
        var graphEdgeDistances = new List<(double dist, int row, int col)>();
        for (int i = 0; i < splineCount; ++i)
            for (int j = i + 1; j < splineCount; ++j)
                graphEdgeDistances.Add((distanceMatrix[i][j], i, j));
        graphEdgeDistances.Sort((a, b) => a.dist.CompareTo(b.dist));

        // Build edge matrix
        var edgeMatrix = new int[splineCount][];
        for (int i = 0; i < splineCount; ++i)
            edgeMatrix[i] = new int[splineCount];

        int nextEdge = 0;
        for (; nextEdge < graphEdgeDistances.Count && graphEdgeDistances[nextEdge].dist == 0; ++nextEdge)
        {
            var (_, row, col) = graphEdgeDistances[nextEdge];
            edgeMatrix[row][col] = 1;
            edgeMatrix[col][row] = 1;
        }

        var coloring = new int[2 * splineCount];
        ColorSecondDegreeGraph(coloring, edgeMatrix, splineCount, ref seed);

        for (; nextEdge < graphEdgeDistances.Count; ++nextEdge)
        {
            TryAddEdge(coloring, edgeMatrix, splineCount,
                graphEdgeDistances[nextEdge].row, graphEdgeDistances[nextEdge].col,
                coloring.AsSpan(splineCount).ToArray());
        }

        // Apply colors
        {
            int spline = -1;
            for (int i = 0; i < segmentCount; ++i)
            {
                if (splineStarts[spline + 1] == i)
                    ++spline;
                edgeSegments[i].Color = Colors3[coloring[spline]];
            }
        }
    }

    private static EdgeColor InitColor(ref ulong seed)
    {
        int idx = (int)(seed % 3);
        seed /= 3;
        return Colors3[idx];
    }
}
