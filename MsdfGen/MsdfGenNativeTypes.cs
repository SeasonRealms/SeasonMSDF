// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF.MsdfGen;

public enum MsdfGenStatus
{
    Success = 0,
    InvalidArgument = 1,
    FontError = 2,
    GlyphNotFound = 3,
    ShapeError = 4,
    AllocationFailed = 5,
    InternalError = 6
}

public enum MsdfGenColoringStrategy
{
    Simple = 0,
    InkTrap = 1,
    ByDistance = 2
}

public enum MsdfGenFontCoordinateScaling
{
    None = 0,
    EmNormalized = 1,
    Legacy = 2
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeSmgGlyphRequest
{
    public uint StructSize;

    public IntPtr FontData;
    public int FontDataSize;
    public IntPtr FontPath;

    public uint Codepoint;
    public int CoordinateScaling;

    public double GlyphScale;
    public double PixelRange;
    public double AngleThreshold;
    public ulong ColoringSeed;
    public int ColoringStrategy;
    public int OverlapSupport;

    public int ErrorCorrectionMode;
    public int ErrorCorrectionDistanceCheckMode;
    public double MinDeviationRatio;
    public double MinImproveRatio;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeSmgGlyphResult
{
    public uint StructSize;

    public IntPtr Pixels;
    public int Width;
    public int Height;
    public int Channels;
    public int YAxisOrientation;

    public uint GlyphIndex;
    public double Advance;
    public double BoundsL;
    public double BoundsB;
    public double BoundsR;
    public double BoundsT;
}

public sealed class MsdfGenGlyphOptions
{
    public MsdfGenFontCoordinateScaling CoordinateScaling { get; set; } = MsdfGenFontCoordinateScaling.EmNormalized;
    public double GlyphScale { get; set; } = 64.0;
    public double PixelRange { get; set; } = 8.0;
    public double AngleThreshold { get; set; } = 3.0;
    public ulong ColoringSeed { get; set; } = 0;
    public MsdfGenColoringStrategy ColoringStrategy { get; set; } = MsdfGenColoringStrategy.InkTrap;
    public bool OverlapSupport { get; set; } = true;
    public ErrorCorrectionConfig? ErrorCorrection { get; set; } = new();
}

public sealed class MsdfGenGlyphResult
{
    public required float[] Pixels { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int Channels { get; init; }
    public required bool IsYAxisUpward { get; init; }
    public required uint GlyphIndex { get; init; }
    public required double Advance { get; init; }
    public required double BoundsL { get; init; }
    public required double BoundsB { get; init; }
    public required double BoundsR { get; init; }
    public required double BoundsT { get; init; }
}
