// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Multi-channel signed distance field generation API.
/// Provides generateSDF / generatePSDF / generateMSDF / generateMTSDF entry points
/// with support for overlap handling, error correction, and multiple projection formats.
/// Mirrors msdfgen's msdfgen.h / msdfgen.cpp.
/// </summary>
public static class Msdfgen
{
    // --- Distance-to-pixel conversion helpers ---

    private static void GenerateDistanceFieldDouble(
        BitmapSection output, Shape shape, SDFTransformation transformation,
        ShapeDistanceFinder.DistanceMode mode, bool overlapSupport)
    {
        output.Reorient(shape.GetYAxisOrientation());

        ShapeDistanceFinder distanceFinder = new(shape);
        int xDirection = 1;

        for (int y = 0; y < output.Height; ++y)
        {
            int x = xDirection < 0 ? output.Width - 1 : 0;
            for (int col = 0; col < output.Width; ++col)
            {
                Vector2 p = transformation.Unproject(new Vector2(x + .5, y + .5));
                double distance = distanceFinder.ComputeDistance(p, mode, overlapSupport);
                output.Pixel(x, y)[0] = (float)transformation.DistanceMapping.Map(distance);
                x += xDirection;
            }
            xDirection = -xDirection;
        }
    }

    private static void GenerateDistanceFieldMulti(
        BitmapSection output, Shape shape, SDFTransformation transformation,
        bool overlapSupport)
    {
        output.Reorient(shape.GetYAxisOrientation());

        ShapeDistanceFinder distanceFinder = new(shape);
        int xDirection = 1;

        for (int y = 0; y < output.Height; ++y)
        {
            int x = xDirection < 0 ? output.Width - 1 : 0;
            for (int col = 0; col < output.Width; ++col)
            {
                Vector2 p = transformation.Unproject(new Vector2(x + .5, y + .5));
                MultiDistance distance = distanceFinder.ComputeMultiDistance(p, overlapSupport);
                Span<float> pixel = output.Pixel(x, y);
                pixel[0] = (float)transformation.DistanceMapping.Map(distance.R);
                pixel[1] = (float)transformation.DistanceMapping.Map(distance.G);
                pixel[2] = (float)transformation.DistanceMapping.Map(distance.B);
                x += xDirection;
            }
            xDirection = -xDirection;
        }
    }

    private static void GenerateDistanceFieldMultiAndTrue(
        BitmapSection output, Shape shape, SDFTransformation transformation,
        bool overlapSupport)
    {
        output.Reorient(shape.GetYAxisOrientation());

        ShapeDistanceFinder distanceFinder = new(shape);
        int xDirection = 1;

        for (int y = 0; y < output.Height; ++y)
        {
            int x = xDirection < 0 ? output.Width - 1 : 0;
            for (int col = 0; col < output.Width; ++col)
            {
                Vector2 p = transformation.Unproject(new Vector2(x + .5, y + .5));
                MultiAndTrueDistance distance = distanceFinder.ComputeMultiAndTrueDistance(p, overlapSupport);
                Span<float> pixel = output.Pixel(x, y);
                pixel[0] = (float)transformation.DistanceMapping.Map(distance.R);
                pixel[1] = (float)transformation.DistanceMapping.Map(distance.G);
                pixel[2] = (float)transformation.DistanceMapping.Map(distance.B);
                pixel[3] = (float)transformation.DistanceMapping.Map(distance.A);
                x += xDirection;
            }
            xDirection = -xDirection;
        }
    }

    // --- Primary API (SDFTransformation) ---

    /// <summary>Generates a conventional single-channel signed distance field.</summary>
    public static void GenerateSDF(BitmapSection output, Shape shape, SDFTransformation transformation, GeneratorConfig? config = null)
    {
        bool overlapSupport = config?.OverlapSupport ?? true;
        GenerateDistanceFieldDouble(output, shape, transformation, ShapeDistanceFinder.DistanceMode.TrueDistance, overlapSupport);
    }

    /// <summary>Generates a single-channel signed perpendicular distance field.</summary>
    public static void GeneratePSDF(BitmapSection output, Shape shape, SDFTransformation transformation, GeneratorConfig? config = null)
    {
        bool overlapSupport = config?.OverlapSupport ?? true;
        GenerateDistanceFieldDouble(output, shape, transformation, ShapeDistanceFinder.DistanceMode.PerpendicularDistance, overlapSupport);
    }

