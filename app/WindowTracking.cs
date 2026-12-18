using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WinterOverlay
{
    public static partial class Program
    {
        static DispatcherTimer timer,
            santaTimer;
        static IntPtr knownChat,
            giftTarget;
        static DateTime lastSearch = DateTime.MinValue;

        static bool CanDraw(IntPtr hwnd)
        {
            int cloaked;
            return hwnd != IntPtr.Zero
                && IsWindowVisible(hwnd)
                && !IsIconic(hwnd)
                && DwmGetWindowAttribute(hwnd, 14, out cloaked, 4) == 0
                && cloaked == 0;
        }

        static IntPtr overlayHandle,
            targetHandle,
            lastForeground;
        static bool enabled = true,
            showFrost = true,
            targetMatched = false;
        static int density = 1,
            lastX,
            lastY,
            lastW,
            lastH;
        static bool sceneCovered;
        static double lastTick;
        static DateTime lastMatchCheck = DateTime.MinValue;

        static void SetTickInterval(int ms)
        {
            if (timer != null && timer.Interval.TotalMilliseconds != ms)
                timer.Interval = TimeSpan.FromMilliseconds(ms);
        }

        static void Hide()
        {
            ClearComposer();
            sceneCovered = false;
            lastPointer = null;
            PositionCandy(null);
            if (santaActive)
                EndSanta();
            if (gifts.Count > 0)
            {
                gifts.Clear();
                giftArt.InvalidateVisual();
            }
            if (overlay.IsVisible)
                overlay.Hide();
            if (santaWindow != null && santaWindow.IsVisible)
                santaWindow.Hide();
            targetHandle = IntPtr.Zero;
            lastW = lastH = 0;
        }

        static bool Matches(IntPtr h, bool allowMinimized = false)
        {
            if (
                h == IntPtr.Zero
                || h == overlayHandle
                || h == santaHandle
                || !IsWindowVisible(h)
                || (!allowMinimized && IsIconic(h))
            )
                return false;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == 0)
                return false;
            string p;
            try
            {
                using (var proc = Process.GetProcessById((int)pid))
                {
                    p = proc.ProcessName.ToLowerInvariant();
                }
            }
            catch
            {
                return false;
            }
            if (
                p == "chrome"
                || p == "msedge"
                || p == "firefox"
                || p == "brave"
                || p == "opera"
                || p == "vivaldi"
                || p == "arc"
            )
                return false;
            if (p == "chatgpt" || p == "openai.chatgpt" || p.StartsWith("chatgpt."))
                return true;
            if (p != "applicationframehost")
                return false;
            StringBuilder title = new StringBuilder(512);
            GetWindowText(h, title, title.Capacity);
            string t = title.ToString().Trim();
            // Fallback for native app hosts with an exact ChatGPT title; do not match arbitrary chat titles.
            return t.Equals("ChatGPT", StringComparison.OrdinalIgnoreCase)
                || t.EndsWith(" - ChatGPT", StringComparison.OrdinalIgnoreCase);
        }

        static void Tick()
        {
            if (updateExitEvent != null && updateExitEvent.WaitOne(0))
            {
                app.Shutdown();
                return;
            }
            if (showPanelEvent != null && showPanelEvent.WaitOne(0))
                ShowPanel();
            double now = clock.Elapsed.TotalSeconds,
                elapsed = Math.Min(0.30, Math.Max(0, now - lastTick)),
                dt = Math.Min(0.10, elapsed);
            lastTick = now;
            if (!enabled || (!snowOn && !showSanta && !showFrost && !composerOn && !candyCursor))
            {
                if (overlay.IsVisible)
                    Hide();
                SetTickInterval(500);
                return;
            }
            IntPtr fg = GetForegroundWindow();
            if (fg != lastForeground || (DateTime.UtcNow - lastMatchCheck).TotalSeconds > 1)
            {
                lastForeground = fg;
                lastMatchCheck = DateTime.UtcNow;
                targetMatched = Matches(fg);
            }
            bool foreground = targetMatched && CanDraw(fg);
            if (foreground)
                knownChat = fg;
            if (!foreground && strongMode && (DateTime.UtcNow - lastSearch).TotalSeconds >= 1)
            {
                lastSearch = DateTime.UtcNow;
                if (!CanDraw(knownChat) || !Matches(knownChat))
                {
                    knownChat = IntPtr.Zero;
                    EnumWindows(
                        delegate(IntPtr window, IntPtr param)
                        {
                            if (CanDraw(window) && Matches(window))
                            {
                                knownChat = window;
                                return false;
                            }
                            return true;
                        },
                        IntPtr.Zero
                    );
                }
            }
            if (!foreground && (!strongMode || !CanDraw(knownChat)))
            {
                if (inBackground || overlay.IsVisible)
                    Hide();
                inBackground = false;
                SetTickInterval(200);
                return;
            }
            bool back = !foreground;
            inBackground = back;
            bool animating =
                snowOn
                || gifts.Count > 0
                || (santaActive && giftMode)
                || candyCursor
                || (Filling && giftField.Count > 0);
            SetTickInterval(animating ? SnowInterval(lowPower, strongMode, fastSnow) : 200);
            RECT r;
            POINT origin = new POINT();
            int w,
                h;
            IntPtr chosen = back ? knownChat : fg;
            if (!GetClientRect(chosen, out r) || !ClientToScreen(chosen, ref origin))
            {
                Hide();
                return;
            }
            w = r.R - r.L;
            h = r.B - r.T;
            if (w < 100 || h < 100)
            {
                Hide();
                return;
            }
            sceneCovered = false;
            if (
                back
                && fg != IntPtr.Zero
                && fg != chosen
                && (GetWindowLong(fg, GWL_EXSTYLE) & 0x80020) == 0
            )
            {
                RECT cover;
                POINT top = new POINT();
                if (
                    GetClientRect(fg, out cover)
                    && ClientToScreen(fg, ref top)
                    && top.X <= origin.X
                    && top.Y <= origin.Y
                    && top.X + cover.R >= origin.X + w
                    && top.Y + cover.B >= origin.Y + h
                )
                    sceneCovered = true;
            }
            if (!overlay.IsVisible)
                overlay.Show();
            // Keep the non-topmost layer immediately above the client, below covering windows.
            IntPtr above = GetWindow(chosen, 3); // GW_HWNDPREV
            if (
                above != overlayHandle
                || chosen != targetHandle
                || origin.X != lastX
                || origin.Y != lastY
                || w != lastW
                || h != lastH
            )
            {
                uint flags = SWP_NOACTIVATE | SWP_SHOWWINDOW | 0x0200; // SWP_NOOWNERZORDER
                if (above == overlayHandle)
                    flags |= 0x0004; // SWP_NOZORDER
                else if (above != IntPtr.Zero && (GetWindowLong(above, GWL_EXSTYLE) & 8) != 0)
                    above = IntPtr.Zero;
                if (!SetWindowPos(overlayHandle, above, origin.X, origin.Y, w, h, flags))
                {
                    Hide();
                    return;
                }
                if (giftMode && giftTarget != chosen)
                {
                    ClearGifts();
                    giftTarget = chosen;
                }
                targetHandle = chosen;
                lastX = origin.X;
                lastY = origin.Y;
                lastW = w;
                lastH = h;
            }
            double cw = canvas.ActualWidth,
                ch = canvas.ActualHeight;
            if (cw < 1 || ch < 1)
                return;
            if (composer != null)
                composer.Background = back;
            if (!composerOn)
                ClearComposer();
            else if (
                composerTarget != chosen
                || composerClient.X != origin.X
                || composerClient.Y != origin.Y
                || composerClient.Width != w
                || composerClient.Height != h
            )
                UpdateComposer(chosen, new Rect(origin.X, origin.Y, w, h), cw, ch);
            UpdateSnow(cw, ch, now, dt);
            activeTime += elapsed;
            UpdateSanta(cw, ch);
            bool sweep = Filling && (giftField.Count > 0 || gifts.Count > 0);
            Point? pointer = candyCursor || sweep ? ReadPointer(cw, ch) : null;
            PositionCandy(candyCursor ? pointer : null);
            UpdateGifts(cw, ch, dt, sweep ? pointer : null);
        }
    }
}
