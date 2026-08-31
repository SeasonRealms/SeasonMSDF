// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// Full signed distance field transformation specifies both spatial transformation (Projection)
/// as well as distance value transformation (DistanceMapping).
/// Mirrors msdfgen's SDFTransformation.h.
/// </summary>
public class SDFTransformation : Projection
{
    /// <summary>The distance value mapping component.</summary>
    public DistanceMapping DistanceMapping;

    /// <summary>Creates a default SDF transformation.</summary>
    public SDFTransformation()
    {
        DistanceMapping = new DistanceMapping();
    }

    /// <summary>Creates an SDF transformation from a projection and distance mapping.</summary>
    public SDFTransformation(Projection projection, DistanceMapping distanceMapping)
        : base(projection)
    {
        DistanceMapping = distanceMapping;
    }
}
