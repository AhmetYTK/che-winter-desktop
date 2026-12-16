using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinterOverlay
{
    public static partial class Program
    {
        static GiftArt giftArt;
        static readonly List<Gift> gifts = new List<Gift>();

        class Gift
        {
            public double X,
                Y,
                Vx,
                Vy,
                Spin,
                Angle,
                Size;
            public int Palette;
        }

        static void DropGift()
        {
            if (!santaActive || !showSanta || !overlay.IsVisible || activeTime - lastGift < 0.20)
                return;
            lastGift = activeTime;
            if (gifts.Count >= 12)
                return;
            Gift g = new Gift();
            g.X = Math.Max(
                8,
                Math.Min(canvas.ActualWidth - 8, santaX + santaW * (reverse ? 0.79 : 0.21))
            );
            g.Y = santaY + santaH * 0.67;
            g.Vx = (reverse ? -1 : 1) * (25 + random.NextDouble() * 55);
            g.Vy = -45;
            g.Size = 13 + random.NextDouble() * 8;
            g.Spin = (random.NextDouble() - 0.5) * 220;
            g.Palette = random.Next(3);
            gifts.Add(g);
        }

        static void UpdateGifts(double cw, double ch, double dt)
        {
            bool redraw = gifts.Count > 0 || giftArt.HadGifts;
            for (int i = gifts.Count - 1; i >= 0; i--)
            {
                Gift g = gifts[i];
                g.Vy += 350 * dt;
                g.Y += g.Vy * dt;
                g.X += g.Vx * dt;
                g.Angle += g.Spin * dt;
                if (g.Y > ch + g.Size * 2 || g.X > cw + g.Size * 2 || g.X < -g.Size * 2)
                    gifts.RemoveAt(i);
            }
            if (redraw)
            {
                giftArt.Width = cw;
                giftArt.Height = ch;
                giftArt.InvalidateVisual();
            }
        }

        sealed class GiftArt : FrameworkElement
        {
            static readonly Brush[] boxes =
            {
                MakeBrush(222, 36, 57),
                MakeBrush(20, 160, 87),
                MakeBrush(28, 115, 235),
            };
            static readonly Brush[] ribbons =
            {
                MakeBrush(255, 205, 64),
                MakeBrush(239, 245, 252),
                MakeBrush(255, 208, 115),
            };
            static readonly Pen boxOutline = MakePen(MakeBrush(45, 34, 44, 110), 0.7);
            static readonly Pen[] bowPens =
            {
                MakePen(ribbons[0], 1.5),
                MakePen(ribbons[1], 1.5),
                MakePen(ribbons[2], 1.5),
            };
            public bool HadGifts;

            protected override void OnRender(DrawingContext dc)
            {
                base.OnRender(dc);
                HadGifts = gifts.Count > 0;
                foreach (Gift g in gifts)
                {
                    double s = g.Size;
                    Brush box = boxes[g.Palette],
                        ribbon = ribbons[g.Palette];
                    dc.PushTransform(new TranslateTransform(g.X, g.Y));
                    dc.PushTransform(new RotateTransform(g.Angle));
                    dc.DrawRoundedRectangle(box, boxOutline, new Rect(-s / 2, -s / 2, s, s), 2, 2);
                    dc.DrawRectangle(ribbon, null, new Rect(-s * 0.09, -s / 2, s * 0.18, s));
                    dc.DrawRectangle(ribbon, null, new Rect(-s / 2, -s * 0.11, s, s * 0.19));
                    dc.DrawRoundedRectangle(
                        box,
                        null,
                        new Rect(-s * 0.56, -s * 0.53, s * 1.12, s * 0.24),
                        1.5,
                        1.5
                    );
                    dc.DrawRectangle(
                        ribbon,
                        null,
                        new Rect(-s * 0.09, -s * 0.53, s * 0.18, s * 0.24)
                    );
                    dc.DrawEllipse(
                        null,
                        bowPens[g.Palette],
                        new Point(-s * 0.15, -s * 0.59),
                        s * 0.15,
                        s * 0.09
                    );
                    dc.DrawEllipse(
                        null,
                        bowPens[g.Palette],
                        new Point(s * 0.15, -s * 0.59),
                        s * 0.15,
                        s * 0.09
                    );
                    dc.Pop();
                    dc.Pop();
                }
            }
        }
    }
}
