// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Represents a signed distance and alignment (dot product with edge direction),
/// which together can be compared to uniquely determine the closest edge segment.
/// </summary>
public readonly struct SignedDistance
{
    public readonly double Distance;
    public readonly double Dot;

    /// <summary>
    /// Creates a SignedDistance with the minimum possible distance (effectively "unset").
    /// </summary>
    public SignedDistance() : this(double.NegativeInfinity, 0) { }

    /// <summary>
    /// Creates a SignedDistance with the given distance and dot values.
    /// </summary>
    /// <param name="dist">Signed distance to the edge.</param>
    /// <param name="d">Dot product with the edge direction (used for tie-breaking).</param>
    public SignedDistance(double dist, double d)
    {
        Distance = dist;
        Dot = d;
    }

    /// <summary>
    /// Comparison: a is "nearer" than b if |a.distance| &lt; |b.distance|,
    /// or distances are equal and a.dot &lt; b.dot.
    /// </summary>
    public static bool operator <(SignedDistance a, SignedDistance b)
    {
        double absA = Math.Abs(a.Distance);
        double absB = Math.Abs(b.Distance);
        return absA < absB || (absA == absB && a.Dot < b.Dot);
    }

    public static bool operator >(SignedDistance a, SignedDistance b)
    {
        double absA = Math.Abs(a.Distance);
        double absB = Math.Abs(b.Distance);
        return absA > absB || (absA == absB && a.Dot > b.Dot);
    }

    public static bool operator <=(SignedDistance a, SignedDistance b)
    {
        double absA = Math.Abs(a.Distance);
        double absB = Math.Abs(b.Distance);
        return absA < absB || (absA == absB && a.Dot <= b.Dot);
    }

    public static bool operator >=(SignedDistance a, SignedDistance b)
    {
        double absA = Math.Abs(a.Distance);
        double absB = Math.Abs(b.Distance);
        return absA > absB || (absA == absB && a.Dot >= b.Dot);
    }
}
