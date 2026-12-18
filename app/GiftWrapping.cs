using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinterOverlay
{
    public static partial class Program
    {
        // Paint each design once at 4x resolution. Falling and stacked parcels share the same art.
        static class GiftWrapping
        {
            enum Print
            {
                Stars,
                Snow,
                Dots,
                Stripes,
                Candy,
                Tree,
            }

            static readonly ImageSource[] designs =
            {
                Wrap(30, 23, 0xFF5354, 0x9E092C, 0xFFE591, 0xD88826, Print.Stars),
                Wrap(26, 25, 0x46B995, 0x085047, 0xFFF9DD, 0xE4BA7A, Print.Snow),
                Wrap(31, 21, 0xFFF1D1, 0xEABC83, 0xF84554, 0x9C1136, Print.Candy),
                Wrap(24, 25, 0x4D75A9, 0x18284F, 0xFFDA82, 0xCE8239, Print.Stars),
                Wrap(30, 22, 0xFFA5AD, 0xD54B69, 0xFFFCED, 0xFFC7B3, Print.Dots),
                Wrap(27, 24, 0xF5BD79, 0xB87542, 0x429672, 0x0F4B44, Print.Tree),
                Wrap(29, 23, 0x83D8D5, 0x287B93, 0xFAFFFA, 0xB4EAF5, Print.Snow),
                Wrap(26, 24, 0xE9384A, 0x8F1438, 0xFFF6D8, 0xE8BD8F, Print.Stripes),
            };

            internal static int Count
            {
                get { return designs.Length; }
            }

            internal static ImageSource Get(int index)
            {
                return designs[index];
            }

            static Color ColorOf(int rgb)
            {
                return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            }

            static Brush Satin(int light, int dark)
            {
                return new LinearGradientBrush(ColorOf(light), ColorOf(dark), 65);
            }

            static ImageSource Wrap(
                double w,
                double h,
                int light,
                int dark,
                int ribbon,
                int fold,
                Print pattern
            )
            {
                var visual = new DrawingVisual();
                double top = 15 - h;
                var paper = Satin(light, dark);
                var silk = Satin(ribbon, fold);
                var seam = new SolidColorBrush(ColorOf(fold));
                var shine = MakePen(MakeBrush(255, 253, 227, 140), 0.7);
                using (var dc = visual.RenderOpen())
                {
                    dc.PushTransform(new TranslateTransform(18, 18));
                    DrawEllipse(dc, MakeBrush(16, 8, 12, 75), 0, 15.7, w / 2, 1.8);
                    dc.DrawRoundedRectangle(paper, null, new Rect(-w / 2, top + 2, w, h - 2), 3, 3);
                    PrintPaper(dc, pattern, w, top);
                    dc.DrawRectangle(silk, null, new Rect(-2.6, top + 3, 5.2, h - 3));
                    DrawLine(dc, shine, -1.9, top + 4, -1.9, 14);
                    dc.DrawRoundedRectangle(
                        MakeBrush(47, 12, 12, 66),
                        null,
                        new Rect(-w / 2, top + 3, w, 4),
                        1,
                        1
                    );
                    dc.DrawRoundedRectangle(
                        paper,
                        null,
                        new Rect(-w / 2 - 1, top, w + 2, 5.5),
                        1.8,
                        1.8
                    );
                    DrawLine(dc, shine, -w / 2 + 1, top + 0.8, w / 2 - 1, top + 0.8);
                    dc.DrawRectangle(silk, null, new Rect(-3, top, 6, 5.5));
                    dc.PushTransform(new TranslateTransform(0, top));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        dc.PushTransform(new ScaleTransform(side, 1));
                        DrawPath(dc, silk, null, "M0,0 Q5,0 9,5 L6,4 L5,7 Z");
                        DrawPath(dc, silk, null, "M0,0 C2,-6 10,-10 10,-4 Q10,1 0,0 Z");
                        DrawPath(dc, seam, null, "M2,-1 Q7,-6 8,-3 Q9,-1 2,-1 Z");
                        DrawPath(dc, null, shine, "M2,-2 Q7,-8 9,-5");
                        dc.Pop();
                    }
                    DrawEllipse(dc, silk, 0, -0.7, 3, 2.5);
                    DrawEllipse(dc, MakeBrush(255, 249, 206, 174), -0.9, -1.7, 1, 0.6);
                    dc.Pop();
                    dc.Pop();
                }
                var bitmap = new RenderTargetBitmap(144, 144, 384, 384, PixelFormats.Pbgra32);
                bitmap.Render(visual);
                bitmap.Freeze();
                return bitmap;
            }

            static void PrintPaper(DrawingContext dc, Print print, double width, double top)
            {
                var cream = MakeBrush(255, 249, 215, 218);
                var pen = MakePen(cream, 1);
                if (print == Print.Stripes)
                {
                    dc.PushClip(
                        new RectangleGeometry(new Rect(-width / 2, top + 4, width, 11 - top), 2, 2)
                    );
                    var stripe = MakePen(MakeBrush(255, 235, 201, 170), 2.3);
                    for (int x = -28; x < 18; x += 6)
                        DrawLine(dc, stripe, x, 16, x + 20, -4);
                    dc.Pop();
                    return;
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    dc.PushTransform(
                        new TranslateTransform(side * (width / 4 + 1.5), (20 + top) / 2)
                    );
                    switch (print)
                    {
                        case Print.Stars:
                            DrawPath(
                                dc,
                                cream,
                                null,
                                "M0,-4 L1,-1 L3.8,0 L1,1 L0,4 L-1,1 L-3.8,0 L-1,-1 Z"
                            );
                            DrawEllipse(dc, cream, -2.8, 4.8, 0.8, 0.8);
                            DrawEllipse(dc, cream, 2.7, -4.8, 0.8, 0.8);
                            break;
                        case Print.Snow:
                            for (int i = 0; i < 6; i++)
                            {
                                dc.PushTransform(new RotateTransform(60 * i));
                                DrawLine(dc, pen, 0, 0, 0, -4.6);
                                DrawLine(dc, pen, 0, -2.3, 1.1, -3.3);
                                DrawLine(dc, pen, 0, -2.3, -1.1, -3.3);
                                dc.Pop();
                            }
                            break;
                        case Print.Dots:
                            for (int i = -1; i <= 1; i++)
                            {
                                DrawEllipse(dc, cream, -2, i * 5, 1.2, 1.2);
                                DrawEllipse(dc, cream, 2, i * 5 + 1.7, 1.2, 1.2);
                            }
                            break;
                        case Print.Tree:
                            DrawPath(
                                dc,
                                MakeBrush(16, 88, 66),
                                null,
                                "M0,-5 L3,0 L1.5,0 L4,4 L1,4 L1,6 L-1,6 L-1,4 L-4,4 L-1.5,0 L-3,0 Z"
                            );
                            DrawEllipse(dc, cream, 0, -5, 1, 1);
                            break;
                        case Print.Candy:
                            dc.PushTransform(new RotateTransform(side * 22));
                            DrawPath(
                                dc,
                                null,
                                MakePen(Brushes.White, 2.7),
                                "M-2,5 L-2,-2 C-2,-5 2,-5 2,-2"
                            );
                            var red = MakePen(MakeBrush(203, 24, 56), 1.4);
                            for (int y = -2; y < 5; y += 3)
                                DrawLine(dc, red, -2.8, y, -1.2, y + 0.8);
                            DrawLine(dc, red, 0, -4.6, 0.4, -3.4);
                            dc.Pop();
                            break;
                    }
                    dc.Pop();
                }
            }
        }
    }
}
