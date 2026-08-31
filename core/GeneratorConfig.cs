// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>The configuration of the MSDF error correction pass.</summary>
public class ErrorCorrectionConfig
{
    public static readonly double DefaultMinDeviationRatio = 1.11111111111111111;
    public static readonly double DefaultMinImproveRatio = 1.11111111111111111;

    /// <summary>Mode of operation.</summary>
    public enum Mode
    {
        /// <summary>Skips error correction pass.</summary>
        DISABLED,
        /// <summary>Corrects all discontinuities of the distance field regardless if edges are adversely affected.</summary>
        INDISCRIMINATE,
        /// <summary>Corrects artifacts at edges and other discontinuous distances only if it does not affect edges or corners.</summary>
        EDGE_PRIORITY,
        /// <summary>Only corrects artifacts at edges.</summary>
        EDGE_ONLY
    }

    /// <summary>Configuration of whether to use an algorithm that computes the exact shape distance.</summary>
    public enum DistanceCheckMode
    {
        /// <summary>Never computes exact shape distance.</summary>
        DO_NOT_CHECK_DISTANCE,
        /// <summary>Only computes exact shape distance at edges.</summary>
        CHECK_DISTANCE_AT_EDGE,
        /// <summary>Computes and compares the exact shape distance for each suspected artifact.</summary>
        ALWAYS_CHECK_DISTANCE
    }

    public Mode ErrorMode;
    public DistanceCheckMode CheckMode;
    public double MinDeviationRatio;
    public double MinImproveRatio;
    public byte[]? Buffer;

    public ErrorCorrectionConfig(
        Mode mode = Mode.EDGE_PRIORITY,
        DistanceCheckMode checkMode = DistanceCheckMode.CHECK_DISTANCE_AT_EDGE,
        double minDeviationRatio = double.NaN,
        double minImproveRatio = double.NaN,
        byte[]? buffer = null)
    {
        ErrorMode = mode;
        CheckMode = checkMode;
        MinDeviationRatio = double.IsNaN(minDeviationRatio) ? DefaultMinDeviationRatio : minDeviationRatio;
        MinImproveRatio = double.IsNaN(minImproveRatio) ? DefaultMinImproveRatio : minImproveRatio;
        Buffer = buffer;
    }
}

/// <summary>The configuration of the distance field generator algorithm.</summary>
public class GeneratorConfig
{
    /// <summary>
    /// Specifies whether to use the version of the algorithm that supports
    /// overlapping contours with the same winding.
    /// </summary>
    public bool OverlapSupport;

    public GeneratorConfig(bool overlapSupport = true)
    {
        OverlapSupport = overlapSupport;
    }
}

/// <summary>The configuration of the multi-channel distance field generator algorithm.</summary>
public class MSDFGeneratorConfig : GeneratorConfig
{
    /// <summary>Configuration of the error correction pass.</summary>
    public ErrorCorrectionConfig ErrorCorrection;

    public MSDFGeneratorConfig()
    {
        ErrorCorrection = new ErrorCorrectionConfig();
    }

    public MSDFGeneratorConfig(bool overlapSupport, ErrorCorrectionConfig errorCorrection)
        : base(overlapSupport)
    {
        ErrorCorrection = errorCorrection;
    }
}
