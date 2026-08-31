// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Fill rule dictates how intersection total is interpreted during rasterization.
/// </summary>
public enum FillRule
{
    /// <summary>Non-zero winding rule.</summary>
    FILL_NONZERO,
    /// <summary>Even-odd rule.</summary>
    FILL_ODD,
    /// <summary>Positive winding only.</summary>
    FILL_POSITIVE,
    /// <summary>Negative winding only.</summary>
    FILL_NEGATIVE
}

/// <summary>Resolves the number of intersections into a binary fill value based on fill rule.</summary>
public static class FillRuleInterpreter
{
    public static bool InterpretFillRule(int intersections, FillRule fillRule)
    {
        return fillRule switch
        {
            FillRule.FILL_NONZERO => intersections != 0,
            FillRule.FILL_ODD => (intersections & 1) != 0,
            FillRule.FILL_POSITIVE => intersections > 0,
            FillRule.FILL_NEGATIVE => intersections < 0,
            _ => false
        };
    }
}

/// <summary>
/// Represents a horizontal scanline intersecting a shape.
/// Mirrors msdfgen's Scanline.h / Scanline.cpp.
/// </summary>
public class Scanline
{
    /// <summary>An intersection with the scanline.</summary>
    public struct Intersection
    {
        /// <summary>X coordinate of the intersection.</summary>
        public double X;

        /// <summary>Normalized Y direction of the oriented edge at the point of intersection.</summary>
        public int Direction;
    }

    /// <summary>
    /// Computes the overlapping area between two scanlines in the interval [xFrom, xTo].
    /// </summary>
    public static double Overlap(Scanline a, Scanline b, double xFrom, double xTo, FillRule fillRule)
    {
        double total = 0;
        bool aInside = false, bInside = false;
        int ai = 0, bi = 0;
        double ax = a._intersections.Count > 0 ? a._intersections[ai].X : xTo;
        double bx = b._intersections.Count > 0 ? b._intersections[bi].X : xTo;

        // Skip intersections before xFrom
        while (ax < xFrom || bx < xFrom)
        {
            double xNext = Arithmetic.Min(ax, bx);
            if (ax == xNext && ai < a._intersections.Count)
            {
                aInside = FillRuleInterpreter.InterpretFillRule(a._intersections[ai].Direction, fillRule);
                ax = ++ai < a._intersections.Count ? a._intersections[ai].X : xTo;
            }
            if (bx == xNext && bi < b._intersections.Count)
            {
                bInside = FillRuleInterpreter.InterpretFillRule(b._intersections[bi].Direction, fillRule);
                bx = ++bi < b._intersections.Count ? b._intersections[bi].X : xTo;
            }
        }

        double x = xFrom;
        while (ax < xTo || bx < xTo)
        {
            double xNext = Arithmetic.Min(ax, bx);
            if (aInside == bInside)
                total += xNext - x;
            if (ax == xNext && ai < a._intersections.Count)
            {
                aInside = FillRuleInterpreter.InterpretFillRule(a._intersections[ai].Direction, fillRule);
                ax = ++ai < a._intersections.Count ? a._intersections[ai].X : xTo;
            }
            if (bx == xNext && bi < b._intersections.Count)
            {
                bInside = FillRuleInterpreter.InterpretFillRule(b._intersections[bi].Direction, fillRule);
                bx = ++bi < b._intersections.Count ? b._intersections[bi].X : xTo;
            }
            x = xNext;
        }

        if (aInside == bInside)
            total += xTo - x;

        return total;
    }

    private List<Intersection> _intersections;
    private int _lastIndex;

    /// <summary>Creates an empty scanline.</summary>
    public Scanline()
    {
        _intersections = new List<Intersection>();
        _lastIndex = 0;
    }

    /// <summary>Populates the intersection list and preprocesses it.</summary>
    public void SetIntersections(List<Intersection> intersections)
    {
        _intersections = intersections;
        Preprocess();
    }

    /// <summary>Populates the intersection list (moved from the argument) and preprocesses it.</summary>
    public void SetIntersections(List<Intersection> intersections, bool takeOwnership)
    {
        _intersections = intersections; // In C#, List is a reference type, so this is effectively a move
        Preprocess();
    }

    /// <summary>Returns the number of intersections left of x.</summary>
    public int CountIntersections(double x)
    {
        return MoveTo(x) + 1;
    }

    /// <summary>Returns the total sign of intersections left of x.</summary>
    public int SumIntersections(double x)
    {
        int index = MoveTo(x);
        if (index >= 0)
            return _intersections[index].Direction;
        return 0;
    }

    /// <summary>Decides whether the scanline is filled at x based on fill rule.</summary>
    public bool Filled(double x, FillRule fillRule)
    {
        return FillRuleInterpreter.InterpretFillRule(SumIntersections(x), fillRule);
    }

    private static int CompareIntersections(Intersection a, Intersection b)
    {
        return Arithmetic.Sign(a.X - b.X);
    }

    private void Preprocess()
    {
        _lastIndex = 0;
        if (_intersections.Count > 0)
        {
            _intersections.Sort((a, b) => CompareIntersections(a, b));
            int totalDirection = 0;
            for (int i = 0; i < _intersections.Count; i++)
            {
                totalDirection += _intersections[i].Direction;
                var intersection = _intersections[i];
                intersection.Direction = totalDirection;
                _intersections[i] = intersection;
            }
        }
    }

    private int MoveTo(double x)
    {
        if (_intersections.Count == 0)
            return -1;

        int index = _lastIndex;
        if (x < _intersections[index].X)
        {
            do
            {
                if (index == 0)
                {
                    _lastIndex = 0;
                    return -1;
                }
                --index;
            } while (x < _intersections[index].X);
        }
        else
        {
            while (index < _intersections.Count - 1 && x >= _intersections[index + 1].X)
                ++index;
        }
        _lastIndex = index;
        return index;
    }
}
