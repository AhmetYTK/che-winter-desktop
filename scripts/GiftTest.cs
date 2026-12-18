using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinterOverlay
{
    public static partial class Program
    {
        internal static void CheckGifts()
        {
            var stack = new GiftPile();
            stack.Layout(640, 600, Rect.Empty);
            if (stack.LandingY(180) != 590 || !stack.Land(180, 0) || stack.LandingY(180) != 570)
                throw new Exception("Gifts must stack from the bottom");
            for (int i = 0; i < 1000; i++)
                stack.Land(180, i % 3);
            if (stack.Count != 4 || stack.Layout(640, 600, Rect.Empty))
                throw new Exception("Unbounded stack or unnecessary reflow");
            stack.Layout(320, 400, new Rect(60, 300, 200, 90));
            if (stack.Land(90, 0) || !stack.Land(10, 1))
                throw new Exception("Composer clearance failed");
            stack.Layout(640, 600, Rect.Empty);
            if (stack.LandingY(180) != 530)
                throw new Exception("Resize lost the pile");

            giftArt = new GiftArt(false);
            pileArt = new GiftArt(true);
            SetGiftMode(true);
            if (giftMode)
                throw new Exception("Gifts enabled without strong mode");
            SpawnGift(640);
            for (int i = 0; i < 180; i++)
                UpdateGifts(640, 600, 1.0 / 60);
            if (pile.Count != 0 || gifts.Count != 0)
                throw new Exception("Manual gifts must disappear in normal mode");

            SetStrong(true);
            if (giftMode)
                throw new Exception("Gifts must be opt-in");
            SetGiftMode(true);
            santaW = 160;
            santaH = 51;
            for (int path = 0; path < RouteCount; path++)
            {
                reverse = path % 2 != 0;
                nextDrop = 0;
                int dropped = 0;
                for (int i = 0; i < 540; i++)
                {
                    if (i < 360)
                    {
                        double u = i / 360.0;
                        santaX = -160 + 800 * (reverse ? 1 - u : u);
                        santaY = (600 - santaH) * FlightHeight(path, u);
                        int before = gifts.Count;
                        DropAlongRoute(i / 60.0, 640);
                        dropped += gifts.Count - before;
                    }
                    UpdateGifts(640, 600, 1.0 / 60);
                }
                if (dropped < 20 || gifts.Count != 0 || pile.Count < 4 || pile.Count > 128)
                    throw new Exception("Gift delivery failed on route " + path);
            }
            CheckGravity();
            ClearGifts();
            SpawnGift(640);
            SetEco(true);
            if (giftMode || gifts.Count != 0 || pile.Count != 0)
                throw new Exception("Eco mode did not clear all gifts");
            SetEco(false);
            Console.WriteLine("Gift mode passed on all routes");
        }

        static void CheckGravity()
        {
            using (var candy = CreateCandyCursor(DrawCandy()))
                if (candy.IsInvalid)
                    throw new Exception("Candy cursor failed to load");
            Console.WriteLine("Candy cursor loaded");
            var slow = new Gift
            {
                Vx = 400,
                Vy = -235,
                Spin = 175,
            };
            var fast = new Gift
            {
                Vx = 400,
                Vy = -235,
                Spin = 175,
            };
            for (int frame = 0; frame < 18; frame++)
            {
                FlyAway(slow, 1.0 / 30);
                FlyAway(fast, 1.0 / 60);
                FlyAway(fast, 1.0 / 60);
            }
            if (
                Math.Abs(slow.X - fast.X)
                    + Math.Abs(slow.Y - fast.Y)
                    + Math.Abs(slow.Angle - fast.Angle)
                > 0.001
            )
                throw new Exception("Scatter trajectory depends on tick rate");
            for (int i = 0; i < GiftWrapping.Count; i++)
                if (!GiftWrapping.Get(i).IsFrozen)
                    throw new Exception("Gift artwork was not cached");
            giftField = new GiftField();
            SetFillWindow(true);
            const double dt = 1.0 / 60;
            for (int i = 0; i < 100; i++)
            {
                ScheduleSanta();
                double scheduled = nextSanta;
                UpdateSanta(720, 432);
                if (scheduled != nextSanta || scheduled - activeTime < 180 || scheduled - activeTime > 300)
                    throw new Exception("Unexpected sleigh interval in fill mode");
            }
            AdvanceGifts(720, 432, dt, null);
            for (int i = 0; i < 400; i++)
                giftField.Land(360, i % 3);
            AdvanceGifts(720, 432, dt, null);
            if (!giftField.Full || giftField.Count != 240 || giftField.IsHitTestVisible)
                throw new Exception("Full window grid or input transparency failed");

            var cursor = new Point(378, 342);
            AdvanceGifts(720, 432, dt, cursor);
            int remaining = giftField.Count;
            if (remaining >= 240 || remaining < 180 || gifts.Count != 240 - remaining)
                throw new Exception("Sweep was not local");
            foreach (var gift in gifts)
                if (!gift.Escaping || (gift.X - cursor.X) * gift.Vx < 0)
                    throw new Exception("Parcel moved toward the pointer");
            double top = giftField.LandingY(cursor.X);
            AdvanceGifts(720, 432, dt, null);
            if (giftField.LandingY(cursor.X) <= top)
                throw new Exception("Unsupported gifts did not fall");
            for (int i = 0; i < 180; i++)
                AdvanceGifts(720, 432, dt, null);
            if (gifts.Count != 0 || giftField.Count != remaining || giftField.Moving)
                throw new Exception("Scattered parcels returned or failed to settle");

            AdvanceGifts(720, 432, dt, new Point(0, 414));
            AdvanceGifts(720, 432, dt, new Point(719, 414));
            if (giftField.Count > remaining - 40)
                throw new Exception("Fast horizontal sweep missed cells");
            AdvanceGifts(360, 216, dt, null);
            if (giftField.Count != 60 || !giftField.Full)
                throw new Exception("Resize exceeded grid capacity");
            AdvanceGifts(720, 432, dt, null);
            if (giftField.Count != 60 || giftField.Full)
                throw new Exception("Resize lost cells");
            SetFillWindow(false);
            if (!giftMode || giftField.Count != 0 || gifts.Count != 0 || fillWindow)
                throw new Exception("Switching to four rows failed");
            Console.WriteLine("Full window, gravity, sweep, resize and mode switch passed");
        }

        // Render an isolated scene with synthetic pointer input, never the user's desktop.
        internal static int RenderGiftPreview()
        {
            const int width = 720,
                height = 432;
            var scene = new Canvas
            {
                Width = width,
                Height = height,
                Background = MakeBrush(26, 26, 29),
                ClipToBounds = true,
            };
            giftField = new GiftField();
            giftArt = new GiftArt(false);
            scene.Children.Add(giftField);
            scene.Children.Add(giftArt);
            var candy = new Image
            {
                Source = DrawCandy(),
                Width = 36,
                Height = 36,
            };
            scene.Children.Add(candy);
            SetStrong(true);
            SetGiftMode(true);
            SetFillWindow(true);
            giftField.Layout(width, height);
            for (int i = 0; i < 240; i++)
                giftField.Land((i % 20) * 36 + 18, random.Next(GiftWrapping.Count));
            Directory.CreateDirectory("gift-preview");
            for (int frame = 0; frame < 240; frame++)
            {
                double t = Math.Max(0, Math.Min(1, (frame - 20) / 156.0));
                var pointer = new Point(12 + t * 696, 280 + Math.Sin(3 * Math.PI * t) * 92);
                bool active = frame >= 20 && frame < 180;
                candy.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                Canvas.SetLeft(candy, pointer.X - 13.5);
                Canvas.SetTop(candy, pointer.Y - 3.75);
                AdvanceGifts(width, height, 1.0 / 60, active ? pointer : (Point?)null);
                scene.Measure(new Size(width, height));
                scene.Arrange(new Rect(0, 0, width, height));
                scene.UpdateLayout();
                var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                image.Render(scene);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using (var stream = File.Create("gift-preview/" + frame.ToString("D3") + ".png"))
                    encoder.Save(stream);
            }
            return 0;
        }
    }
}
