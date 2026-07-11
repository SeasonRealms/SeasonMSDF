//MIT, 2016-present, WinterDev
//MIT, 2015, Michael Popoloski
//FTL, 3-clauses BSD, FreeType project
//-----------------------------------------------------

using System;
using System.Numerics;

namespace Typography.OpenFont
{
    //https://en.wikipedia.org/wiki/B%C3%A9zier_curve
    //--------------------
    //Line, has 2 points..
    //  (x0,y0) begin point
    //  (x1,y1) end point
    //--------------------
    //Curve3 (Quadratic Bézier curves), has 3 points
    //  (x0,y0)  begin point
    //  (x1,y1)  1st control point
    //  (x2,y2)  end point
    //--------------------
    //Curve4 (Cubic  Bézier curves), has 4 points
    //  (x0,y0)  begin point
    //  (x1,y1)  1st control point
    //  (x2,y2)  2nd control point
    //  (x3,y3)  end point
    //--------------------
    //please note that TrueType font
    //compose of Quadractic Bezier Curve ***
    //---------------------
    public interface IGlyphTranslator
    {
        /// <summary>
        /// begin read a glyph
        /// </summary>
        void BeginRead(int contourCount);
        /// <summary>
        /// end read a glyph
        /// </summary>
        void EndRead();
        /// <summary>
        /// set CURRENT pen position to (x0,y0) And set the position as latest MOVETO position
        /// </summary>
        void MoveTo(float x0, float y0);
        /// <summary>
        /// add line,begin from CURRENT pen position to (x1,y1) then set (x1,y1) as CURRENT pen position
        /// </summary>
        void LineTo(float x1, float y1);
        /// <summary>
        /// add Quadratic Bézier curve,begin from CURRENT pen pos, to (x2,y2), then set (x2,y2) as CURRENT pen pos
        /// </summary>
        void Curve3(float x1, float y1, float x2, float y2);
        /// <summary>
        /// add Cubic Bézier curve,begin from CURRENT pen pos, to (x3,y3), then set (x3,y3) as CURRENT pen pos
        /// </summary>
        void Curve4(float x1, float y1, float x2, float y2, float x3, float y3);
        /// <summary>
        /// close current contour, create line from CURRENT pen position to latest MOVETO position
        /// </summary>
        void CloseContour();
    }

