using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Tracker = WinterOverlay.Program.ComposerTracker;
using Winter = WinterOverlay.Program;

// Exercise the real UI Automation worker against a local, empty WPF composer.
public static class ComposerTest
{
    static void CheckEffects()
    {
        int previous = -1;
        for (int pass = 0; pass < 20; pass++)
        {
            var seen = new bool[Winter.RouteCount];
            for (int n = 0; n < seen.Length; n++)
            {
                int path = Winter.NextRoute(previous);
                if (seen[path] || path == previous)
                    throw new Exception("Route repeated");
                seen[path] = true;
                previous = path;
                for (int i = 0; i <= 600; i++)
                {
                    double y = Winter.FlightHeight(path, i / 600.0);
                    if (!(y >= 0.04 && y <= 0.96))
                        throw new Exception("Flight outside window");
                }
            }
        }
        if (
            Winter.SnowInterval(false, true, false) != 33
            || Winter.SnowInterval(false, true, true) != 16
            || Winter.SnowInterval(false, false, true) != 33
            || Winter.SnowInterval(true, false, false) != 50
        )
            throw new Exception("Unexpected interval");
        Console.WriteLine("Flight paths and frame intervals passed");
    }

    [STAThread]
    public static int Main(string[] args)
    {
        string scenario = args.Length == 0 ? "standard" : args[0];
        Console.WriteLine("Composer test: " + scenario);
        if (scenario == "background")
            return Winter.CheckBackground();
        if (scenario == "gift-preview")
            return Winter.RenderGiftPreview();
        if (scenario == "standard")
            Winter.CheckGifts();
        CheckEffects();
        var app = new Application();
        var client = new Grid();
        var window = new Window
        {
            Width = 740,
            Height = 520,
            Content = client,
            Left = 5,
            Top = 5,
        };
        var field = new TextBox { Margin = new Thickness(8, 5, 8, 36), AcceptsReturn = true };
        AutomationProperties.SetAutomationId(field, "prompt-textarea");
        var contents = new Grid();
        contents.Children.Add(field);
        contents.Children.Add(
            new Button
            {
                Width = 35,
                Height = 24,
                VerticalAlignment = VerticalAlignment.Bottom,
            }
        );
        var box = new GroupBox
        {
            Width = 560,
            Height = 100,
            Content = contents,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 25),
        };
        if (scenario == "inline")
        {
            AutomationProperties.SetAutomationId(field, "");
            field.Margin = new Thickness(55, 0, 115, 0);
            contents.Children.Clear();
            contents.Children.Add(field);
            contents.Children.Add(
                new Button
                {
                    Width = 32,
                    Height = 28,
                    HorizontalAlignment = HorizontalAlignment.Left,
                }
            );
            contents.Children.Add(
                new Button
                {
                    Width = 32,
                    Height = 28,
                    HorizontalAlignment = HorizontalAlignment.Right,
                }
            );
        }
        if (scenario == "field")
            contents.Children.RemoveAt(1);
        if (scenario == "extra")
            client.Children.Add(
                new TextBox
                {
                    Width = 350,
                    Height = 32,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            );
        var attachments = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        if (scenario == "attachments")
            contents.Children.Add(attachments);
        client.Children.Add(box);
        if (scenario == "sample")
        {
            window.ShowActivated = false;
            return app.Run(window);
        }
        window.Show();
        window.UpdateLayout();
        var hwnd = new WindowInteropHelper(window).Handle;
        var area = new Rect(
            client.PointToScreen(new Point()),
            client.PointToScreen(new Point(client.ActualWidth, client.ActualHeight))
        );
        var clock = Stopwatch.StartNew();
        int step = 0;
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        Tracker worker = null;
        timeout.Tick += delegate
        {
            var last = worker.Latest;
            Console.Error.WriteLine(
                "Composer timeout, stage {0}, result {1}",
                step,
                last == null ? "pending" : last.Status
            );
            app.Shutdown(1);
        };
        worker = new Tracker(
            app.Dispatcher,
            delegate
            {
                var result = worker.Latest;
                if (
                    scenario == "attachments"
                    && step > 0
                    && step < 5
                    && (result == null || result.Bounds.IsEmpty)
                )
                {
                    Console.Error.WriteLine(
                        "Frost blinked at stage {0}: {1}",
                        step,
                        result == null ? "no result" : result.Status
                    );
                    app.Shutdown(4);
                    return;
                }
                if (result == null)
                    return;
                if (step == 4 && scenario == "extra" && !result.Bounds.IsEmpty)
                {
                    Console.Error.WriteLine("Unrelated field was selected");
                    app.Shutdown(3);
                    return;
                }
                if (step == (scenario == "attachments" ? 5 : 4))
                {
                    if (result.Bounds.IsEmpty)
                    {
                        Console.WriteLine("Hidden input cleared the measurement");
                        app.Shutdown(0);
                    }
                    return;
                }
                FrameworkElement measured = scenario == "field" ? (FrameworkElement)field : box;
                var expected = new Rect(
                    measured.PointToScreen(new Point()),
                    measured.PointToScreen(new Point(measured.ActualWidth, measured.ActualHeight))
                );
                if (result.Bounds.IsEmpty)
                    return;
                if (
                    Math.Abs(result.Bounds.Top - expected.Top) > 1
                    || Math.Abs(result.Bounds.Height - expected.Height) > 1
                    || Math.Abs(result.Bounds.Left - expected.Left) > 1
                    || Math.Abs(result.Bounds.Width - expected.Width) > 1
                )
                {
                    Console.Error.WriteLine(
                        "Stale bounds: " + result.Bounds + " expected " + expected
                    );
                    app.Shutdown(2);
                    return;
                }
                Console.WriteLine(
                    "Stage {0}: {1} after {2} ms",
                    step,
                    result.Bounds,
                    clock.ElapsedMilliseconds
                );
                step++;
                timeout.Stop();
                timeout.Start();
                clock.Restart();
                if (scenario == "attachments")
                {
                    if (step <= 2)
                    {
                        var preview = new Grid { Width = 74, Height = 68 };
                        preview.Children.Add(new Image { Width = 64, Height = 64 });
                        preview.Children.Add(
                            new Button
                            {
                                Width = 18,
                                Height = 18,
                                HorizontalAlignment = HorizontalAlignment.Right,
                                VerticalAlignment = VerticalAlignment.Top,
                            }
                        );
                        attachments.Children.Add(preview);
                    }
                    else if (step <= 4)
                        attachments.Children.RemoveAt(0);
                    if (step == 5)
                        field.Visibility = Visibility.Collapsed;
                    else
                    {
                        double extra =
                            attachments.Children.Count == 0 ? 0
                            : attachments.Children.Count == 1 ? 74
                            : 92;
                        box.Height = 100 + extra;
                        field.Margin = new Thickness(8, 5 + extra, 8, 36);
                    }
                    box.UpdateLayout();
                    return;
                }
                if (step == 1)
                    box.Height = 172; // multiline expansion
                if (step == 2)
                    box.Height = 100; // shrink after send
                if (step == 3)
                {
                    box.Height = 130;
                    box.UpdateLayout();
                    box.Height = 200;
                    box.UpdateLayout();
                    box.Height = 155;
                }
                if (step == 4)
                    field.Visibility = Visibility.Collapsed;
                box.UpdateLayout();
            }
        );
        timeout.Start();
        worker.SetTarget(hwnd, area);
        try
        {
            return app.Run();
        }
        finally
        {
            worker.Dispose();
        }
    }
}

