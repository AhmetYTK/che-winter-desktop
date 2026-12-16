using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinterOverlay
{
    public static partial class Program
    {
        // Local artwork only. Rasterize each spray once, never read the screen.
        sealed class IceRim : FrameworkElement
        {
            const int WidthDip = 192,
                HeightDip = 84;
            static readonly System.Windows.Media.Imaging.BitmapSource upper = Spray(317);
            static readonly System.Windows.Media.Imaging.BitmapSource lower = Spray(849);
            static readonly Pen rim = MakeRim();

            static Pen MakeRim()
            {
                var brush = new LinearGradientBrush();
                brush.StartPoint = new Point(0, 0);
                brush.EndPoint = new Point(0, 1);
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(114, 197, 222, 239), 0));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(53, 147, 180, 204), 0.42));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(86, 170, 201, 219), 1));
                brush.Freeze();
                return MakePen(brush, 1.05);
            }

            static System.Windows.Media.Imaging.BitmapSource Spray(int seed)
            {
                var rng = new Random(seed);
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    var mist = new RadialGradientBrush(
                        Color.FromArgb(40, 183, 213, 232),
                        Color.FromArgb(0, 147, 186, 209)
                    );
                    mist.Center = mist.GradientOrigin = new Point(0, 0);
                    mist.RadiusX = mist.RadiusY = 1;
                    dc.DrawRectangle(mist, null, new Rect(0, 0, WidthDip, HeightDip));
                    var pale = MakeBrush(210, 232, 245, 89);
                    var soft = MakeBrush(187, 218, 237, 48);
                    var glint = MakeBrush(230, 244, 255, 139);
                    var stem = MakePen(pale, 0.55);
                    var twig = MakePen(soft, 0.52);
                    // Fine fern-like branches growing from the two edges of a corner.
                    for (int i = 0; i < 29; i++)
                    {
                        bool alongTop = i < 20;
                        double origin =
                            12 + Math.Pow(rng.NextDouble(), 1.9) * (alongTop ? 116 : 44);
                        double x = alongTop ? origin : 0,
                            y = alongTop ? 0 : origin;
                        double angle = (alongTop ? 1.25 : 0.25) + (rng.NextDouble() - 0.5) * 1.05;
                        double length = (10 + 35 * rng.NextDouble()) * (1 - origin / 180);
                        for (int n = 0; n < 8; n++)
                        {
                            angle += (rng.NextDouble() - 0.5) * 0.29;
                            double nx = x + Math.Cos(angle) * length / 8,
                                ny = y + Math.Sin(angle) * length / 8;
                            DrawLine(dc, n < 3 ? stem : twig, x, y, nx, ny);
                            for (int side = -1; side <= 1; side += 2)
                            {
                                double a = angle + side * (0.67 + rng.NextDouble() * 0.47);
                                double size =
                                    length * (0.05 + rng.NextDouble() * 0.23) * (1 - n / 10.0);
                                double tx = nx + Math.Cos(a) * size,
                                    ty = ny + Math.Sin(a) * size;
                                DrawLine(dc, twig, nx, ny, tx, ty);
                                if (size > 3)
                                    DrawLine(
                                        dc,
                                        twig,
                                        (nx + tx) / 2,
                                        (ny + ty) / 2,
                                        tx,
                                        ty - side * 2
                                    );
                                if (rng.Next(4) == 0)
                                    DrawEllipse(dc, pale, tx, ty, 0.48, 0.48);
                            }
                            x = nx;
                            y = ny;
                        }
                    }
                    for (int i = 0; i < 1650; i++)
                    {
                        double x = rng.NextDouble() * WidthDip,
                            y = rng.NextDouble() * HeightDip;
                        double distance = Math.Sqrt(
                            x * x / (WidthDip * WidthDip) + y * y / (HeightDip * HeightDip)
                        );
                        if (distance >= 1 || rng.NextDouble() > Math.Pow(1 - distance, 2))
                            continue;
                        double size = 0.23 + Math.Pow(rng.NextDouble(), 3) * 0.67;
                        DrawEllipse(
                            dc,
                            rng.Next(8) == 0 ? glint
                                : i % 2 == 0 ? pale
                                : soft,
                            x,
                            y,
                            size,
                            size
                        );
                    }
                }
                var image = new System.Windows.Media.Imaging.RenderTargetBitmap(
                    WidthDip * 2,
                    HeightDip * 2,
                    192,
                    192,
                    PixelFormats.Pbgra32
                );
                image.Render(visual);
                image.Freeze();
                return image;
            }

            protected override void OnRender(DrawingContext dc)
            {
                double w = ActualWidth,
                    h = ActualHeight;
                if (w < 8 || h < 8)
                    return;
                double radius = Math.Min(23, (h - 2) / 2);
                Rect bounds = new Rect(0.6, 0.6, w - 1.2, h - 1.2);
                double sw = Math.Min(WidthDip, w * 0.37),
                    sh = Math.Min(HeightDip, h * 0.8);
                dc.PushClip(new RectangleGeometry(bounds, radius, radius));
                dc.PushTransform(new MatrixTransform(-1, 0, 0, 1, w, 0));
                dc.DrawImage(upper, new Rect(0, 0, sw, sh));
                dc.Pop();
                dc.PushTransform(new MatrixTransform(1, 0, 0, -1, 0, h));
                dc.DrawImage(lower, new Rect(0, 0, sw * 0.64, sh * 0.72));
                dc.Pop();
                dc.Pop();
                dc.DrawRoundedRectangle(null, rim, bounds, radius, radius);
            }
        }
    }
}
