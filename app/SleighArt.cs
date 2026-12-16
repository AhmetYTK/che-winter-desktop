using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinterOverlay
{
    public static partial class Program
    {
        sealed class SantaArt : FrameworkElement
        {
            static readonly Brush red = MakeBrush(213, 24, 47),
                redLight = MakeBrush(249, 52, 67),
                gold = MakeBrush(255, 202, 70),
                white = MakeBrush(250, 249, 245),
                skin = MakeBrush(247, 192, 155),
                leather = MakeBrush(58, 36, 40),
                deer = MakeBrush(171, 91, 38),
                deerLight = MakeBrush(222, 151, 72),
                dark = MakeBrush(85, 54, 41),
                green = MakeBrush(22, 156, 85),
                star = MakeBrush(220, 238, 255, 170);
            static readonly Brush hitArea = MakeBrush(255, 255, 255, 1),
                seat = MakeBrush(80, 38, 46);
            static readonly Pen sleeve = MakePen(red, 5),
                collar = MakePen(red, 2.1);
            static readonly Pen goldPen = MakePen(gold, 1.6),
                rein = MakePen(MakeBrush(244, 194, 117, 210), 0.9),
                antler = MakePen(dark, 1.8),
                darkPen = MakePen(dark, 2.7),
                legPen = MakePen(deer, 3.2);
            public bool Reverse;
            public double FullWidth = 270,
                FullHeight = 86,
                Offset,
                Phase;

            protected override void OnRender(DrawingContext dc)
            {
                base.OnRender(dc);
                double sx = FullWidth / 270,
                    sy = FullHeight / 86;
                dc.PushClip(
                    new RectangleGeometry(
                        new Rect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight))
                    )
                );
                dc.PushTransform(new TranslateTransform((Reverse ? FullWidth : 0) - Offset, 0));
                dc.PushTransform(new ScaleTransform(Reverse ? -sx : sx, sy));
                // A few small sparkling particles behind the sleigh.
                for (int i = 0; i < 5; i++)
                {
                    double x = 3 + i * 5,
                        y = 50 + (i % 3) * 7 + Math.Sin(Phase * 3 + i) * 2;
                    double radius = 1.1 + 0.45 * Math.Sin(Phase * 4 + i);
                    DrawEllipse(dc, star, x, y, radius, radius);
                }
                // Harness curves and sleigh runners.
                DrawPath(
                    dc,
                    null,
                    rein,
                    "M 78,45 Q 103,62 122,43 Q 148,51 164,42 Q 190,50 206,42 Q 230,49 252,39"
                );
                DrawPath(
                    dc,
                    null,
                    goldPen,
                    "M 24,68 L 79,68 Q 95,68 101,58 M 36,58 L 32,68 M 76,58 L 80,68"
                );
                // Gift sack, Santa, and sleigh body.
                dc.DrawRoundedRectangle(hitArea, null, new Rect(18, 8, 82, 62), 8, 8);
                DrawPath(dc, green, null, "M 23,52 Q 14,37 22,30 Q 29,24 38,33 Q 48,36 45,53 Z");
                DrawPath(dc, gold, null, "M 25,31 L 35,33 L 35,35 L 24,33 Z");
                dc.DrawRoundedRectangle(seat, null, new Rect(41, 47, 22, 9), 3, 3);
                DrawPath(dc, red, null, "M 44,51 Q 41,38 48,29 Q 56,23 65,28 Q 71,35 72,49 Z");
                dc.DrawRoundedRectangle(leather, null, new Rect(44, 44, 27, 5), 1, 1);
                dc.DrawRectangle(gold, null, new Rect(55, 44, 6, 5));
                DrawEllipse(dc, skin, 60, 24, 9, 9);
                DrawEllipse(dc, white, 56, 28, 8, 7);
                DrawEllipse(dc, white, 63, 31, 6, 5);
                DrawEllipse(dc, skin, 67, 25, 2.4, 2);
                DrawEllipse(dc, leather, 65, 22, 1, 1);
                DrawPath(
                    dc,
                    redLight,
                    null,
                    "M 49,20 Q 48,6 60,9 Q 71,9 72,19 L 68,17 Q 63,13 60,18 Z"
                );
                dc.DrawRoundedRectangle(white, null, new Rect(48, 17, 21, 5), 2, 2);
                DrawEllipse(dc, white, 72, 18, 3.4, 3.4);
                DrawLine(dc, sleeve, 65, 35, 79, 43);
                DrawEllipse(dc, white, 79, 43, 3, 3);
                DrawLine(dc, rein, 81, 43, 119, 42);
                DrawPath(
                    dc,
                    redLight,
                    null,
                    "M 19,44 Q 25,50 39,51 L 78,51 Q 88,51 91,40 L 98,40 Q 95,60 82,62 L 35,62 Q 23,61 19,44 Z"
                );
                DrawPath(dc, null, goldPen, "M 22,48 Q 30,55 43,55 L 78,55 Q 89,55 94,44");
                for (int i = 0; i < 3; i++)
                    DrawDeer(dc, 119 + i * 43, 42, i);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }

            void DrawDeer(DrawingContext dc, double x, double y, int index)
            {
                double phase = Phase * 8.0 + index * 1.45;
                dc.PushTransform(new TranslateTransform(x, y + Math.Sin(Phase * 3 + index) * 1.5));
                // Four alternating legs; hooves follow a small gallop cycle.
                for (int j = 0; j < 4; j++)
                {
                    double root = j < 2 ? -8 : 7,
                        swing = Math.Sin(phase + j * Math.PI * 0.83) * 7;
                    double knee = root + swing * 0.50,
                        end = root + swing * 1.12;
                    DrawLine(dc, legPen, root, 5, knee, 13);
                    DrawLine(dc, legPen, knee, 13, end, 19 - Math.Max(0, Math.Cos(phase + j) * 4));
                    DrawLine(
                        dc,
                        darkPen,
                        end - 1,
                        19 - Math.Max(0, Math.Cos(phase + j) * 4),
                        end + 1.5,
                        19 - Math.Max(0, Math.Cos(phase + j) * 4)
                    );
                }
                DrawPath(dc, deer, null, "M -12,-1 Q -20,-8 -20,-2 Q -16,4 -11,4 Z");
                DrawEllipse(dc, deer, 0, 0, 15, 8);
                DrawEllipse(dc, deerLight, 2, 3, 10, 4);
                DrawPath(dc, deer, null, "M 7,-4 Q 10,-8 12,-18 L 19,-17 L 18,-5 L 13,2 Z");
                DrawEllipse(dc, deerLight, 17, -18, 7, 5);
                DrawEllipse(dc, deer, 22, -17, 5, 3.1);
                DrawEllipse(dc, dark, 18, -20, 0.9, 0.9);
                DrawEllipse(dc, index == 2 ? redLight : dark, 26, -17, 2.1, 2.1);
                DrawPath(dc, deer, null, "M 12,-20 Q 4,-24 8,-26 Q 13,-27 15,-21 Z");
                DrawPath(
                    dc,
                    null,
                    antler,
                    "M 14,-22 L 11,-30 L 8,-35 M 11,-30 L 15,-34 M 18,-22 L 21,-30 L 19,-35 M 21,-30 L 25,-33"
                );
                DrawLine(dc, collar, 10, -10, 19, -8);
                DrawEllipse(dc, gold, 15, -7, 1.8, 1.8);
                dc.Pop();
            }
        }
    }
}
