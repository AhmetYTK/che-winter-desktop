using System;
using System.Windows;

namespace WinterOverlay
{
    public static partial class Program
    {
        static GiftField giftField;
        static Point? lastPointer;
        static bool fillWindow;
        static bool Filling
        {
            get { return giftMode && fillWindow; }
        }

        static void SetFillWindow(bool value)
        {
            if (!giftMode || fillWindow == value)
                return;
            fillWindow = value;
            ClearGifts();
            Changed();
        }

        // Test the whole stroke so a fast sweep cannot skip a row between ticks.
        static Vector OffsetFromPath(Point center, Point start, Point end)
        {
            Vector path = end - start;
            if (path.LengthSquared < 0.01)
                return center - end;
            double t = Vector.Multiply(center - start, path) / path.LengthSquared;
            return center - (start + path * Math.Max(0, Math.Min(1, t)));
        }

        static void Scatter(Point center, Vector away, int palette)
        {
            // A long sweep can clear hundreds of cells. Bound the transient animation only.
            if (gifts.Count >= 96)
                return;
            var gift = new Gift
            {
                X = center.X,
                Y = center.Y,
                Size = GiftField.Size,
                Palette = palette,
            };
            Repel(gift, away);
            gifts.Add(gift);
        }

        // Integrate a short push with air drag analytically so the arc is independent of FPS.
        static double Travel(double t)
        {
            return (1 - Math.Exp(-1.6 * t)) / 1.6 - (1 - Math.Exp(-26 * t)) / 26;
        }

        static void FlyAway(Gift gift, double dt)
        {
            double start = gift.Age;
            gift.Age += dt;
            double travel = Travel(gift.Age) - Travel(start);
            gift.X += gift.Vx * travel;
            gift.Y += gift.Vy * travel + 530 * dt * (gift.Age + start);
            gift.Angle += gift.Spin * travel;
        }

        static void Repel(Gift gift, Vector away)
        {
            double direction =
                Math.Abs(away.X) < 1 ? (random.Next(2) == 0 ? -1 : 1) : Math.Sign(away.X);
            double force = 1 - Math.Min(1, away.Length / GiftField.Radius);
            gift.Escaping = true;
            gift.Vx = direction * (310 + 280 * force);
            gift.Vy = away.Y > 16 ? 95 + 135 * force : -220 - 235 * force;
            gift.Spin = direction * (220 + 200 * force);
        }
    }
}
