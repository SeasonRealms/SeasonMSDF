// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Specifies whether the Y component of the coordinate system increases
/// in the upward or downward direction within a bitmap.
/// </summary>
public enum YAxisOrientation
{
    /// <summary>Y increases upward (bottom-to-top).</summary>
    Y_UPWARD,
    /// <summary>Y increases downward (top-to-bottom).</summary>
    Y_DOWNWARD
}

/// <summary>Compile-time constants mirroring msdfgen's YAxisOrientation macros.</summary>
public static class YAxisDefaults
{
    /// <summary>Default Y-axis orientation used throughout msdfgen.</summary>
    public const YAxisOrientation DEFAULT_ORIENTATION = YAxisOrientation.Y_UPWARD;

    /// <summary>The non-default orientation (opposite of DEFAULT_ORIENTATION).</summary>
    public const YAxisOrientation NONDEFAULT_ORIENTATION = YAxisOrientation.Y_DOWNWARD;
}
