//Apache2, 2017-present, WinterDev
//Extracted from Typeface_Extensions.cs

using System;
using Typography.OpenFont.CFF;

namespace Typography.OpenFont
{
    class CffBoundFinder : IGlyphTranslator
    {
        float _minX, _maxX, _minY, _maxY;
        float _curX, _curY;
        float _latestMove_X, _latestMove_Y;
        /// <summary>
        /// curve flatten steps
        /// </summary>
        int _nsteps = 3;
        bool _contourOpen = false;
        bool _first_eval = true;

        public CffBoundFinder()
        {
        }

        public void Reset()
        {
            _curX = _curY = _latestMove_X = _latestMove_Y = 0;
            _minX = _minY = float.MaxValue;
            _maxX = _maxY = float.MinValue;
            _first_eval = true;
            _contourOpen = false;
        }

        public void BeginRead(int contourCount)
        {
        }

        public void EndRead()
        {
        }

        public void CloseContour()
        {
            _contourOpen = false;
            _curX = _latestMove_X;
            _curY = _latestMove_Y;
        }

        public void Curve3(float x1, float y1, float x2, float y2)
        {
            float eachstep = (float)1 / _nsteps;
            float t = eachstep;

            for (int n = 1; n < _nsteps; ++n)
            {
                float c = 1.0f - t;
                UpdateMinMax(
                     (c * c * _curX) + (2 * t * c * x1) + (t * t * x2),
                     (c * c * _curY) + (2 * t * c * y1) + (t * t * y2));
                t += eachstep;
            }

            UpdateMinMax(
                _curX = x2,
                _curY = y2);

            _contourOpen = true;
        }

        public void Curve4(float x1, float y1, float x2, float y2, float x3, float y3)
        {
            float eachstep = (float)1 / _nsteps;
            float t = eachstep;

            for (int n = 1; n < _nsteps; ++n)
            {
                float c = 1.0f - t;
                UpdateMinMax(
                    (_curX * c * c * c) + (x1 * 3 * t * c * c) + (x2 * 3 * t * t * c) + x3 * t * t * t,
                    (_curY * c * c * c) + (y1 * 3 * t * c * c) + (y2 * 3 * t * t * c) + y3 * t * t * t);
                t += eachstep;
            }

            UpdateMinMax(
                _curX = x3,
                _curY = y3);

            _contourOpen = true;
        }

        public void LineTo(float x1, float y1)
        {
            UpdateMinMax(
                _curX = x1,
                _curY = y1);

            _contourOpen = true;
        }

        public void MoveTo(float x0, float y0)
        {
            if (_contourOpen)
            {
                CloseContour();
            }

            UpdateMinMax(
                _curX = x0,
                _curY = y0);
        }

        void UpdateMinMax(float x0, float y0)
        {
            if (_first_eval)
            {
                if (x0 < _minX) { _minX = x0; }
                if (x0 > _maxX) { _maxX = x0; }
                if (y0 < _minY) { _minY = y0; }
                if (y0 > _maxY) { _maxY = y0; }
                _first_eval = false;
            }
            else
            {
                if (x0 < _minX) { _minX = x0; }
                else if (x0 > _maxX) { _maxX = x0; }
                if (y0 < _minY) { _minY = y0; }
                else if (y0 > _maxY) { _maxY = y0; }
            }
        }

        public Bounds GetResultBounds()
        {
            return new Bounds(
                (short)Math.Floor(_minX),
                (short)Math.Floor(_minY),
                (short)Math.Ceiling(_maxX),
                (short)Math.Ceiling(_maxY));
        }
    }

    partial class Typeface
    {
        public void UpdateAllCffGlyphBounds()
        {
            if (IsCffFont && !_evalCffGlyphBounds)
            {
                int j = GlyphCount;
                CffEvaluationEngine evalEngine = new CffEvaluationEngine();
                CffBoundFinder boundFinder = new CffBoundFinder();
                for (ushort i = 0; i < j; ++i)
                {
                    Glyph g = GetGlyph(i);
                    boundFinder.Reset();
                    evalEngine.Run(boundFinder, g._cff1GlyphData.GlyphInstructions);
                    g.Bounds = boundFinder.GetResultBounds();
                }
                _evalCffGlyphBounds = true;
            }
        }
    }
}