    public static class IGlyphReaderExtensions
    {
        //for TrueType Font
        public static void Read(this IGlyphTranslator tx, GlyphPointF[] glyphPoints, ushort[] contourEndPoints, float scale = 1)
        {
            if (glyphPoints == null || contourEndPoints == null)
            {
                return;
            }

            int startContour = 0;
            int cpoint_index = 0;

            int todoContourCount = contourEndPoints.Length;
            tx.BeginRead(todoContourCount);

            float latest_moveto_x = 0;
            float latest_moveto_y = 0;
            int curveControlPointCount = 0;

            while (todoContourCount > 0)
            {
                curveControlPointCount = 0;
                int nextCntBeginAtIndex = contourEndPoints[startContour] + 1;

                bool has_c_begin = false;
                Vector2 c_begin = new Vector2();
                Vector2 c1 = new Vector2();

                bool offCurveMode = false;
                bool foundFirstOnCurvePoint = false;
                bool startWithOffCurve = false;
                int cnt_point_count = 0;

#if DEBUG
                int dbug_cmdcount = 0;
#endif
                for (; cpoint_index < nextCntBeginAtIndex; ++cpoint_index)
                {
#if DEBUG
                    dbug_cmdcount++;
#endif
                    GlyphPointF p = glyphPoints[cpoint_index];
                    cnt_point_count++;

                    float p_x = p.X * scale;
                    float p_y = p.Y * scale;

                    if (p.onCurve)
                    {
                        if (offCurveMode)
                        {
                            switch (curveControlPointCount)
                            {
                                case 1:
                                    tx.Curve3(c1.X, c1.Y, p_x, p_y);
                                    break;
                                default:
                                    throw new OpenFontNotSupportedException();
                            }
                            curveControlPointCount = 0;
                            offCurveMode = false;
                        }
                        else
                        {
                            if (!foundFirstOnCurvePoint)
                            {
                                foundFirstOnCurvePoint = true;
                                switch (curveControlPointCount)
                                {
                                    case 0:
                                        tx.MoveTo(latest_moveto_x = p_x, latest_moveto_y = p_y);
                                        break;
                                    case 1:
                                        c_begin = c1;
                                        has_c_begin = true;
                                        tx.MoveTo(latest_moveto_x = p_x, latest_moveto_y = p_y);
                                        curveControlPointCount--;
                                        break;
                                    default: throw new OpenFontNotSupportedException();
                                }
                            }
                            else
                            {
                                tx.LineTo(p_x, p_y);
                            }
                        }
                    }
                    else
                    {
                        if (cnt_point_count == 1)
                        {
                            startWithOffCurve = true;
                        }
                        switch (curveControlPointCount)
                        {
                            case 0:
                                c1 = new Vector2(p_x, p_y);
                                if (foundFirstOnCurvePoint)
                                {
                                    offCurveMode = true;
                                }
                                break;
                            case 1:
                                {
                                    if (!foundFirstOnCurvePoint)
                                    {
                                        Vector2 mid2 = GetMidPoint(c1, p_x, p_y);
                                        c_begin = c1;
                                        has_c_begin = true;
                                        tx.MoveTo(latest_moveto_x = mid2.X, latest_moveto_y = mid2.Y);
                                        offCurveMode = true;
                                        foundFirstOnCurvePoint = true;
                                        c1 = new Vector2(p_x, p_y);
                                        continue;
                                    }

                                    Vector2 mid = GetMidPoint(c1, p_x, p_y);
                                    tx.Curve3(c1.X, c1.Y, mid.X, mid.Y);
                                    curveControlPointCount--;
                                    c1 = new Vector2(p_x, p_y);
                                    offCurveMode = true;
                                }
                                break;
                            default:
                                throw new OpenFontNotSupportedException();
                        }
                        curveControlPointCount++;
                    }
                }

                if (offCurveMode)
                {
                    switch (curveControlPointCount)
                    {
                        case 0: break;
                        case 1:
                            {
                                if (has_c_begin)
                                {
                                    Vector2 mid = GetMidPoint(c1, c_begin.X, c_begin.Y);
                                    tx.Curve3(c1.X, c1.Y, mid.X, mid.Y);
                                    curveControlPointCount--;
                                    tx.Curve3(c_begin.X, c_begin.Y, latest_moveto_x, latest_moveto_y);
                                }
                                else
                                {
                                    tx.Curve3(c1.X, c1.Y, latest_moveto_x, latest_moveto_y);
                                }
                            }
                            break;
                        default:
                            throw new OpenFontNotSupportedException();
                    }
                }
                else
                {
                    if (startWithOffCurve)
                    {
                        tx.Curve3(c_begin.X, c_begin.Y, latest_moveto_x, latest_moveto_y);
                    }
                }

                tx.CloseContour();
                startContour++;
                todoContourCount--;
            }
            tx.EndRead();
        }

        static Vector2 GetMidPoint(Vector2 v0, float x1, float y1)
        {
            return new Vector2(
                ((v0.X + x1) / 2f),
                ((v0.Y + y1) / 2f));
        }

        //for CFF1
        public static void Read(this IGlyphTranslator tx, CFF.Cff1Font cff1Font, CFF.Cff1GlyphData glyphData, float scale = 1)
        {
            CFF.CffEvaluationEngine evalEngine = new CFF.CffEvaluationEngine();
            evalEngine.Run(tx, glyphData.GlyphInstructions, scale);
        }
    }
}