    /// <summary>Generates a multi-channel signed distance field. Edge colors must be assigned first!</summary>
    public static void GenerateMSDF(BitmapSection output, Shape shape, SDFTransformation transformation, MSDFGeneratorConfig? config = null)
    {
        config ??= new MSDFGeneratorConfig();
        GenerateDistanceFieldMulti(output, shape, transformation, config.OverlapSupport);
        MsdfErrorCorrection.Correct(output, shape, transformation, config);
    }

    /// <summary>Generates a multi-channel signed distance field with true distance in the alpha channel.</summary>
    public static void GenerateMTSDF(BitmapSection output, Shape shape, SDFTransformation transformation, MSDFGeneratorConfig? config = null)
    {
        config ??= new MSDFGeneratorConfig();
        GenerateDistanceFieldMultiAndTrue(output, shape, transformation, config.OverlapSupport);
        MsdfErrorCorrection.Correct(output, shape, transformation, config);
    }

    // --- API with Projection + Range ---

    public static void GenerateSDF(BitmapSection output, Shape shape, Projection projection, Range range, GeneratorConfig? config = null)
    {
        GenerateSDF(output, shape, new SDFTransformation(projection, new DistanceMapping(range)), config);
    }

    public static void GeneratePSDF(BitmapSection output, Shape shape, Projection projection, Range range, GeneratorConfig? config = null)
    {
        GeneratePSDF(output, shape, new SDFTransformation(projection, new DistanceMapping(range)), config);
    }

    public static void GenerateMSDF(BitmapSection output, Shape shape, Projection projection, Range range, MSDFGeneratorConfig? config = null)
    {
        GenerateMSDF(output, shape, new SDFTransformation(projection, new DistanceMapping(range)), config);
    }

    public static void GenerateMTSDF(BitmapSection output, Shape shape, Projection projection, Range range, MSDFGeneratorConfig? config = null)
    {
        GenerateMTSDF(output, shape, new SDFTransformation(projection, new DistanceMapping(range)), config);
    }

    // --- Simplified API with scale + translate ---

    public static void GenerateSDF(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, bool overlapSupport = true)
    {
        GenerateSDF(output, shape, new Projection(scale, translate), range, new GeneratorConfig(overlapSupport));
    }

    public static void GeneratePSDF(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, bool overlapSupport = true)
    {
        GeneratePSDF(output, shape, new Projection(scale, translate), range, new GeneratorConfig(overlapSupport));
    }

    public static void GenerateMSDF(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, ErrorCorrectionConfig? errorCorrectionConfig = null, bool overlapSupport = true)
    {
        errorCorrectionConfig ??= new ErrorCorrectionConfig();
        GenerateMSDF(output, shape, new Projection(scale, translate), range, new MSDFGeneratorConfig(overlapSupport, errorCorrectionConfig));
    }

    public static void GenerateMTSDF(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, ErrorCorrectionConfig? errorCorrectionConfig = null, bool overlapSupport = true)
    {
        errorCorrectionConfig ??= new ErrorCorrectionConfig();
        GenerateMTSDF(output, shape, new Projection(scale, translate), range, new MSDFGeneratorConfig(overlapSupport, errorCorrectionConfig));
    }

    // --- Legacy API (no overlap support) ---

    /// <summary>Legacy SDF generation without overlapping contour support.</summary>
    public static void GenerateSDFLegacy(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate)
    {
        DistanceMapping distanceMapping = new(range);
        output.Reorient(shape.GetYAxisOrientation());

        for (int y = 0; y < output.Height; ++y)
        {
            for (int x = 0; x < output.Width; ++x)
            {
                Vector2 p = new Vector2(x + .5, y + .5) / scale - translate;
                SignedDistance minDistance = new();

                foreach (var contour in shape.Contours)
                    foreach (var edge in contour.Edges)
                    {
                        SignedDistance distance = edge.EdgeSegment!.SignedDistance(p, out _);
                        if (distance < minDistance)
                            minDistance = distance;
                    }

                output.Pixel(x, y)[0] = (float)distanceMapping.Map(minDistance.Distance);
            }
        }
    }