// Run the real overlay while the settings window stays in front of a second process.
namespace WinterOverlay
{
    public static partial class Program
    {
        internal static int CheckBackground()
        {
            string samplePath = System.IO.Path.GetFullPath("ChatGPT.WinterSample.exe");
            System.IO.File.Copy(
                System.Reflection.Assembly.GetExecutingAssembly().Location,
                samplePath,
                true
            );
            var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            var timeout = Stopwatch.StartNew();
            int phase = 0;
            Process sample = null;
            tick.Tick += delegate
            {
                if (timeout.Elapsed.TotalSeconds > 18)
                {
                    Console.Error.WriteLine(
                        "Background timeout at " + phase + " / " + lastComposerStatus
                    );
                    tick.Stop();
                    app.Shutdown();
                    return;
                }
                if (phase == 0)
                {
                    enabled = true;
                    strongMode = true;
                    snowOn = false;
                    composerOn = true;
                    showFrost = true;
                    RefreshSettings();
                    sample = Process.Start(
                        new ProcessStartInfo(samplePath, "sample")
                        {
                            UseShellExecute = false,
                            CreateNoWindow = true,
                        }
                    );
                    phase = 1;
                    return;
                }
                if (
                    phase == 1
                    && inBackground
                    && composerIce.IsVisible
                    && frost.IsVisible
                    && !shownComposer.IsEmpty
                )
                {
                    Console.WriteLine("Both frost layers visible behind panel without snow");
                    SetStrong(false);
                    phase = 2;
                    return;
                }
                if (phase == 2 && !overlay.IsVisible && composerTarget == IntPtr.Zero)
                {
                    Console.WriteLine("Normal mode cleared background tracking");
                    snowOn = true;
                    SetStrong(true);
                    phase = 3;
                    return;
                }
                if (phase == 3 && inBackground && composerIce.IsVisible && flakes.Count > 0)
                {
                    if (timer.Interval.TotalMilliseconds != 33)
                        throw new Exception("Unexpected 30 FPS background interval");
                    fastSnow = true;
                    SetGiftMode(true);
                    SetFillWindow(true);
                    santaRequested = true;
                    phase = 6;
                    return;
                }
                if (phase == 6 && inBackground && santaActive && giftField.Count > 0)
                {
                    if (
                        timer.Interval.TotalMilliseconds != 16
                        || !santaWindow.IsVisible
                        || GetWindow(overlayHandle, 3) != santaHandle
                        || (GetWindowLong(santaHandle, GWL_EXSTYLE) & 8) != 0
                        || (GetWindowLong(overlayHandle, GWL_EXSTYLE) & WS_EX_TRANSPARENT) == 0
                    )
                        throw new Exception("Background speed, click-through or stacking failed");
                    Console.WriteLine(
                        "Background snow, frost, sleigh and gifts passed at both intervals"
                    );
                    sample.CloseMainWindow();
                    phase = 4;
                    return;
                }
                if (
                    phase == 4
                    && sample.HasExited
                    && !overlay.IsVisible
                    && composerTarget == IntPtr.Zero
                )
                {
                    Console.WriteLine("Closing target cleared both layers");
                    tick.Stop();
                    phase = 5;
                    SetStrong(false);
                    app.Shutdown();
                }
            };
            tick.Start();
            try
            {
                Run();
                return phase == 5 ? 0 : 1;
            }
            finally
            {
                if (sample != null && !sample.HasExited)
                    sample.Kill();
            }
        }
    }
}
