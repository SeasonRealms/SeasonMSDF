// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Analytically constructs scanlines from SDF data and estimates SDF rendering error.
/// Mirrors msdfgen's sdf-error-estimation.h / sdf-error-estimation.cpp.
/// </summary>
public static class SdfErrorEstimation
{
    /// <summary>Builds a scanline from a 1-channel SDF by linear interpolation.</summary>
    public static void ScanlineSDF(Scanline line, BitmapSection sdf, Projection projection, double y, YAxisOrientation yAxisOrientation)
    {
        if (!(sdf.Width > 0 && sdf.Height > 0))
        {
            line.SetIntersections(new List<Scanline.Intersection>());
            return;
        }

        double pixelY = Arithmetic.Clamp(projection.ProjectY(y) - .5, (double)(sdf.Height - 1));
        if (yAxisOrientation == YAxisOrientation.Y_DOWNWARD)
            pixelY = sdf.Height - 1 - pixelY;

        int b = (int)Math.Floor(pixelY);
        int t = b + 1;
        double bt = pixelY - b;
        if (t >= sdf.Height)
        {
            b = sdf.Height - 1;
            t = sdf.Height - 1;
            bt = 1;
        }

        bool inside = false;
        var intersections = new List<Scanline.Intersection>();
        float rv = (float)Arithmetic.Mix(sdf[b, 0][0], sdf[t, 0][0], bt);
        if ((inside = rv > .5f))
        {
            intersections.Add(new Scanline.Intersection { X = -1e240, Direction = 1 });
        }

        for (int l = 0, r = 1; r < sdf.Width; ++l, ++r)
        {
            float lv = rv;
            rv = (float)Arithmetic.Mix(sdf[b, r][0], sdf[t, r][0], bt);
            if (lv != rv)
            {
                double lr = (.5f - lv) / (rv - lv);
                if (lr >= 0 && lr <= 1)
                {
                    intersections.Add(new Scanline.Intersection
                    {
                        X = projection.UnprojectX(l + lr + .5),
                        Direction = Math.Sign(rv - lv)
                    });
                }
            }
        }
        line.SetIntersections(intersections);
    }

    /// <summary>Builds a scanline from a multi-channel (3 or 4) SDF by linear interpolation.</summary>
    private static void ScanlineMSDF(Scanline line, BitmapSection sdf, Projection projection, double y, YAxisOrientation yAxisOrientation)
    {
        if (!(sdf.Width > 0 && sdf.Height > 0))
        {
            line.SetIntersections(new List<Scanline.Intersection>());
            return;
        }

        double pixelY = Arithmetic.Clamp(projection.ProjectY(y) - .5, (double)(sdf.Height - 1));
        if (yAxisOrientation == YAxisOrientation.Y_DOWNWARD)
            pixelY = sdf.Height - 1 - pixelY;

        int b = (int)Math.Floor(pixelY);
        int t = b + 1;
        double bt = pixelY - b;
        if (t >= sdf.Height)
        {
            b = sdf.Height - 1;
            t = sdf.Height - 1;
            bt = 1;
        }

        bool inside = false;
        var intersections = new List<Scanline.Intersection>();
        float[] rv = new float[3];
        rv[0] = (float)Arithmetic.Mix(sdf[b, 0][0], sdf[t, 0][0], bt);
        rv[1] = (float)Arithmetic.Mix(sdf[b, 0][1], sdf[t, 0][1], bt);
        rv[2] = (float)Arithmetic.Mix(sdf[b, 0][2], sdf[t, 0][2], bt);

        if ((inside = Arithmetic.Median(rv[0], rv[1], rv[2]) > .5f))
        {
            intersections.Add(new Scanline.Intersection { X = -1e240, Direction = 1 });
        }

        for (int l = 0, r = 1; r < sdf.Width; ++l, ++r)
        {
            float[] lv = { rv[0], rv[1], rv[2] };
            rv[0] = (float)Arithmetic.Mix(sdf[b, r][0], sdf[t, r][0], bt);
            rv[1] = (float)Arithmetic.Mix(sdf[b, r][1], sdf[t, r][1], bt);
            rv[2] = (float)Arithmetic.Mix(sdf[b, r][2], sdf[t, r][2], bt);

            var newIntersections = new Scanline.Intersection[4];
            int newIntersectionCount = 0;

            for (int i = 0; i < 3; ++i)
            {
                if (lv[i] != rv[i])
                {
                    double lr = (.5f - lv[i]) / (rv[i] - lv[i]);
                    if (lr >= 0 && lr <= 1)
                    {
                        float[] v = {
                            (float)Arithmetic.Mix(lv[0], rv[0], lr),
                            (float)Arithmetic.Mix(lv[1], rv[1], lr),
                            (float)Arithmetic.Mix(lv[2], rv[2], lr)
                        };
                        if (Arithmetic.Median(v[0], v[1], v[2]) == v[i])
                        {
                            newIntersections[newIntersectionCount] = new Scanline.Intersection
                            {
                                X = projection.UnprojectX(l + lr + .5),
                                Direction = Math.Sign(rv[i] - lv[i])
                            };
                            ++newIntersectionCount;
                        }
                    }
                }
            }

            // Sort new intersections by X
            if (newIntersectionCount >= 2)
            {
                if (newIntersections[0].X > newIntersections[1].X)
                    (newIntersections[0], newIntersections[1]) = (newIntersections[1], newIntersections[0]);
                if (newIntersectionCount >= 3 && newIntersections[1].X > newIntersections[2].X)
                {
                    (newIntersections[1], newIntersections[2]) = (newIntersections[2], newIntersections[1]);
                    if (newIntersections[0].X > newIntersections[1].X)
                        (newIntersections[0], newIntersections[1]) = (newIntersections[1], newIntersections[0]);
                }
            }

            for (int i = 0; i < newIntersectionCount; ++i)
            {
                if ((newIntersections[i].Direction > 0) == !inside)
                {
                    intersections.Add(newIntersections[i]);
                    inside = !inside;
                }
            }

            // Consistency check
            float rvScalar = (float)Arithmetic.Median(rv[0], rv[1], rv[2]);
            if ((rvScalar > .5f) != inside && rvScalar != .5f && intersections.Count > 0)
            {
                intersections.RemoveAt(intersections.Count - 1);
                inside = !inside;
            }
        }
        line.SetIntersections(intersections);
    }