    /// <summary>Legacy PSDF generation without overlapping contour support.</summary>
    public static void GeneratePSDFLegacy(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate)
    {
        DistanceMapping distanceMapping = new(range);
        output.Reorient(shape.GetYAxisOrientation());

        for (int y = 0; y < output.Height; ++y)
        {
            for (int x = 0; x < output.Width; ++x)
            {
                Vector2 p = new Vector2(x + .5, y + .5) / scale - translate;
                SignedDistance minDistance = new();
                EdgeSegment? nearEdge = null;
                double nearParam = 0;

                foreach (var contour in shape.Contours)
                    foreach (var edge in contour.Edges)
                    {
                        double param;
                        SignedDistance distance = edge.EdgeSegment!.SignedDistance(p, out param);
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            nearEdge = edge.EdgeSegment;
                            nearParam = param;
                        }
                    }

                if (nearEdge != null)
                    minDistance = nearEdge.DistanceToPerpendicularDistance(minDistance, p, nearParam);

                output.Pixel(x, y)[0] = (float)distanceMapping.Map(minDistance.Distance);
            }
        }
    }

    /// <summary>Legacy MSDF generation without overlapping contour support.</summary>
    public static void GenerateMSDFLegacy(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, ErrorCorrectionConfig? errorCorrectionConfig = null)
    {
        errorCorrectionConfig ??= new ErrorCorrectionConfig();
        DistanceMapping distanceMapping = new(range);
        output.Reorient(shape.GetYAxisOrientation());

        for (int y = 0; y < output.Height; ++y)
        {
            for (int x = 0; x < output.Width; ++x)
            {
                Vector2 p = new Vector2(x + .5, y + .5) / scale - translate;

                SignedDistance rMin = new(), gMin = new(), bMin = new();
                EdgeSegment? rNear = null, gNear = null, bNear = null;
                double rParam = 0, gParam = 0, bParam = 0;

                foreach (var contour in shape.Contours)
                    foreach (var edge in contour.Edges)
                    {
                        double param;
                        SignedDistance distance = edge.EdgeSegment!.SignedDistance(p, out param);

                        if ((edge.EdgeSegment!.Color & EdgeColor.RED) != 0 && distance < rMin)
                        { rMin = distance; rNear = edge.EdgeSegment; rParam = param; }
                        if ((edge.EdgeSegment!.Color & EdgeColor.GREEN) != 0 && distance < gMin)
                        { gMin = distance; gNear = edge.EdgeSegment; gParam = param; }
                        if ((edge.EdgeSegment!.Color & EdgeColor.BLUE) != 0 && distance < bMin)
                        { bMin = distance; bNear = edge.EdgeSegment; bParam = param; }
                    }

                if (rNear != null) rMin = rNear.DistanceToPerpendicularDistance(rMin, p, rParam);
                if (gNear != null) gMin = gNear.DistanceToPerpendicularDistance(gMin, p, gParam);
                if (bNear != null) bMin = bNear.DistanceToPerpendicularDistance(bMin, p, bParam);

                Span<float> pixel = output.Pixel(x, y);
                pixel[0] = (float)distanceMapping.Map(rMin.Distance);
                pixel[1] = (float)distanceMapping.Map(gMin.Distance);
                pixel[2] = (float)distanceMapping.Map(bMin.Distance);
            }
        }

        errorCorrectionConfig.CheckMode = ErrorCorrectionConfig.DistanceCheckMode.DO_NOT_CHECK_DISTANCE;
        MsdfErrorCorrection.Correct(output, shape,
            new Projection(scale, translate), range,
            new MSDFGeneratorConfig(false, errorCorrectionConfig));
    }

    /// <summary>Legacy MTSDF generation without overlapping contour support.</summary>
    public static void GenerateMTSDFLegacy(BitmapSection output, Shape shape, Range range, Vector2 scale, Vector2 translate, ErrorCorrectionConfig? errorCorrectionConfig = null)
    {
        errorCorrectionConfig ??= new ErrorCorrectionConfig();
        DistanceMapping distanceMapping = new(range);
        output.Reorient(shape.GetYAxisOrientation());

        for (int y = 0; y < output.Height; ++y)
        {
            for (int x = 0; x < output.Width; ++x)
            {
                Vector2 p = new Vector2(x + .5, y + .5) / scale - translate;

                SignedDistance minDistance = new();
                SignedDistance rMin = new(), gMin = new(), bMin = new();
                EdgeSegment? rNear = null, gNear = null, bNear = null;
                double rParam = 0, gParam = 0, bParam = 0;

                foreach (var contour in shape.Contours)
                    foreach (var edge in contour.Edges)
                    {
                        double param;
                        SignedDistance distance = edge.EdgeSegment!.SignedDistance(p, out param);

                        if (distance < minDistance)
                            minDistance = distance;

                        if ((edge.EdgeSegment!.Color & EdgeColor.RED) != 0 && distance < rMin)
                        { rMin = distance; rNear = edge.EdgeSegment; rParam = param; }
                        if ((edge.EdgeSegment!.Color & EdgeColor.GREEN) != 0 && distance < gMin)
                        { gMin = distance; gNear = edge.EdgeSegment; gParam = param; }
                        if ((edge.EdgeSegment!.Color & EdgeColor.BLUE) != 0 && distance < bMin)
                        { bMin = distance; bNear = edge.EdgeSegment; bParam = param; }
                    }

                if (rNear != null) rMin = rNear.DistanceToPerpendicularDistance(rMin, p, rParam);
                if (gNear != null) gMin = gNear.DistanceToPerpendicularDistance(gMin, p, gParam);
                if (bNear != null) bMin = bNear.DistanceToPerpendicularDistance(bMin, p, bParam);

                Span<float> pixel = output.Pixel(x, y);
                pixel[0] = (float)distanceMapping.Map(rMin.Distance);
                pixel[1] = (float)distanceMapping.Map(gMin.Distance);
                pixel[2] = (float)distanceMapping.Map(bMin.Distance);
                pixel[3] = (float)distanceMapping.Map(minDistance.Distance);
            }
        }

        errorCorrectionConfig.CheckMode = ErrorCorrectionConfig.DistanceCheckMode.DO_NOT_CHECK_DISTANCE;
        MsdfErrorCorrection.Correct(output, shape,
            new Projection(scale, translate), range,
            new MSDFGeneratorConfig(false, errorCorrectionConfig));
    }

    // ═══════════════════════════════════════════════════════════════
    // Performance Optimization Tier 3 - Parallel MTSDF Generation (2026-07-12)
    //   No impact on quality: each row is computed independently using the exact same algorithm.
    //   Each thread owns its own ShapeDistanceFinder to avoid EdgeCache contention.
    //   Expected speedup: 3-4x on a 4-core CPU.
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Generates MTSDF in parallel. Rows are distributed across the thread pool, and each thread uses its own ShapeDistanceFinder.
    /// Error correction is not executed on the parallel path, so disable it through config before calling this method.
    /// </summary>
    public static void GenerateMTSDFParallel(BitmapSection output, Shape shape, Projection projection, Range range, MSDFGeneratorConfig? config = null)
    {
        config ??= new MSDFGeneratorConfig();
        var transformation = new SDFTransformation(projection, new DistanceMapping(range));
        output.Reorient(shape.GetYAxisOrientation());

        int width = output.Width;
        int height = output.Height;

        Parallel.For(0, height, y =>
        {
            var distanceFinder = new ShapeDistanceFinder(shape);
            int xDirection = 1;
            int x = xDirection < 0 ? width - 1 : 0;

            for (int col = 0; col < width; ++col)
            {
                Vector2 p = transformation.Unproject(new Vector2(x + .5, y + .5));
                MultiAndTrueDistance distance = distanceFinder.ComputeMultiAndTrueDistance(p, config.OverlapSupport);
                Span<float> pixel = output.Pixel(x, y);
                pixel[0] = (float)transformation.DistanceMapping.Map(distance.R);
                pixel[1] = (float)transformation.DistanceMapping.Map(distance.G);
                pixel[2] = (float)transformation.DistanceMapping.Map(distance.B);
                pixel[3] = (float)transformation.DistanceMapping.Map(distance.A);
                x += xDirection;
            }
        });

        // Error correction is NOT run here — it is NOT thread-safe (uses shared stencil buffer).
        // Callers must set ErrorMode=DISABLED when using this path.
    }
}
