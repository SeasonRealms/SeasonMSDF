// Copyright (c) SeasonEngine and contributors.
// Licensed under the MIT License.
// https://github.com/SeasonRealms/SeasonMSDF

namespace Season.MSDF;

/// <summary>
/// A 2D image bitmap with N channels of float type. Pixel memory is managed by the class.
/// Mirrors msdfgen's Bitmap&lt;float, N&gt;.
/// </summary>
public class Bitmap
{
    private float[] _pixels;
    private int _w, _h;

    /// <summary>Bitmap width in pixels.</summary>
    public int Width => _w;

    /// <summary>Bitmap height in pixels.</summary>
    public int Height => _h;

    /// <summary>Number of channels per pixel.</summary>
    public int Channels { get; }

    /// <summary>Y-axis orientation of the bitmap.</summary>
    public YAxisOrientation YOrientation { get; set; }

    /// <summary>Creates an empty (0x0) bitmap.</summary>
    public Bitmap(int channels = 1)
    {
        _pixels = Array.Empty<float>();
        _w = 0;
        _h = 0;
        Channels = channels;
        YOrientation = YAxisDefaults.DEFAULT_ORIENTATION;
    }

    /// <summary>Creates a bitmap with the given dimensions.</summary>
    public Bitmap(int width, int height, int channels = 1,
        YAxisOrientation yOrientation = YAxisDefaults.DEFAULT_ORIENTATION)
    {
        _w = width;
        _h = height;
        Channels = channels;
        YOrientation = yOrientation;
        _pixels = new float[channels * width * height];
    }

    /// <summary>Copy constructor from a BitmapSection.</summary>
    public Bitmap(BitmapSection orig)
    {
        _w = orig.Width;
        _h = orig.Height;
        Channels = orig.Channels;
        YOrientation = orig.YOrientation;
        _pixels = new float[Channels * _w * _h];

        int rowLen = Channels * _w;
        for (int y = 0; y < _h; y++)
        {
            Array.Copy(orig.Data, orig.DataOffset + y * orig.RowStride,
                _pixels, y * rowLen, rowLen);
        }
    }

    /// <summary>Copy constructor.</summary>
    public Bitmap(Bitmap orig)
    {
        _w = orig._w;
        _h = orig._h;
        Channels = orig.Channels;
        YOrientation = orig.YOrientation;
        _pixels = new float[Channels * _w * _h];
        Array.Copy(orig._pixels, _pixels, _pixels.Length);
    }

    /// <summary>
    /// Returns a Span to the N channel values at pixel (x, y).
    /// </summary>
    public Span<float> this[int x, int y]
    {
        get
        {
            int idx = Channels * (_w * y + x);
            return _pixels.AsSpan(idx, Channels);
        }
    }

    /// <summary>
    /// Returns a ReadOnlySpan to the N channel values at pixel (x, y).
    /// </summary>
    public ReadOnlySpan<float> GetPixel(int x, int y)
    {
        int idx = Channels * (_w * y + x);
        return _pixels.AsSpan(idx, Channels);
    }

    /// <summary>Returns a BitmapSection covering the entire bitmap.</summary>
    public BitmapSection Section()
    {
        return new BitmapSection(_pixels, 0, _w, _h, Channels, Channels * _w, YOrientation);
    }

    /// <summary>Returns a BitmapSection covering the specified sub-rectangle (excluding xMax, yMax).</summary>
    public BitmapSection GetSection(int xMin, int yMin, int xMax, int yMax)
    {
        return new BitmapSection(_pixels,
            Channels * (_w * yMin + xMin),
            xMax - xMin, yMax - yMin,
            Channels,
            Channels * _w,
            YOrientation);
    }

    /// <summary>Returns a constant BitmapSection covering the specified sub-rectangle.</summary>
    public BitmapSection GetConstSection(int xMin, int yMin, int xMax, int yMax)
    {
        return GetSection(xMin, yMin, xMax, yMax);
    }

    /// <summary>Gets the raw pixel data array.</summary>
    public float[] GetRawData() => _pixels;

    /// <summary>Implicit conversion to BitmapSection (non-owning reference).</summary>
    public static implicit operator BitmapSection(Bitmap bitmap) => bitmap.Section();
}

/// <summary>
/// Non-owning reference to a rectangular section of a bitmap.
/// Mirrors msdfgen's BitmapSection&lt;float, N&gt;.
/// Used as the primary output parameter for generateSDF/generateMSDF/generateMTSDF.
/// </summary>
public struct BitmapSection
{
    internal readonly float[] Data;
    internal int DataOffset;

    /// <summary>Section width in pixels.</summary>
    public readonly int Width;

    /// <summary>Section height in pixels.</summary>
    public readonly int Height;

    /// <summary>Number of channels per pixel.</summary>
    public readonly int Channels;

    /// <summary>
    /// Difference between the beginnings of adjacent pixel rows as the number of float elements.
    /// Can be negative to represent a vertically flipped bitmap.
    /// </summary>
    public int RowStride;

    /// <summary>Y-axis orientation of the section.</summary>
    public YAxisOrientation YOrientation;

    /// <summary>Creates an empty section.</summary>
    public BitmapSection()
    {
        Data = Array.Empty<float>();
        DataOffset = 0;
        Width = 0;
        Height = 0;
        Channels = 1;
        RowStride = 0;
        YOrientation = YAxisDefaults.DEFAULT_ORIENTATION;
    }

    internal BitmapSection(float[] data, int offset, int width, int height,
        int channels, int rowStride, YAxisOrientation yOrientation)
    {
        Data = data;
        DataOffset = offset;
        Width = width;
        Height = height;
        Channels = channels;
        RowStride = rowStride;
        YOrientation = yOrientation;
    }

    /// <summary>
    /// Returns a ReadOnlySpan to the N channel values at pixel (x, y).
    /// </summary>
    public readonly ReadOnlySpan<float> this[int x, int y]
    {
        get
        {
            int idx = DataOffset + RowStride * y + Channels * x;
            return Data.AsSpan(idx, Channels);
        }
    }

    /// <summary>
    /// Returns a writable Span to the N channel values at pixel (x, y).
    /// </summary>
    public Span<float> Pixel(int x, int y)
    {
        int idx = DataOffset + RowStride * y + Channels * x;
        return Data.AsSpan(idx, Channels);
    }

    /// <summary>Returns a reference to a rectangular subsection (excluding xMax, yMax).</summary>
    public readonly BitmapSection GetSection(int xMin, int yMin, int xMax, int yMax)
    {
        return new BitmapSection(Data,
            DataOffset + RowStride * yMin + Channels * xMin,
            xMax - xMin, yMax - yMin,
            Channels,
            RowStride,
            YOrientation);
    }

    /// <summary>Returns a constant reference to a rectangular subsection (excluding xMax, yMax).</summary>
    public readonly BitmapSection GetConstSection(int xMin, int yMin, int xMax, int yMax)
    {
        return GetSection(xMin, yMin, xMax, yMax);
    }

    /// <summary>
    /// Makes sure that the section's Y-axis orientation matches the argument
    /// by potentially reordering its rows (flipping the row stride).
    /// </summary>
    public void Reorient(YAxisOrientation newYAxisOrientation)
    {
        if (YOrientation != newYAxisOrientation)
        {
            // Move the start pointer to the last row and negate stride
            DataOffset += RowStride * (Height - 1);
            RowStride = -RowStride;
            YOrientation = newYAxisOrientation;
        }
    }
}
