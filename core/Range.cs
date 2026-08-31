// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Represents the range between two real values.
/// For example, the range of representable signed distances.
/// </summary>
public struct Range
{
    public double Lower, Upper;

    /// <summary>
    /// Creates a symmetrical range centered at zero.
    /// </summary>
    /// <param name="symmetricalWidth">Total width of the range. Center is at zero.</param>
    public Range(double symmetricalWidth = 0)
    {
        Lower = -.5 * symmetricalWidth;
        Upper = .5 * symmetricalWidth;
    }

    /// <summary>
    /// Creates a range with explicit lower and upper bounds.
    /// </summary>
    public Range(double lowerBound, double upperBound)
    {
        Lower = lowerBound;
        Upper = upperBound;
    }

    public static Range operator *(Range r, double factor)
    {
        return new Range(r.Lower * factor, r.Upper * factor);
    }

    public static Range operator /(Range r, double divisor)
    {
        return new Range(r.Lower / divisor, r.Upper / divisor);
    }
}

/// <summary>
/// Scalar * Range multiplication (commutative form).
/// </summary>
public static class RangeExtensions
{
    public static Range Multiply(double factor, Range range)
    {
        return new Range(factor * range.Lower, factor * range.Upper);
    }
}
