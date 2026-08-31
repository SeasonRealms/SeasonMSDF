// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Linear transformation of signed distance values.
/// Mirrors msdfgen's DistanceMapping.h / DistanceMapping.cpp.
/// </summary>
public class DistanceMapping
{
    /// <summary>
    /// Explicitly designates a value as a distance delta rather than an absolute distance.
    /// </summary>
    public readonly struct Delta
    {
        public readonly double Value;

        public Delta(double distanceDelta)
        {
            Value = distanceDelta;
        }

        public static implicit operator double(Delta d) => d.Value;
        public static implicit operator Delta(double value) => new(value);
    }

    /// <summary>
    /// Creates a DistanceMapping from the inverse of a Range (used for configuring output).
    /// </summary>
    public static DistanceMapping Inverse(Range range)
    {
        double rangeWidth = range.Upper - range.Lower;
        return new DistanceMapping(rangeWidth, range.Lower / (rangeWidth != 0 ? rangeWidth : 1));
    }

    private readonly double _scale;
    private readonly double _translate;

    /// <summary>Creates an identity mapping (scale=1, translate=0).</summary>
    public DistanceMapping()
    {
        _scale = 1;
        _translate = 0;
    }

    /// <summary>Creates a distance mapping from a Range (maps to [0, 1]).</summary>
    public DistanceMapping(Range range)
    {
        _scale = 1 / (range.Upper - range.Lower);
        _translate = -range.Lower;
    }

    private DistanceMapping(double scale, double translate)
    {
        _scale = scale;
        _translate = translate;
    }

    /// <summary>Maps an absolute distance value.</summary>
    public double Map(double d)
    {
        return _scale * (d + _translate);
    }

    /// <summary>Maps a distance delta value (translation is not applied).</summary>
    public double Map(Delta d)
    {
        return _scale * d.Value;
    }

    /// <summary>Returns the inverse distance mapping.</summary>
    public DistanceMapping Inverse()
    {
        return new DistanceMapping(1 / _scale, -_scale * _translate);
    }

    /// <summary>Operator overload for mapping absolute distance values.</summary>
    public double this[double d] => Map(d);

    /// <summary>Operator overload for mapping distance deltas.</summary>
    public double this[Delta d] => Map(d);
}
