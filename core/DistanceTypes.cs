// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>Triple of signed distances for multi-channel distance field output.</summary>
public struct MultiDistance
{
    public double R, G, B;

    public MultiDistance(double r, double g, double b)
    {
        R = r;
        G = g;
        B = b;
    }

    public override readonly string ToString() => $"MultiDistance(R={R}, G={G}, B={B})";
}

/// <summary>
/// Extended multi-channel distance with a fourth alpha channel for true distance.
/// Used by MTSDF (Multi-channel + True Signed Distance Field).
/// </summary>
public struct MultiAndTrueDistance
{
    public double R, G, B, A;

    public MultiAndTrueDistance(double r, double g, double b, double a)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public override readonly string ToString() => $"MultiAndTrueDistance(R={R}, G={G}, B={B}, A={A})";
}
