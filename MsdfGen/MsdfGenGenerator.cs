// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF.MsdfGen;

public static class MsdfGenGenerator
{
    public static int GetNativeAbiVersion() => MsdfGenNativeMethods.smg_get_abi_version();

    public static MsdfGenGlyphResult GenerateGlyph(byte[] fontData, int codePoint, MsdfGenGlyphOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(fontData);
        if (fontData.Length == 0)
            throw new ArgumentException("fontData can't be empty.", nameof(fontData));

        return GenerateCore(fontData, null, codePoint, options);
    }

    public static MsdfGenGlyphResult GenerateGlyph(string fontPath, int codePoint, MsdfGenGlyphOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontPath);
        return GenerateCore(null, fontPath, codePoint, options);
    }

    static unsafe MsdfGenGlyphResult GenerateCore(byte[]? fontData, string? fontPath, int codePoint, MsdfGenGlyphOptions? options)
    {
        EnsureAbiCompatible();

        options ??= new MsdfGenGlyphOptions();

        NativeSmgGlyphRequest request = default;
        NativeSmgGlyphResult result = default;
        request.StructSize = checked((uint)Marshal.SizeOf<NativeSmgGlyphRequest>());
        result.StructSize = checked((uint)Marshal.SizeOf<NativeSmgGlyphResult>());
        request.CoordinateScaling = (int)MsdfGenFontCoordinateScaling.EmNormalized;
        request.GlyphScale = 64.0;
        request.PixelRange = 8.0;
        request.AngleThreshold = 3.0;
        request.ColoringStrategy = (int)MsdfGenColoringStrategy.InkTrap;
        request.OverlapSupport = 1;
        request.ErrorCorrectionMode = (int)ErrorCorrectionConfig.Mode.EDGE_PRIORITY;
        request.ErrorCorrectionDistanceCheckMode = (int)ErrorCorrectionConfig.DistanceCheckMode.CHECK_DISTANCE_AT_EDGE;
        request.MinDeviationRatio = ErrorCorrectionConfig.DefaultMinDeviationRatio;
        request.MinImproveRatio = ErrorCorrectionConfig.DefaultMinImproveRatio;

        request.Codepoint = checked((uint)codePoint);
        request.CoordinateScaling = (int)options.CoordinateScaling;
        request.GlyphScale = options.GlyphScale;
        request.PixelRange = options.PixelRange;
        request.AngleThreshold = options.AngleThreshold;
        request.ColoringSeed = options.ColoringSeed;
        request.ColoringStrategy = (int)options.ColoringStrategy;
        request.OverlapSupport = options.OverlapSupport ? 1 : 0;

        var errorCorrection = options.ErrorCorrection ?? new ErrorCorrectionConfig();
        request.ErrorCorrectionMode = (int)errorCorrection.ErrorMode;
        request.ErrorCorrectionDistanceCheckMode = (int)errorCorrection.CheckMode;
        request.MinDeviationRatio = errorCorrection.MinDeviationRatio;
        request.MinImproveRatio = errorCorrection.MinImproveRatio;

        IntPtr fontPathUtf8 = IntPtr.Zero;
        GCHandle fontHandle = default;

        try
        {
            if (fontData is { Length: > 0 })
            {
                fontHandle = GCHandle.Alloc(fontData, GCHandleType.Pinned);
                request.FontData = fontHandle.AddrOfPinnedObject();
                request.FontDataSize = fontData.Length;
            }

            if (!string.IsNullOrWhiteSpace(fontPath))
            {
                fontPathUtf8 = Marshal.StringToCoTaskMemUTF8(fontPath);
                request.FontPath = fontPathUtf8;
            }

            MsdfGenStatus status = MsdfGenNativeMethods.smg_generate_glyph_mtsdf(ref request, ref result);
            if (status != MsdfGenStatus.Success)
                throw new InvalidOperationException(BuildNativeErrorMessage(status, codePoint));

            float[] pixels = CopyPixels(result);
            return new MsdfGenGlyphResult
            {
                Pixels = pixels,
                Width = result.Width,
                Height = result.Height,
                Channels = result.Channels,
                IsYAxisUpward = result.YAxisOrientation == 0,
                GlyphIndex = result.GlyphIndex,
                Advance = result.Advance,
                BoundsL = result.BoundsL,
                BoundsB = result.BoundsB,
                BoundsR = result.BoundsR,
                BoundsT = result.BoundsT
            };
        }
        finally
        {
            if (result.Pixels != IntPtr.Zero)
                MsdfGenNativeMethods.smg_free(result.Pixels);
            if (fontHandle.IsAllocated)
                fontHandle.Free();
            if (fontPathUtf8 != IntPtr.Zero)
                Marshal.FreeCoTaskMem(fontPathUtf8);
        }
    }

    static void EnsureAbiCompatible()
    {
        int nativeAbiVersion = MsdfGenNativeMethods.smg_get_abi_version();
        if (nativeAbiVersion != MsdfGenNativeMethods.AbiVersion)
            throw new InvalidOperationException($"msdfgen bridge ABI different, managed={MsdfGenNativeMethods.AbiVersion}, native={nativeAbiVersion}");

        uint managedRequestSize = checked((uint)Marshal.SizeOf<NativeSmgGlyphRequest>());
        uint managedResultSize = checked((uint)Marshal.SizeOf<NativeSmgGlyphResult>());
        uint nativeRequestSize = MsdfGenNativeMethods.smg_sizeof_glyph_request();
        uint nativeResultSize = MsdfGenNativeMethods.smg_sizeof_glyph_result();
        if (managedRequestSize != nativeRequestSize || managedResultSize != nativeResultSize)
        {
            throw new InvalidOperationException(
                $"msdfgen bridge size different, request managed/native={managedRequestSize}/{nativeRequestSize}, result managed/native={managedResultSize}/{nativeResultSize}");
        }
    }

    static string BuildNativeErrorMessage(MsdfGenStatus status, int codePoint)
    {
        string nativeError = MsdfGenNativeMethods.GetLastError();
        string suffix = string.IsNullOrWhiteSpace(nativeError) ? string.Empty : $" {nativeError}";
        return $"msdfgen failed，status={status}, codePoint=U+{codePoint:X}.{suffix}".TrimEnd();
    }

    static float[] CopyPixels(NativeSmgGlyphResult result)
    {
        if (result.Pixels == IntPtr.Zero || result.Width <= 0 || result.Height <= 0 || result.Channels <= 0)
            return Array.Empty<float>();

        int elementCount = checked(result.Width * result.Height * result.Channels);
        float[] pixels = new float[elementCount];
        Marshal.Copy(result.Pixels, pixels, 0, elementCount);
        return pixels;
    }
}
