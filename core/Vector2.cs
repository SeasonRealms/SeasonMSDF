// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// A 2-dimensional euclidean floating-point vector.
/// Uses double precision to match msdfgen's Vector2.
/// </summary>
public struct Vector2
{
    public double X, Y;

    /// <summary>Creates a vector with both components set to the same value.</summary>
    public Vector2(double val = 0)
    {
        X = val;
        Y = val;
    }

    /// <summary>Creates a vector with the given components.</summary>
    public Vector2(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Sets the vector to zero.</summary>
    public void Reset()
    {
        X = 0;
        Y = 0;
    }

    /// <summary>Sets individual elements of the vector.</summary>
    public void Set(double newX, double newY)
    {
        X = newX;
        Y = newY;
    }

    /// <summary>Returns the vector's squared length.</summary>
    public readonly double SquaredLength()
    {
        return X * X + Y * Y;
    }

    /// <summary>Returns the vector's length.</summary>
    public readonly double Length()
    {
        return Math.Sqrt(X * X + Y * Y);
    }

    /// <summary>
    /// Returns the normalized vector - one that has the same direction but unit length.
    /// </summary>
    /// <param name="allowZero">If true, returns (0,1) for zero vector instead of (0,0).</param>
    public readonly Vector2 Normalize(bool allowZero = false)
    {
        double len = Length();
        if (len != 0)
            return new Vector2(X / len, Y / len);
        return new Vector2(0, !allowZero ? 0 : 1);
    }

    /// <summary>
    /// Returns a vector with the same length that is orthogonal to this one.
    /// </summary>
    /// <param name="polarity">If true, returns (-Y, X); if false, returns (Y, -X).</param>
    public readonly Vector2 GetOrthogonal(bool polarity = true)
    {
        return polarity ? new Vector2(-Y, X) : new Vector2(Y, -X);
    }

    /// <summary>
    /// Returns a vector with unit length that is orthogonal to this one.
    /// </summary>
    /// <param name="polarity">If true, returns (-Y/len, X/len); if false, returns (Y/len, -X/len).</param>
    /// <param name="allowZero">If true, returns a unit orthogonal for zero vector instead of (0,0).</param>
    public readonly Vector2 GetOrthonormal(bool polarity = true, bool allowZero = false)
    {
        double len = Length();
        if (len != 0)
            return polarity ? new Vector2(-Y / len, X / len) : new Vector2(Y / len, -X / len);
        return polarity ? new Vector2(0, !allowZero ? 0 : 1) : new Vector2(0, !allowZero ? 0 : -1);
    }

    /// <summary>Returns true if the vector is non-zero (at least one component is non-zero).</summary>
    public readonly bool IsNonZero => X != 0 || Y != 0;

    // --- Operators ---

    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.X * b.X, a.Y * b.Y);
    public static Vector2 operator /(Vector2 a, Vector2 b) => new(a.X / b.X, a.Y / b.Y);

    public static Vector2 operator *(Vector2 a, double value) => new(a.X * value, a.Y * value);
    public static Vector2 operator /(Vector2 a, double value) => new(a.X / value, a.Y / value);
    public static Vector2 operator *(double value, Vector2 a) => new(value * a.X, value * a.Y);
    public static Vector2 operator /(double value, Vector2 a) => new(value / a.X, value / a.Y);

    public static Vector2 operator +(Vector2 v) => v;
    public static Vector2 operator -(Vector2 v) => new(-v.X, -v.Y);

    public static bool operator ==(Vector2 a, Vector2 b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(Vector2 a, Vector2 b) => a.X != b.X || a.Y != b.Y;

    public override readonly bool Equals(object? obj) => obj is Vector2 v && this == v;
    public override readonly int GetHashCode() => HashCode.Combine(X, Y);
    public override readonly string ToString() => $"({X}, {Y})";
}

/// <summary>
/// Free-standing vector math functions mirroring msdfgen's Vector2.hpp.
/// </summary>
public static class Vector2Utils
{
    /// <summary>Dot product of two vectors.</summary>
    public static double DotProduct(Vector2 a, Vector2 b)
    {
        return a.X * b.X + a.Y * b.Y;
    }

    /// <summary>A special version of the cross product for 2D vectors (returns scalar value).</summary>
    public static double CrossProduct(Vector2 a, Vector2 b)
    {
        return a.X * b.Y - a.Y * b.X;
    }
}
