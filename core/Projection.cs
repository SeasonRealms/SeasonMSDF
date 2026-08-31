// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// A transformation from shape coordinates to pixel coordinates.
/// Mirrors msdfgen's Projection.h / Projection.cpp.
/// </summary>
public class Projection
{
    private Vector2 _scale;
    private Vector2 _translate;

    /// <summary>Creates an identity projection (scale=1, translate=0).</summary>
    public Projection()
    {
        _scale = new Vector2(1);
        _translate = new Vector2(0);
    }

    /// <summary>Creates a projection with the given scale and translation.</summary>
    public Projection(Vector2 scale, Vector2 translate)
    {
        _scale = scale;
        _translate = translate;
    }

    /// <summary>Copy constructor.</summary>
    public Projection(Projection other)
    {
        _scale = other._scale;
        _translate = other._translate;
    }

    /// <summary>Converts the shape coordinate to pixel coordinate.</summary>
    public Vector2 Project(Vector2 coord)
    {
        return _scale * (coord + _translate);
    }

    /// <summary>Converts the pixel coordinate to shape coordinate.</summary>
    public Vector2 Unproject(Vector2 coord)
    {
        return coord / _scale - _translate;
    }

    /// <summary>Converts the vector to pixel coordinate space.</summary>
    public Vector2 ProjectVector(Vector2 vector)
    {
        return _scale * vector;
    }

    /// <summary>Converts the vector from pixel coordinate space.</summary>
    public Vector2 UnprojectVector(Vector2 vector)
    {
        return vector / _scale;
    }

    /// <summary>Converts the X-coordinate from shape to pixel coordinate space.</summary>
    public double ProjectX(double x)
    {
        return _scale.X * (x + _translate.X);
    }

    /// <summary>Converts the Y-coordinate from shape to pixel coordinate space.</summary>
    public double ProjectY(double y)
    {
        return _scale.Y * (y + _translate.Y);
    }

    /// <summary>Converts the X-coordinate from pixel to shape coordinate space.</summary>
    public double UnprojectX(double x)
    {
        return x / _scale.X - _translate.X;
    }

    /// <summary>Converts the Y-coordinate from pixel to shape coordinate space.</summary>
    public double UnprojectY(double y)
    {
        return y / _scale.Y - _translate.Y;
    }
}
