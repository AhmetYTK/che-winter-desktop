using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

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
            public bool Escaping;
            public double Age;
        }

        static readonly GiftPile pile = new GiftPile();
        static GiftArt pileArt;
        static bool giftMode;
        static double nextDrop;
        static bool redrawFalling,
            redrawPile;
        const double DropInterval = 0.18;

        static bool CanCollect
        {
            get { return strongMode && !lowPower && showSanta; }
        }

        static double BagX
        {
            get { return santaX + santaW * (reverse ? 0.79 : 0.21); }
        }

        static void ClearGifts()
        {
            lastPointer = null;
            if (redrawFalling)
                giftArt.InvalidateVisual();
            if (redrawPile)
                pileArt.InvalidateVisual();
            redrawFalling = redrawPile = false;
            if (giftField != null)
                giftField.Clear();
            if (gifts.Count > 0)
            {
                gifts.Clear();
                giftArt.InvalidateVisual();
            }
            if (pile.Count > 0)
            {
                pile.Clear();
                pileArt.InvalidateVisual();
            }
        }

        static void SetGiftMode(bool value)
        {
            giftMode = value && CanCollect;
            nextDrop = 0;
            ClearGifts();
            Changed();
        }

        static void DropGift()
        {
            if (!santaActive || !showSanta || !overlay.IsVisible || activeTime - lastGift < 0.20)
                return;
            lastGift = activeTime;
            SpawnGift(canvas.ActualWidth);
        }

        static void DropAlongRoute(double elapsed, double width)
        {
            if (!giftMode || !CanCollect || elapsed < nextDrop || BagX < 10 || BagX > width - 10)
                return;
            nextDrop = elapsed + (Filling ? 0.065 : DropInterval);
            SpawnGift(width);
        }

        static void SpawnGift(double width)
        {
            if (
                gifts.Count
                    >= (
                        Filling ? 128
                        : giftMode ? 32
                        : 12
                    )
                || (Filling && giftField.Full)
            )
                return;
            gifts.Add(
                new Gift
                {
                    X = Math.Max(10, Math.Min(width - 10, BagX)),
                    Y = santaY + santaH * 0.67,
                    Vx = (reverse ? -1 : 1) * (25 + random.NextDouble() * 55),
                    Vy = -45,
                    Size =
                        Filling ? GiftField.Size
                        : giftMode ? GiftPile.Size
                        : 13 + random.NextDouble() * 8,
                    Spin = (random.NextDouble() - 0.5) * 220,
                    Palette = random.Next(GiftWrapping.Count),
                }
            );
        }

        static void UpdateGifts(double cw, double ch, double dt, Point? pointer = null)
        {
            if (!giftMode && gifts.Count == 0 && !redrawFalling && !redrawPile)
                return;

            AdvanceGifts(cw, ch, dt, pointer);
        }

        static void AdvanceGifts(double cw, double ch, double dt, Point? pointer)
        {
            if (Filling)
                giftField.Layout(cw, ch);
            bool settled = giftMode && !fillWindow && pile.Layout(cw, ch, shownComposer);
            bool moving = gifts.Count > 0;
            for (int i = gifts.Count - 1; i >= 0; i--)
            {
                Gift g = gifts[i];
                if (pointer.HasValue && !g.Escaping)
                {
                    Vector away = OffsetFromPath(
                        new Point(g.X, g.Y),
                        lastPointer ?? pointer.Value,
                        pointer.Value
                    );
                    if (away.LengthSquared <= GiftField.Radius * GiftField.Radius)
                        Repel(g, away);
                }
                if (g.Escaping)
                {
                    FlyAway(g, dt);
                    if (g.Age >= 0.81 || g.Y > ch + g.Size || g.X < -g.Size || g.X > cw + g.Size)
                        gifts.RemoveAt(i);
                    continue;
                }
                g.Vy += 350 * dt;
                g.Y += g.Vy * dt;
                g.X += g.Vx * dt;
                g.Angle += g.Spin * dt;
                if (giftMode)
                {
                    if (g.X < 10 || g.X > cw - 10)
                    {
                        g.X = Math.Max(10, Math.Min(cw - 10, g.X));
                        g.Vx *= -0.45;
                    }
                    double landing = Filling ? giftField.LandingY(g.X) : pile.LandingY(g.X);
                    if (g.Vy > 0 && g.Y >= landing)
                    {
                        if (Filling)
                            giftField.Land(g.X, g.Palette);
                        else
                            settled |= pile.Land(g.X, g.Palette);
                        gifts.RemoveAt(i);
                    }
                }
                else if (g.Y > ch + g.Size * 2 || g.X > cw + g.Size * 2 || g.X < -g.Size * 2)
                    gifts.RemoveAt(i);
            }
            if (Filling)
            {
                giftField.Step(dt, pointer, lastPointer);
                lastPointer = pointer;
            }
            redrawFalling |= moving || gifts.Count > 0;
            redrawPile |= settled;
            if (sceneCovered)
                return;
            if (redrawFalling)
                giftArt.Redraw(cw, ch);
            if (redrawPile)
                pileArt.Redraw(cw, ch);
            redrawFalling = redrawPile = false;
        }

        sealed class GiftArt : FrameworkElement
        {
            readonly bool stationary;

            internal GiftArt(bool stationary)
            {
                this.stationary = stationary;
                IsHitTestVisible = false;
            }

            internal void Redraw(double width, double height)
            {
                Width = width;
                Height = height;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext dc)
            {
                base.OnRender(dc);
                if (stationary)
                {
                    foreach (var gift in pile.Parcels)
                        if (gift.Center.Y >= 0)
                            DrawGift(
                                dc,
                                gift.Center.X,
                                gift.Center.Y,
                                0,
                                GiftPile.Size,
                                gift.Palette
                            );
                }
                else
                {
                    foreach (Gift gift in gifts)
                    {
                        double fade = Math.Max(0, Math.Min(1, (gift.Age - 0.43) / 0.38));
                        double opacity = 1 - fade * fade * (3 - 2 * fade);
                        if (fade > 0)
                            dc.PushOpacity(opacity);
                        DrawGift(
                            dc,
                            gift.X,
                            gift.Y,
                            gift.Angle,
                            gift.Size * (0.7 + 0.3 * opacity),
                            gift.Palette
                        );
                        if (fade > 0)
                            dc.Pop();
                    }
                }
            }

            static void DrawGift(
                DrawingContext dc,
                double x,
                double y,
                double angle,
                double size,
                int palette
            )
            {
                double edge = size * 1.2;
                if (angle != 0)
                    dc.PushTransform(new RotateTransform(angle, x, y));
                dc.DrawImage(
                    GiftWrapping.Get(palette),
                    new Rect(x - edge / 2, y - edge / 2, edge, edge)
                );
                if (angle != 0)
                    dc.Pop();
            }
        }
    }
}
