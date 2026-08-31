// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Container for a single edge of dynamic type.
/// Provides value semantics with deep copy on assignment.
/// Mirrors msdfgen's EdgeHolder.h / EdgeHolder.cpp.
/// </summary>
public class EdgeHolder
{
    /// <summary>The underlying edge segment.</summary>
    public EdgeSegment? EdgeSegment { get; set; }

    /// <summary>Swaps the edges held by a and b.</summary>
    public static void Swap(EdgeHolder a, EdgeHolder b)
    {
        var tmp = a.EdgeSegment;
        a.EdgeSegment = b.EdgeSegment;
        b.EdgeSegment = tmp;
    }

    /// <summary>Creates an empty edge holder.</summary>
    public EdgeHolder()
    {
        EdgeSegment = null;
    }

    /// <summary>Creates an edge holder from an existing edge segment.</summary>
    public EdgeHolder(EdgeSegment? segment)
    {
        EdgeSegment = segment;
    }

    /// <summary>Creates a linear edge from two points.</summary>
    public EdgeHolder(Vector2 p0, Vector2 p1, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        EdgeSegment = EdgeSegment.Create(p0, p1, edgeColor);
    }

    /// <summary>Creates a quadratic edge from three points.</summary>
    public EdgeHolder(Vector2 p0, Vector2 p1, Vector2 p2, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        EdgeSegment = EdgeSegment.Create(p0, p1, p2, edgeColor);
    }

    /// <summary>Creates a cubic edge from four points.</summary>
    public EdgeHolder(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, EdgeColor edgeColor = EdgeColor.WHITE)
    {
        EdgeSegment = EdgeSegment.Create(p0, p1, p2, p3, edgeColor);
    }

    /// <summary>Copy constructor - performs deep clone of the edge segment.</summary>
    public EdgeHolder(EdgeHolder orig)
    {
        EdgeSegment = orig.EdgeSegment?.Clone();
    }

    /// <summary>Implicit conversion to EdgeSegment.</summary>
    public static implicit operator EdgeSegment?(EdgeHolder holder) => holder.EdgeSegment;
}
