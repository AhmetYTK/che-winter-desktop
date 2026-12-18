using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace WinterOverlay
{
    public static partial class Program
    {
        static Window santaWindow;
        static SantaArt santaArt;
        static IntPtr santaHandle;
        static double santaStart,
            santaLastDraw = -100,
            santaLastOffset = -100;
        static int santaLastPx = int.MinValue,
            santaLastPy = int.MinValue,
            santaLastPw,
            santaLastPh;
        static bool showSanta = true,
            santaActive,
            santaRequested;
        static double activeTime,
            nextSanta,
            santaX,
            santaY,
            santaW,
            santaH,
            lastGift = -100;

        static void SetupSanta()
        {
            santaArt = new SantaArt();
            santaWindow = new Window
            {
                Title = "Winter Santa",
                Width = 270,
                Height = 86,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false,
                ShowActivated = false,
                Topmost = false,
                Content = santaArt,
                Focusable = false,
            };
            santaWindow.SourceInitialized += delegate
            {
                santaHandle = new WindowInteropHelper(santaWindow).Handle;
                SetWindowLong(
                    santaHandle,
                    GWL_EXSTYLE,
                    GetWindowLong(santaHandle, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                );
                HwndSource source = HwndSource.FromHwnd(santaHandle);
                if (source != null)
                    source.AddHook(SantaHook);
            };
            santaArt.MouseLeftButtonDown += delegate(
                object sender,
                System.Windows.Input.MouseButtonEventArgs args
            )
            {
                DropGift();
                args.Handled = true;
            };
        }

        static IntPtr SantaHook(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (msg == 0x0021)
            {
                handled = true;
                return new IntPtr(3);
            } // MA_NOACTIVATE
            return IntPtr.Zero;
        }

        static void ScheduleSanta()
        {
            nextSanta = activeTime + TimeSpan.FromMinutes(3 + 2 * random.NextDouble()).TotalSeconds;
        }

        static void EndSanta()
        {
            santaActive = false;
            if (santaTimer != null)
                santaTimer.Stop();
            if (santaWindow != null && santaWindow.IsVisible)
                santaWindow.Hide();
            ScheduleSanta();
        }

        internal const int RouteCount = 6;
        static int route = -1;
        static bool reverse;
        static readonly bool[] reverseNext = new bool[RouteCount];
        static bool firstCycle = true;
        static double duration;
        static readonly List<int> routes = new List<int>();

        internal static int NextRoute(int previous)
        {
            if (routes.Count == 0)
                for (int i = 0; i < RouteCount; i++)
                    routes.Add(i);
            int index = random.Next(routes.Count);
            if (routes[index] == previous)
                index = (index + 1) % routes.Count;
            int selected = routes[index];
            routes.RemoveAt(index);
            return selected;
        }

        internal static double FlightHeight(int path, double u)
        {
            double smooth = u * u * (3 - 2 * u);
            switch (path)
            {
                case 0:
                    return 0.17;
                case 1:
                    return 0.66 - 0.58 * smooth;
                case 2:
                    return 0.08 + 0.51 * smooth;
                case 3:
                    return 0.48 - 0.39 * Math.Sin(Math.PI * u);
                case 4:
                    return 0.14 + 0.33 * Math.Pow(Math.Sin(Math.PI * u), 2);
                default:
                    return 0.29 + 0.15 * Math.Sin(3 * Math.PI * u);
            }
        }

        static void UpdateSanta(double cw, double ch)
        {
            if (!showSanta)
                return;
            if (santaRequested || (!santaActive && activeTime >= nextSanta))
            {
                santaRequested = false;
                santaActive = true;
                route = NextRoute(route);
                reverse = firstCycle ? random.Next(2) == 1 : reverseNext[route];
                reverseNext[route] = !reverse;
                if (routes.Count == 0)
                    firstCycle = false;
                duration = 5.5 + random.NextDouble() * 1.3;
                lastGift = -100;
                nextDrop = 0;
                santaStart = clock.Elapsed.TotalSeconds;
                santaLastDraw = -100;
                santaLastOffset = -100;
                santaLastPx = santaLastPy = int.MinValue;
                santaLastPw = santaLastPh = 0;
                santaTimer.Interval = TimeSpan.FromMilliseconds(lowPower ? 33 : 16);
                santaTimer.Start();
                AnimateSanta();
            }
        }

        static void AnimateSanta()
        {
            if (
                !santaActive
                || !enabled
                || !showSanta
                || !overlay.IsVisible
                || !CanDraw(targetHandle)
                || (!strongMode && GetForegroundWindow() != targetHandle)
            )
            {
                EndSanta();
                return;
            }
            double cw = canvas.ActualWidth,
                ch = canvas.ActualHeight;
            int w = lastW,
                h = lastH;
            if (cw < 1 || ch < 1 || w < 1 || h < 1)
            {
                EndSanta();
                return;
            }
            double now = clock.Elapsed.TotalSeconds,
                t = now - santaStart;
            double u = t / duration;
            if (u >= 1)
            {
                EndSanta();
                return;
            }
            santaW = Math.Min(270, Math.Min(cw * 0.44, ch * 1.3));
            santaH = santaW * 86 / 270;
            santaX = -santaW - 4 + (cw + santaW + 8) * (reverse ? 1 - u : u);
            double room = Math.Max(0, ch - santaH);
            santaY = room * FlightHeight(route, u) + Math.Min(3, room * 0.04) * Math.Sin(t * 3);
            double left = Math.Max(0, santaX),
                right = Math.Min(cw, santaX + santaW);
            if (right <= left)
            {
                if (santaWindow.IsVisible)
                    santaWindow.Hide();
                return;
            }
            DropAlongRoute(t, cw);
            if (sceneCovered)
            {
                if (santaWindow.IsVisible)
                    santaWindow.Hide();
                return;
            }
            double offset = left - santaX;
            // Move at up to 60 Hz, but redraw vector art only at 30 Hz (20 in eco).
            if (
                now - santaLastDraw >= (lowPower ? 0.05 : 0.032)
                || Math.Abs(offset - santaLastOffset) > 0.25
            )
            {
                santaArt.Reverse = reverse;
                santaArt.FullWidth = santaW;
                santaArt.FullHeight = santaH;
                santaArt.Offset = offset;
                santaArt.Phase = t;
                santaArt.InvalidateVisual();
                santaLastDraw = now;
                santaLastOffset = offset;
            }
            if (!santaWindow.IsVisible)
                santaWindow.Show();
            int px = lastX + (int)Math.Round(left * w / cw),
                py = lastY + (int)Math.Round(santaY * h / ch);
            int pw = Math.Max(1, (int)Math.Round((right - left) * w / cw)),
                ph = Math.Max(1, (int)Math.Round(santaH * h / ch));
            // Keep the clickable sleigh directly above the overlay, under any covering app.
            IntPtr above = GetWindow(overlayHandle, 3);
            if (
                above != santaHandle
                || px != santaLastPx
                || py != santaLastPy
                || pw != santaLastPw
                || ph != santaLastPh
            )
            {
                uint flags = SWP_NOACTIVATE | SWP_SHOWWINDOW | 0x0200;
                if (above == santaHandle)
                    flags |= 0x0004;
                else if (above != IntPtr.Zero && (GetWindowLong(above, GWL_EXSTYLE) & 8) != 0)
                    above = IntPtr.Zero;
                if (pw == santaLastPw && ph == santaLastPh)
                    flags |= 0x0001; // SWP_NOSIZE
                if (!SetWindowPos(santaHandle, above, px, py, pw, ph, flags))
                {
                    santaWindow.Hide();
                    return;
                }
                santaLastPx = px;
                santaLastPy = py;
                santaLastPw = pw;
                santaLastPh = ph;
            }
        }
    }
}
