// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Arithmetic utility functions mirroring msdfgen's arithmetics.hpp.
/// </summary>
public static class Arithmetic
{
    /// <summary>Returns the smaller of the arguments.</summary>
    public static double Min(double a, double b) => b < a ? b : a;

    /// <summary>Returns the larger of the arguments.</summary>
    public static double Max(double a, double b) => a < b ? b : a;

    /// <summary>Returns the middle out of three values.</summary>
    public static double Median(double a, double b, double c)
    {
        return Max(Min(a, b), Min(Max(a, b), c));
    }

    /// <summary>Returns the weighted average of a and b (linear interpolation).</summary>
    public static double Mix(double a, double b, double weight)
    {
        return (1 - weight) * a + weight * b;
    }

    /// <summary>Returns the weighted average of two vectors (linear interpolation).</summary>
    public static Vector2 Mix(Vector2 a, Vector2 b, double weight)
    {
        return (1 - weight) * a + weight * b;
    }

    /// <summary>Returns the weighted average of two vectors using a vector weight.</summary>
    public static Vector2 Mix(Vector2 a, Vector2 b, Vector2 weight)
    {
        return new Vector2(
            (1 - weight.X) * a.X + weight.X * b.X,
            (1 - weight.Y) * a.Y + weight.Y * b.Y);
    }

    /// <summary>Clamps the number to the interval from 0 to 1.</summary>
    public static double Clamp(double n)
    {
        return n >= 0 && n <= 1 ? n : (n > 0 ? 1.0 : 0.0);
    }

    /// <summary>Clamps the number to the interval from 0 to b.</summary>
    public static double Clamp(double n, double b)
    {
        return n >= 0 && n <= b ? n : (n > 0 ? b : 0.0);
    }

    /// <summary>Clamps the number to the interval from a to b.</summary>
    public static double Clamp(double n, double a, double b)
    {
        return n >= a && n <= b ? n : n < a ? a : b;
    }

    /// <summary>Returns 1 for positive values, -1 for negative values, and 0 for zero.</summary>
    public static int Sign(double n)
    {
        return (0 < n ? 1 : 0) - (n < 0 ? 1 : 0);
    }

    /// <summary>Returns 1 for non-negative values and -1 for negative values.</summary>
    public static int NonZeroSign(double n)
    {
        return 2 * (n > 0 ? 1 : 0) - 1;
    }
}
