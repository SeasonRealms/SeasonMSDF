// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Pixel format conversion functions.
/// Mirrors msdfgen's pixel-conversion.hpp.
/// </summary>
public static class PixelConversion
{
    /// <summary>Converts a float pixel value [0, 1] to a byte [0, 255].</summary>
    public static byte PixelFloatToByte(float x)
    {
        return (byte)(~(int)(255.5f - 255f * Arithmetic.Clamp(x)));
    }

    /// <summary>Converts a byte pixel value [0, 255] to a float [0, 1].</summary>
    public static float PixelByteToFloat(byte x)
    {
        return 1f / 255f * x;
    }
}
