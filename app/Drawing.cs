using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinterOverlay
{
    public static partial class Program
    {
        static SolidColorBrush MakeBrush(byte r, byte g, byte b, byte a = 255)
        {
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        static Pen MakePen(Brush b, double width)
        {
            var p = new Pen(b, width);
            p.StartLineCap = PenLineCap.Round;
            p.EndLineCap = PenLineCap.Round;
            p.LineJoin = PenLineJoin.Round;
            p.Freeze();
            return p;
        }

        static void DrawLine(DrawingContext dc, Pen p, double x, double y, double xx, double yy)
        {
            dc.DrawLine(p, new Point(x, y), new Point(xx, yy));
        }

        static void DrawEllipse(
            DrawingContext dc,
            Brush b,
            double x,
            double y,
            double rx,
            double ry
        )
        {
            dc.DrawEllipse(b, null, new Point(x, y), rx, ry);
        }

        static readonly Dictionary<string, Geometry> geometryCache =
            new Dictionary<string, Geometry>();

        static void DrawPath(DrawingContext dc, Brush b, Pen p, string data)
        {
            Geometry g;
            if (!geometryCache.TryGetValue(data, out g))
            {
                g = Geometry.Parse(data);
                g.Freeze();
                geometryCache[data] = g;
            }
            dc.DrawGeometry(b, p, g);
        }
    }
}
