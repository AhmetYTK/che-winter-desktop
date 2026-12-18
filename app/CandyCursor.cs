using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinterOverlay
{
    public static partial class Program
    {
        static bool candyCursor;
        static ArrowCursor candyHandle;
        static Cursor candyArrow;

        static void ApplyCandyCursor()
        {
            bool active = enabled && strongMode && candyCursor;
            if (active && candyHandle == null)
            {
                candyHandle = CreateCandyCursor(DrawCandy());
                if (!candyHandle.IsInvalid)
                    candyArrow = CursorInteropHelper.Create(candyHandle);
                else
                {
                    candyHandle.Dispose();
                    candyHandle = null;
                    candyCursor = false;
                    return;
                }
            }
            if (!active)
                ArrowCursor.Restore();
            Cursor cursor = active ? candyArrow : null;
            if (santaWindow != null)
                santaWindow.Cursor = cursor;
            if (settingsWindow != null)
                settingsWindow.Cursor = cursor;
        }

        static Point? ReadPointer(double w, double h)
        {
            POINT p;
            if (
                sceneCovered
                || targetHandle == IntPtr.Zero
                || lastW <= 0
                || lastH <= 0
                || !GetCursorPos(out p)
            )
                return null;
            // Win32 gives physical screen pixels. The overlay uses client-relative WPF units.
            double x = (p.X - lastX) * w / lastW;
            double y = (p.Y - lastY) * h / lastH;
            if (x < 0 || y < 0 || x >= w || y >= h)
                return null;
            // A pointer over an overlapping window must not sweep the gifts behind it.
            IntPtr root = GetAncestor(WindowFromPoint(p), 2);
            if (root != targetHandle && root != overlayHandle)
                return null;
            return new Point(x, y);
        }

        static void PositionCandy(Point? pointer)
        {
            if (pointer.HasValue && enabled && strongMode && candyCursor && candyHandle != null)
                candyHandle.Show();
            else
                ArrowCursor.Restore();
        }

        static BitmapSource DrawCandy()
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.PushTransform(new RotateTransform(180, 24, 24));
                var cane = Geometry.Parse("M 7,6 L 19,33 C 25,47 45,39 39,25");
                var outline = cane.GetWidenedPathGeometry(MakePen(Brushes.White, 10));
                dc.DrawGeometry(Brushes.Ivory, MakePen(MakeBrush(63, 15, 28, 180), 2), outline);
                dc.PushClip(outline);
                var red = MakePen(MakeBrush(220, 28, 54), 5);
                for (int i = -8; i < 60; i += 11)
                    DrawLine(dc, red, 0, i, 48, i - 17);
                dc.Pop();
                dc.PushTransform(new TranslateTransform(-1.6, -1.4));
                dc.DrawGeometry(null, MakePen(MakeBrush(255, 255, 244, 145), 1.8), cane);
                dc.Pop();
                var holly = MakeBrush(15, 133, 82);
                DrawPath(
                    dc,
                    holly,
                    null,
                    "M15,24 Q19,13 28,16 Q26,25 15,24 M15,24 Q6,21 3,31 Q13,33 15,24"
                );
                DrawEllipse(dc, MakeBrush(246, 183, 47), 15, 24, 3.4, 3.4);
                DrawEllipse(dc, Brushes.Ivory, 14, 23, 1.2, 1.2);
                dc.Pop();
            }
            var image = new RenderTargetBitmap(48, 48, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            image.Freeze();
            return image;
        }

        static ArrowCursor CreateCandyCursor(BitmapSource image)
        {
            const int size = 48,
                stride = size * 4,
                maskStride = 8;
            var pixels = new byte[size * stride];
            new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0).CopyPixels(
                pixels,
                stride,
                0
            );
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                // RT_CURSOR stores its hotspot immediately before the bitmap header.
                writer.Write((short)18);
                writer.Write((short)5);
                writer.Write(40);
                writer.Write(size);
                writer.Write(2 * size);
                writer.Write((short)1);
                writer.Write((short)32);
                writer.Write(new byte[24]);
                for (int y = size - 1; y >= 0; y--)
                    writer.Write(pixels, y * stride, stride);
                writer.Write(new byte[size * maskStride]);
                return ArrowCursor.FromResource(stream.ToArray());
            }
        }
    }
}
