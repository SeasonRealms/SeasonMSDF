// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Adapts Typography.OpenFont's IGlyphTranslator to build msdfgen Shape objects.
/// Mirrors msdfgen's ftMoveTo / ftLineTo / ftConicTo / ftCubicTo callbacks
/// from import-font.cpp, connecting the TrueType/CFF glyph decomposition to
/// the msdfgen Shape / Contour / EdgeSegment geometry pipeline.
/// </summary>
public class GlyphShapeBuilder : IGlyphTranslator
{
    private Shape _shape;
    private Contour _contour;
    private Vector2 _position;
    private Vector2 _contourStart;

    public GlyphShapeBuilder()
    {
        _shape = new Shape();
        _contour = null!;
        _position = new Vector2();
        _contourStart = new Vector2();
    }

    /// <summary>Returns the built Shape.</summary>
    public Shape Shape => _shape;

    /// <summary>Called when glyph reading begins. Clears the shape.</summary>
    public void BeginRead(int contourCount)
    {
        _shape.Contours.Clear();
        _shape.InverseYAxis = false;
        _contour = null!;
        _contourStart = new Vector2();
    }

    /// <summary>Called when glyph reading ends.</summary>
    public void EndRead()
    {
    }

    /// <summary>
    /// Starts a new contour at the given position.
    /// Mirrors msdfgen's ftMoveTo: reuses an empty existing contour,
    /// otherwise creates a new one.
    /// </summary>
    public void MoveTo(float x0, float y0)
    {
        if (_contour != null && _contour.Edges.Count == 0)
        {
            // Reuse the empty contour — handles consecutive MoveTo calls
            // (matching msdfgen behavior)
            _position = new Vector2(x0, y0);
            _contourStart = _position;
            return;
        }
        _contour = _shape.AddContour();
        _position = new Vector2(x0, y0);
        _contourStart = _position;
    }

    /// <summary>
    /// Adds a line segment from the current position to (x1, y1).
    /// Mirrors msdfgen's ftLineTo: skips zero-length edges.
    /// </summary>
    public void LineTo(float x1, float y1)
    {
        var endpoint = new Vector2(x1, y1);
        if (endpoint != _position)
        {
            _contour.AddEdge(new EdgeHolder(_position, endpoint));
            _position = endpoint;
        }
    }

    /// <summary>
    /// Adds a quadratic Bézier curve from the current position to (x2, y2)
    /// with control point (x1, y1).
    /// Mirrors msdfgen's ftConicTo: skips zero-length edges.
    /// </summary>
    public void Curve3(float x1, float y1, float x2, float y2)
    {
        var endpoint = new Vector2(x2, y2);
        if (endpoint != _position)
        {
            _contour.AddEdge(new EdgeHolder(_position, new Vector2(x1, y1), endpoint));
            _position = endpoint;
        }
    }

    /// <summary>
    /// Adds a cubic Bézier curve from the current position to (x3, y3)
    /// with control points (x1, y1) and (x2, y2).
    /// Mirrors msdfgen's ftCubicTo: skips degenerate curves where both
    /// control points are collinear with the endpoint.
    /// </summary>
    public void Curve4(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        var endpoint = new Vector2(x3, y3);
        var c1 = new Vector2(x1, y1);
        var c2 = new Vector2(x2, y2);
        // Matching msdfgen's ftCubicTo: skip if endpoint unchanged AND
        // both control points are collinear with the endpoint
        if (endpoint != _position
            || Vector2Utils.CrossProduct(c1 - endpoint, c2 - endpoint) != 0)
        {
            _contour.AddEdge(new EdgeHolder(_position, c1, c2, endpoint));
            _position = endpoint;
        }
    }

    /// <summary>
    /// Closes the current contour.
    /// Unlike the native FreeType callback path, Typography.OpenFont does not
    /// guarantee an explicit closing edge back to the contour start point.
    /// Add the missing closing line only when the contour has geometry and
    /// its current endpoint is different from the recorded start point.
    /// </summary>
    public void CloseContour()
    {
        if (_contour == null || _contour.Edges.Count == 0)
            return;

        if (_position != _contourStart)
        {
            _contour.AddEdge(new EdgeHolder(_position, _contourStart));
            _position = _contourStart;
        }
    }
}
