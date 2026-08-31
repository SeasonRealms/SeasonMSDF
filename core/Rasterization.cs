// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Rasterizes shapes into monochrome bitmaps and corrects distance field sign.
/// Mirrors msdfgen's rasterization.h / rasterization.cpp.
/// </summary>
public static class Rasterization
{
    /// <summary>Rasterizes the shape into a monochrome bitmap.</summary>
    public static void Rasterize(BitmapSection output, Shape shape, Projection projection, FillRule fillRule = FillRule.FILL_NONZERO)
    {
        output.Reorient(shape.GetYAxisOrientation());
        Scanline scanline = new();

        for (int y = 0; y < output.Height; ++y)
        {
            shape.Scanline(scanline, projection.UnprojectY(y + .5));
            for (int x = 0; x < output.Width; ++x)
                output.Pixel(x, y)[0] = scanline.Filled(projection.UnprojectX(x + .5), fillRule) ? 1f : 0f;
        }
    }

    /// <summary>Fixes the sign of the input signed distance field to match rasterized fill.</summary>
    public static void DistanceSignCorrection(BitmapSection sdf, Shape shape, Projection projection, float sdfZeroValue = .5f, FillRule fillRule = FillRule.FILL_NONZERO)
    {
        sdf.Reorient(shape.GetYAxisOrientation());
        float doubleSdfZeroValue = sdfZeroValue + sdfZeroValue;
        Scanline scanline = new();

        for (int y = 0; y < sdf.Height; ++y)
        {
            shape.Scanline(scanline, projection.UnprojectY(y + .5));
            for (int x = 0; x < sdf.Width; ++x)
            {
                bool fill = scanline.Filled(projection.UnprojectX(x + .5), fillRule);
                Span<float> sd = sdf.Pixel(x, y);
                if ((sd[0] > sdfZeroValue) != fill)
                    sd[0] = doubleSdfZeroValue - sd[0];
            }
        }
    }

    /// <summary>Multi-channel distance sign correction (3 or 4 channel SDF).</summary>
    private static void MultiDistanceSignCorrection(BitmapSection sdf, Shape shape, Projection projection, float sdfZeroValue, FillRule fillRule)
    {
        int w = sdf.Width, h = sdf.Height;
        if (w == 0 || h == 0) return;

        sdf.Reorient(shape.GetYAxisOrientation());
        float doubleSdfZeroValue = sdfZeroValue + sdfZeroValue;
        Scanline scanline = new();
        bool ambiguous = false;
        var matchMap = new sbyte[w * h];
        int mi = 0;

        for (int y = 0; y < h; ++y)
        {
            shape.Scanline(scanline, projection.UnprojectY(y + .5));
            for (int x = 0; x < w; ++x)
            {
                bool fill = scanline.Filled(projection.UnprojectX(x + .5), fillRule);
                Span<float> msd = sdf.Pixel(x, y);
                float sd = (float)Arithmetic.Median(msd[0], msd[1], msd[2]);

                if (sd == sdfZeroValue)
                {
                    ambiguous = true;
                }
                else if ((sd > sdfZeroValue) != fill)
                {
                    msd[0] = doubleSdfZeroValue - msd[0];
                    msd[1] = doubleSdfZeroValue - msd[1];
                    msd[2] = doubleSdfZeroValue - msd[2];
                    matchMap[mi] = -1;
                }
                else
                {
                    matchMap[mi] = 1;
                }

                if (sdf.Channels >= 4 && (msd[3] > sdfZeroValue) != fill)
                    msd[3] = doubleSdfZeroValue - msd[3];

                mi++;
            }
        }

        // Avoid artifacts when whole shape is inverted
        if (ambiguous)
        {
            mi = 0;
            for (int y = 0; y < h; ++y)
            {
                for (int x = 0; x < w; ++x)
                {
                    if (matchMap[mi] == 0)
                    {
                        int neighborMatch = 0;
                        if (x > 0) neighborMatch += matchMap[mi - 1];
                        if (x < w - 1) neighborMatch += matchMap[mi + 1];
                        if (y > 0) neighborMatch += matchMap[mi - w];
                        if (y < h - 1) neighborMatch += matchMap[mi + w];
                        if (neighborMatch < 0)
                        {
                            Span<float> msd = sdf.Pixel(x, y);
                            msd[0] = doubleSdfZeroValue - msd[0];
                            msd[1] = doubleSdfZeroValue - msd[1];
                            msd[2] = doubleSdfZeroValue - msd[2];
                        }
                    }
                    mi++;
                }
            }
        }
    }

    /// <summary>Multi-channel distance sign correction for 3-channel SDF.</summary>
    public static void DistanceSignCorrection3(BitmapSection sdf, Shape shape, Projection projection, float sdfZeroValue = .5f, FillRule fillRule = FillRule.FILL_NONZERO)
    {
        MultiDistanceSignCorrection(sdf, shape, projection, sdfZeroValue, fillRule);
    }

    /// <summary>Multi-channel distance sign correction for 4-channel SDF.</summary>
    public static void DistanceSignCorrection4(BitmapSection sdf, Shape shape, Projection projection, float sdfZeroValue = .5f, FillRule fillRule = FillRule.FILL_NONZERO)
    {
        MultiDistanceSignCorrection(sdf, shape, projection, sdfZeroValue, fillRule);
    }

    // --- Legacy API overloads ---

    public static void Rasterize(BitmapSection output, Shape shape, Vector2 scale, Vector2 translate, FillRule fillRule = FillRule.FILL_NONZERO)
    {
        Rasterize(output, shape, new Projection(scale, translate), fillRule);
    }

    public static void DistanceSignCorrectionLegacy(BitmapSection sdf, Shape shape, Projection projection, FillRule fillRule)
    {
        DistanceSignCorrection(sdf, shape, projection, .5f, fillRule);
    }

    public static void DistanceSignCorrection3Legacy(BitmapSection sdf, Shape shape, Projection projection, FillRule fillRule)
    {
        MultiDistanceSignCorrection(sdf, shape, projection, .5f, fillRule);
    }

    public static void DistanceSignCorrection4Legacy(BitmapSection sdf, Shape shape, Projection projection, FillRule fillRule)
    {
        MultiDistanceSignCorrection(sdf, shape, projection, .5f, fillRule);
    }
}
