// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// For curves a, b converging at P = a-&gt;point(1) = b-&gt;point(0) with the same
/// (opposite) direction, determines the relative ordering in which they exit P.
/// Mirrors msdfgen's convergent-curve-ordering.h / convergent-curve-ordering.cpp.
/// </summary>
public static class ConvergentCurveOrdering
{
    private static void SimplifyDegenerateCurve(Span<Vector2> controlPoints, ref int order)
    {
        if (order == 3 && (controlPoints[1] == controlPoints[0] || controlPoints[1] == controlPoints[3])
            && (controlPoints[2] == controlPoints[0] || controlPoints[2] == controlPoints[3]))
        {
            controlPoints[1] = controlPoints[3];
            order = 1;
        }
        if (order == 2 && (controlPoints[1] == controlPoints[0] || controlPoints[1] == controlPoints[2]))
        {
            controlPoints[1] = controlPoints[2];
            order = 1;
        }
        if (order == 1 && controlPoints[0] == controlPoints[1])
            order = 0;
    }

    private static int convergentCurveOrderingInternal(Vector2[] controlPoints, int cornerOffset,
        int controlPointsBefore, int controlPointsAfter)
    {
        if (!(controlPointsBefore > 0 && controlPointsAfter > 0))
            return 0;

        Vector2 a1, a2, a3, b1, b2, b3;
        a1 = controlPoints[cornerOffset - 1] - controlPoints[cornerOffset];
        b1 = controlPoints[cornerOffset + 1] - controlPoints[cornerOffset];

        a2 = default; a3 = default; b2 = default; b3 = default;

        if (controlPointsBefore >= 2)
            a2 = controlPoints[cornerOffset - 2] - controlPoints[cornerOffset - 1] - a1;
        if (controlPointsAfter >= 2)
            b2 = controlPoints[cornerOffset + 2] - controlPoints[cornerOffset + 1] - b1;
        if (controlPointsBefore >= 3)
        {
            a3 = controlPoints[cornerOffset - 3] - controlPoints[cornerOffset - 2]
                - (controlPoints[cornerOffset - 2] - controlPoints[cornerOffset - 1]) - a2;
            a2 *= 3;
        }
        if (controlPointsAfter >= 3)
        {
            b3 = controlPoints[cornerOffset + 3] - controlPoints[cornerOffset + 2]
                - (controlPoints[cornerOffset + 2] - controlPoints[cornerOffset + 1]) - b2;
            b2 *= 3;
        }
        a1 *= controlPointsBefore;
        b1 *= controlPointsAfter;

        // Non-degenerate case
        if (a1.IsNonZero && b1.IsNonZero)
        {
            double aLen = a1.Length();
            double bLen = b1.Length();
            // Third derivative
            double d = aLen * Vector2Utils.CrossProduct(a1, b2) + bLen * Vector2Utils.CrossProduct(a2, b1);
            if (d != 0) return Arithmetic.Sign(d);
            // Fourth derivative
            d = aLen * aLen * Vector2Utils.CrossProduct(a1, b3)
                + aLen * bLen * Vector2Utils.CrossProduct(a2, b2)
                + bLen * bLen * Vector2Utils.CrossProduct(a3, b1);
            if (d != 0) return Arithmetic.Sign(d);
            // Fifth derivative
            d = aLen * Vector2Utils.CrossProduct(a2, b3) + bLen * Vector2Utils.CrossProduct(a3, b2);
            if (d != 0) return Arithmetic.Sign(d);
            // Sixth derivative
            return Arithmetic.Sign(Vector2Utils.CrossProduct(a3, b3));
        }

        // Degenerate curve after corner
        int s = 1;
        if (a1.IsNonZero) // !b1
        {
            b1 = a1;
            a1 = b2;
            b2 = a2;
            a2 = a1;
            a1 = b3;
            b3 = a3;
            a3 = a1;
            s = -1;
        }
        // Degenerate curve before corner
        if (b1.IsNonZero) // !a1
        {
            double d = Vector2Utils.CrossProduct(a3, b1);
            if (d != 0) return s * Arithmetic.Sign(d);
            d = Vector2Utils.CrossProduct(a2, b2);
            if (d != 0) return s * Arithmetic.Sign(d);
            d = Vector2Utils.CrossProduct(a3, b2);
            if (d != 0) return s * Arithmetic.Sign(d);
            d = Vector2Utils.CrossProduct(a2, b3);
            if (d != 0) return s * Arithmetic.Sign(d);
            return s * Arithmetic.Sign(Vector2Utils.CrossProduct(a3, b3));
        }

        // Degenerate on both sides
        {
            double d = Math.Sqrt(a2.SquaredLength()) * Vector2Utils.CrossProduct(a2, b3)
                + Math.Sqrt(b2.SquaredLength()) * Vector2Utils.CrossProduct(a3, b2);
            if (d != 0) return Arithmetic.Sign(d);
            return Arithmetic.Sign(Vector2Utils.CrossProduct(a3, b3));
        }
    }

    /// <summary>
    /// Determines the relative ordering of two convergent curves at their junction point.
    /// </summary>
    public static int Compute(EdgeSegment a, EdgeSegment b)
    {
        Vector2[] controlPoints = new Vector2[12];
        int cornerOffset = 4;
        Vector2[] aCpTemp = new Vector2[4];
        int aOrder = a.Type();
        int bOrder = b.Type();

        if (!(aOrder >= 1 && aOrder <= 3 && bOrder >= 1 && bOrder <= 3))
            return 0;

        Vector2[] aCp = a.ControlPoints();
        Vector2[] bCp = b.ControlPoints();

        for (int i = 0; i <= aOrder; ++i)
            aCpTemp[i] = aCp[i];
        for (int i = 0; i <= bOrder; ++i)
            controlPoints[cornerOffset + i] = bCp[i];

        if (aCpTemp[aOrder] != controlPoints[cornerOffset])
            return 0;

        SimplifyDegenerateCurve(aCpTemp, ref aOrder);
        SimplifyDegenerateCurve(controlPoints.AsSpan(cornerOffset), ref bOrder);

        // Copy simplified back
        for (int i = 0; i < aOrder; ++i)
            controlPoints[cornerOffset - aOrder + i] = aCpTemp[i];

        // Copy b control points back to array (after corner)
        // They're already in controlPoints at cornerOffset

        return convergentCurveOrderingInternal(controlPoints, cornerOffset, aOrder, bOrder);
    }
}
