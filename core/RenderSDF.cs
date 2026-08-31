// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Reconstructs shape appearance from distance fields.
/// Mirrors msdfgen's render-sdf.h / render-sdf.cpp.
/// </summary>
public static class RenderSDF
{
    private static float DistVal(float dist, DistanceMapping mapping)
    {
        return (float)Arithmetic.Clamp(mapping.Map((double)dist) + .5);
    }

    /// <summary>Renders a 1-channel SDF to a 1-channel output.</summary>
    public static void Render(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[1];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = sd[0] >= sdThreshold ? 1f : 0f;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[1];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = DistVal(sd[0] + sdBias, distanceMapping);
                }
            }
        }
    }

    /// <summary>Renders a 1-channel SDF to a 3-channel output.</summary>
    public static void Render1To3(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[1];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    float v = sd[0] >= sdThreshold ? 1f : 0f;
                    var p = output.Pixel(x, y);
                    p[0] = v; p[1] = v; p[2] = v;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[1];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    float v = DistVal(sd[0] + sdBias, distanceMapping);
                    var p = output.Pixel(x, y);
                    p[0] = v; p[1] = v; p[2] = v;
                }
            }
        }
    }

    /// <summary>Renders a 3-channel MSDF to a 1-channel output.</summary>
    public static void Render3To1(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[3];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = Arithmetic.Median(sd[0], sd[1], sd[2]) >= sdThreshold ? 1f : 0f;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[3];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = DistVal((float)Arithmetic.Median(sd[0], sd[1], sd[2]) + sdBias, distanceMapping);
                }
            }
        }
    }

    /// <summary>Renders a 3-channel MSDF to a 3-channel output (per-channel threshold).</summary>
    public static void Render3To3(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[3];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    var p = output.Pixel(x, y);
                    p[0] = sd[0] >= sdThreshold ? 1f : 0f;
                    p[1] = sd[1] >= sdThreshold ? 1f : 0f;
                    p[2] = sd[2] >= sdThreshold ? 1f : 0f;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[3];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    var p = output.Pixel(x, y);
                    p[0] = DistVal(sd[0] + sdBias, distanceMapping);
                    p[1] = DistVal(sd[1] + sdBias, distanceMapping);
                    p[2] = DistVal(sd[2] + sdBias, distanceMapping);
                }
            }
        }
    }

    /// <summary>Renders a 4-channel MTSDF to a 1-channel output (using median of RGB).</summary>
    public static void Render4To1(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[4];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = Arithmetic.Median(sd[0], sd[1], sd[2]) >= sdThreshold ? 1f : 0f;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[4];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    output.Pixel(x, y)[0] = DistVal((float)Arithmetic.Median(sd[0], sd[1], sd[2]) + sdBias, distanceMapping);
                }
            }
        }
    }

    /// <summary>Renders a 4-channel MTSDF to a 4-channel output (per-channel threshold).</summary>
    public static void Render4To4(BitmapSection output, BitmapSection sdf, double sdfPxRange = 0, float sdThreshold = .5f)
    {
        Vector2 scale = new((double)sdf.Width / output.Width, (double)sdf.Height / output.Height);

        if (sdfPxRange == 0)
        {
            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[4];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    var p = output.Pixel(x, y);
                    p[0] = sd[0] >= sdThreshold ? 1f : 0f;
                    p[1] = sd[1] >= sdThreshold ? 1f : 0f;
                    p[2] = sd[2] >= sdThreshold ? 1f : 0f;
                    p[3] = sd[3] >= sdThreshold ? 1f : 0f;
                }
            }
        }
        else
        {
            sdfPxRange *= (double)(output.Width + output.Height) / (sdf.Width + sdf.Height);
            DistanceMapping distanceMapping = DistanceMapping.Inverse(new Range(0, sdfPxRange));
            float sdBias = .5f - sdThreshold;

            for (int y = 0; y < output.Height; ++y)
            {
                for (int x = 0; x < output.Width; ++x)
                {
                    float[] sd = new float[4];
                    BitmapInterpolation.Interpolate(sd, sdf, scale * new Vector2(x + .5, y + .5));
                    var p = output.Pixel(x, y);
                    p[0] = DistVal(sd[0] + sdBias, distanceMapping);
                    p[1] = DistVal(sd[1] + sdBias, distanceMapping);
                    p[2] = DistVal(sd[2] + sdBias, distanceMapping);
                    p[3] = DistVal(sd[3] + sdBias, distanceMapping);
                }
            }
        }
    }

    /// <summary>Snaps floating-point values to 8-bit representable values.</summary>
    public static void Simulate8bit(Bitmap bitmap)
    {
        int totalFloats = bitmap.Channels * bitmap.Width * bitmap.Height;
        float[] data = bitmap.GetRawData();
        for (int i = 0; i < totalFloats; ++i)
            data[i] = PixelConversion.PixelByteToFloat(PixelConversion.PixelFloatToByte(data[i]));
    }
}
