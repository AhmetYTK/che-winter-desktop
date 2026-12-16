using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinterOverlay
{
    public static partial class Program
    {
        static readonly List<Flake> flakes = new List<Flake>();
        static readonly SolidColorBrush[] snowBrushes = MakeBrushes();

        sealed class Flake : DrawingVisual
        {
            public double X,
                Y,
                Speed,
                Size,
                Phase,
                Drift;
        }

        // Retain individual drawings so WPF can invalidate only the moving specks.
        sealed class SnowLayer : FrameworkElement
        {
            public readonly VisualCollection Items;

            public SnowLayer()
            {
                Items = new VisualCollection(this);
                IsHitTestVisible = false;
            }

            protected override int VisualChildrenCount
            {
                get { return Items.Count; }
            }

            protected override Visual GetVisualChild(int index)
            {
                return Items[index];
            }
        }

        static SnowLayer snowLayer;
        static bool fastSnow;

        internal static int SnowInterval(bool eco, bool strong, bool background, bool fast)
        {
            if (background)
                return 67;
            if (eco)
                return 50;
            return strong && fast ? 16 : 33;
        }

        static SolidColorBrush[] MakeBrushes()
        {
            byte[] alphas = { 80, 115, 150, 190, 225 };
            SolidColorBrush[] result = new SolidColorBrush[alphas.Length];
            for (int i = 0; i < alphas.Length; i++)
            {
                result[i] = new SolidColorBrush(Color.FromArgb(alphas[i], 245, 250, 255));
                result[i].Freeze();
            }
            return result;
        }

        // bunu yazan tosun okuyana :8
        //küçük sincap öpüyorum seni
        static void UpdateSnow(double cw, double ch, double now, double dt)
        {
            int desired = snowOn
                ? (int)
                    Math.Max(
                        4,
                        Math.Min(
                            lowPower ? 70 : 125,
                            cw * ch / 1000000.0 * (7 + intensity * 0.92) * (lowPower ? 0.65 : 1.0)
                        )
                    )
                : 0;
            while (flakes.Count < desired)
            {
                Flake f = new Flake();
                ResetFlake(f, cw, ch, true);
                flakes.Add(f);
                snowLayer.Items.Add(f);
            }
            while (flakes.Count > desired)
            {
                int i = flakes.Count - 1;
                snowLayer.Items.RemoveAt(i);
                flakes.RemoveAt(i);
            }
            foreach (Flake f in flakes)
            {
                f.Y += f.Speed * dt * snowSpeed / 100.0;
                f.X += (f.Drift + Math.Sin(now * 0.65 + f.Phase) * 7) * dt;
                if (f.Y > ch + 8 || f.X < -15 || f.X > cw + 15)
                    ResetFlake(f, cw, ch, false);
                f.Offset = new Vector(f.X, f.Y);
            }
        }

        static void ResetFlake(Flake f, double w, double h, bool initial)
        {
            f.X = random.NextDouble() * w;
            f.Y = initial ? random.NextDouble() * h : -random.NextDouble() * 30 - 5;
            f.Size = 1.2 + random.NextDouble() * 2.8;
            f.Speed = 16 + random.NextDouble() * 29;
            f.Drift = random.NextDouble() * 12 - 6;
            f.Phase = random.NextDouble() * Math.PI * 2;
            using (var dc = f.RenderOpen())
                dc.DrawEllipse(
                    snowBrushes[random.Next(snowBrushes.Length)],
                    null,
                    new Point(0, 0),
                    f.Size / 2,
                    f.Size / 2
                );
        }
    }
}
