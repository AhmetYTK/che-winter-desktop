using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WinterOverlay
{
    public static partial class Program
    {
        static ComposerTracker composer;
        static IceRim composerIce;
        static bool composerOn = true,
            autoUpdate = true;
        static Rect shownComposer = Rect.Empty;
        static TextBlock composerStatus;
        static string lastComposerStatus = "ChatGPT bekleniyor";
        static DispatcherTimer composerExpiry;
        static IntPtr composerTarget;
        static Rect composerClient = Rect.Empty;

        static void ClearComposer()
        {
            if (composerTarget == IntPtr.Zero)
                return;
            if (composerExpiry != null)
                composerExpiry.Stop();
            composer.SetTarget(IntPtr.Zero, Rect.Empty);
            if (composerStatus != null)
                composerStatus.Text = composerOn ? lastComposerStatus : "Buzlanma kapalı";
            composerTarget = IntPtr.Zero;
            composerClient = Rect.Empty;
            shownComposer = Rect.Empty;
            if (composerIce != null)
                composerIce.Visibility = Visibility.Collapsed;
        }

        static void UpdateComposer(IntPtr hwnd, Rect client, double cw, double ch)
        {
            if (!composerOn || hwnd == IntPtr.Zero || cw <= 0 || ch <= 0)
            {
                ClearComposer();
                return;
            }
            if (composer == null)
                composer = new ComposerTracker(app.Dispatcher, ApplyComposer)
                {
                    Background = inBackground,
                };
            if (hwnd != composerTarget || client != composerClient)
            {
                composerTarget = hwnd;
                composerClient = client;
                shownComposer = Rect.Empty;
                composerIce.Visibility = Visibility.Collapsed;
                composer.SetTarget(hwnd, client);
            }
        }

        // Called only for new measurements, invalidations, or WPF layout changes.
        static void ApplyComposer()
        {
            if (composerTarget == IntPtr.Zero || composer == null)
                return;
            IntPtr hwnd = composerTarget;
            Rect client = composerClient;
            double cw = canvas.ActualWidth,
                ch = canvas.ActualHeight;
            var result = composer.Latest;
            bool valid =
                cw > 0
                && ch > 0
                && (GetForegroundWindow() == hwnd || strongMode)
                && targetHandle == hwnd
                && overlay.IsVisible
                && result != null
                && result.Handle == hwnd
                && result.Client == client
                && !result.Bounds.IsEmpty
                && (DateTime.UtcNow - result.At).TotalSeconds < 4;
            if (result != null && result.Handle == hwnd && result.Client == client)
            {
                lastComposerStatus = "Son kontrol · " + result.Status;
                if (composerStatus != null && composerStatus.Text != lastComposerStatus)
                    composerStatus.Text = lastComposerStatus;
            }
            if (composerExpiry != null)
                composerExpiry.Stop();
            if (!valid)
            {
                composerIce.Visibility = Visibility.Collapsed;
                shownComposer = Rect.Empty;
                return;
            }
            if (composerExpiry == null)
            {
                composerExpiry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                composerExpiry.Tick += delegate
                {
                    composerExpiry.Stop();
                    composerIce.Visibility = Visibility.Collapsed;
                    shownComposer = Rect.Empty;
                };
            }
            composerExpiry.Start();
            Rect b = result.Bounds;
            Rect mapped = new Rect(
                (b.X - client.X) * cw / client.Width,
                (b.Y - client.Y) * ch / client.Height,
                b.Width * cw / client.Width,
                b.Height * ch / client.Height
            );
            if (mapped != shownComposer)
            {
                shownComposer = mapped;
                Canvas.SetLeft(composerIce, mapped.X + 1);
                Canvas.SetTop(composerIce, mapped.Y + 1);
                composerIce.Width = Math.Max(0, mapped.Width - 2);
                composerIce.Height = Math.Max(0, mapped.Height - 2);
            }
            if (composerIce.Visibility != Visibility.Visible)
                composerIce.Visibility = Visibility.Visible;
        }
    }
}