    /// <summary>Builds a scanline from a 3-channel MSDF.</summary>
    public static void ScanlineSDF3(Scanline line, BitmapSection sdf, Projection projection, double y, YAxisOrientation yAxisOrientation)
        => ScanlineMSDF(line, sdf, projection, y, yAxisOrientation);

    /// <summary>Builds a scanline from a 4-channel MTSDF.</summary>
    public static void ScanlineSDF4(Scanline line, BitmapSection sdf, Projection projection, double y, YAxisOrientation yAxisOrientation)
        => ScanlineMSDF(line, sdf, projection, y, yAxisOrientation);

    /// <summary>Estimates SDF rendering error by comparing SDF-derived scanlines with shape scanlines.</summary>
    private static double EstimateSDFErrorInner(BitmapSection sdf, Shape shape, Projection projection, int scanlinesPerRow, FillRule fillRule)
    {
        if (sdf.Width <= 1 || sdf.Height <= 1 || scanlinesPerRow < 1)
            return 0;

        double subRowSize = 1.0 / scanlinesPerRow;
        double xFrom = projection.UnprojectX(.5);
        double xTo = projection.UnprojectX(sdf.Width - .5);
        double overlapFactor = 1 / (xTo - xFrom);
        double error = 0;
        Scanline refScanline = new();
        Scanline sdfScanline = new();

        for (int row = 0; row < sdf.Height - 1; ++row)
        {
            for (int subRow = 0; subRow < scanlinesPerRow; ++subRow)
            {
                double bt = (subRow + .5) * subRowSize;
                double y = projection.UnprojectY(row + bt + .5);
                shape.Scanline(refScanline, y);
                ScanlineSDF(sdfScanline, sdf, projection, y, shape.GetYAxisOrientation());
                error += 1 - overlapFactor * Scanline.Overlap(refScanline, sdfScanline, xFrom, xTo, fillRule);
            }
        }
        return error / ((sdf.Height - 1) * scanlinesPerRow);
    }

    /// <summary>Estimates SDF rendering error (1-channel).</summary>
    public static double EstimateSDFError(BitmapSection sdf, Shape shape, Projection projection, int scanlinesPerRow, FillRule fillRule = FillRule.FILL_NONZERO)
        => EstimateSDFErrorInner(sdf, shape, projection, scanlinesPerRow, fillRule);

    // --- Legacy API overloads ---

    public static void ScanlineSDFLegacy(Scanline line, BitmapSection sdf, Projection projection, double y, bool inverseYAxis)
        => ScanlineSDF(line, sdf, projection, y, inverseYAxis ? YAxisDefaults.NONDEFAULT_ORIENTATION : YAxisDefaults.DEFAULT_ORIENTATION);

    public static void ScanlineSDF3Legacy(Scanline line, BitmapSection sdf, Projection projection, double y, bool inverseYAxis)
        => ScanlineMSDF(line, sdf, projection, y, inverseYAxis ? YAxisDefaults.NONDEFAULT_ORIENTATION : YAxisDefaults.DEFAULT_ORIENTATION);

    public static void ScanlineSDF4Legacy(Scanline line, BitmapSection sdf, Projection projection, double y, bool inverseYAxis)
        => ScanlineMSDF(line, sdf, projection, y, inverseYAxis ? YAxisDefaults.NONDEFAULT_ORIENTATION : YAxisDefaults.DEFAULT_ORIENTATION);

    public static void ScanlineSDF(Scanline line, BitmapSection sdf, Vector2 scale, Vector2 translate, bool inverseYAxis, double y)
        => ScanlineSDF(line, sdf, new Projection(scale, translate), y,
            inverseYAxis ? YAxisDefaults.NONDEFAULT_ORIENTATION : YAxisDefaults.DEFAULT_ORIENTATION);

    public static double EstimateSDFError(BitmapSection sdf, Shape shape, Vector2 scale, Vector2 translate, int scanlinesPerRow, FillRule fillRule = FillRule.FILL_NONZERO)
        => EstimateSDFError(sdf, shape, new Projection(scale, translate), scanlinesPerRow, fillRule);
}
