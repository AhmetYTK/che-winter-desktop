using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

[assembly: System.Reflection.AssemblyTitle("ChatGPT Winter")]
[assembly: System.Reflection.AssemblyProduct("ChatGPT Winter")]
[assembly: System.Reflection.AssemblyCompany("che studios")]
[assembly: System.Reflection.AssemblyDescription("Independent winter desktop overlay")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.11.0-preview.5")]
[assembly: System.Reflection.AssemblyVersion("0.11.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.11.0.0")]

namespace WinterOverlay
{
    public static partial class Program
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                // Check the effective Windows token, never an account name or setting.
                using (var identity = WindowsIdentity.GetCurrent())
                {
                    if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
                    {
                        Environment.ExitCode = 5; // ERROR_ACCESS_DENIED
                        if (Array.IndexOf(Environment.GetCommandLineArgs(), "/background") < 1)
                            MessageBox.Show(
                                "che Winter yönetici yetkisiyle çalışmaz. Uygulamayı normal şekilde aç.",
                                "che Winter",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information
                            );
                        return;
                    }
                }
                Run();
            }
            catch (Exception ex)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                    File.WriteAllText(
                        Path.Combine(Path.GetDirectoryName(SettingsPath), "winter-error.log"),
                        ex.ToString()
                    );
                }
                catch { }
                System.Windows.MessageBox.Show(
                    "ChatGPT Winter başlatılamadı.\n" + ex.Message,
                    "ChatGPT Winter",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        static System.Threading.EventWaitHandle showPanelEvent,
            updateExitEvent;
#if DIRECT
        static DispatcherTimer updateTimer;
#endif
        static readonly Random random = new Random();
        static readonly Stopwatch clock = Stopwatch.StartNew();
        static Application app;
        static Window overlay;
        static Canvas canvas;
        static Rectangle frost;

        public static void Run()
        {
            bool background = Array.IndexOf(Environment.GetCommandLineArgs(), "/background") >= 1;
            bool first;
            using (
                var mutex = new System.Threading.Mutex(
                    true,
                    "Local\\ChatGPTWinterOverlay_v1",
                    out first
                )
            )
            {
                if (!first)
                {
                    if (background)
                        return;
                    try
                    {
                        using (
                            var signal = System.Threading.EventWaitHandle.OpenExisting(
                                "Local\\ChatGPTWinterShowPanel_v1"
                            )
                        )
                        {
                            signal.Set();
                        }
                    }
                    catch
                    {
                        System.Windows.MessageBox.Show(
                            "ChatGPT Winter zaten açık. Sağ alttaki simgesinden kontrol panelini açabilirsin."
                        );
                    }
                    return;
                }
                showPanelEvent = new System.Threading.EventWaitHandle(
                    false,
                    System.Threading.EventResetMode.AutoReset,
                    "Local\\ChatGPTWinterShowPanel_v1"
                );
#if STORE
                updateExitEvent = new EventWaitHandle(
                    false,
                    EventResetMode.AutoReset,
                    "Local\\CheWinterStoreExit_v1"
                );
#else
                updateExitEvent = new EventWaitHandle(
                    false,
                    EventResetMode.AutoReset,
                    "Local\\ChatGPTWinterUpdateExit_v1"
                );
#endif
                // Prefer per-monitor DPI on modern Windows; fall back gracefully on older hosts.
                try
                {
                    if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                        SetProcessDPIAware();
                }
                catch (EntryPointNotFoundException)
                {
                    try
                    {
                        SetProcessDPIAware();
                    }
                    catch { }
                }
                app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                canvas = new Canvas
                {
                    Background = Brushes.Transparent,
                    IsHitTestVisible = false,
                    ClipToBounds = true,
                };
                overlay = new Window
                {
                    Title = "Winter Overlay",
                    Width = 300,
                    Height = 300,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    Topmost = false,
                    Content = canvas,
                    Focusable = false,
                    IsHitTestVisible = false,
                };
                overlay.SourceInitialized += delegate
                {
                    overlayHandle = new WindowInteropHelper(overlay).Handle;
                    SetWindowLong(
                        overlayHandle,
                        GWL_EXSTYLE,
                        GetWindowLong(overlayHandle, GWL_EXSTYLE)
                            | WS_EX_TRANSPARENT
                            | WS_EX_TOOLWINDOW
                            | WS_EX_NOACTIVATE
                    );
                };
                frost = new Rectangle { IsHitTestVisible = false };
                LinearGradientBrush gradient = new LinearGradientBrush();
                gradient.StartPoint = new Point(0, 0);
                gradient.EndPoint = new Point(0, 1);
                gradient.GradientStops.Add(new GradientStop(Color.FromArgb(40, 178, 220, 255), 0));
                gradient.GradientStops.Add(new GradientStop(Color.FromArgb(0, 178, 220, 255), 1));
                gradient.Freeze();
                frost.Fill = gradient;
                canvas.Children.Add(frost);
                canvas.SizeChanged += delegate
                {
                    ApplyComposer();
                    frost.Width = Math.Max(0, canvas.ActualWidth);
                    frost.Height = Math.Min(30, canvas.ActualHeight);
                };
                composerIce = new IceRim
                {
                    IsHitTestVisible = false,
                    Visibility = Visibility.Collapsed,
                };
                canvas.Children.Add(composerIce);
                Panel.SetZIndex(composerIce, 1);

                snowLayer = new SnowLayer();
                canvas.Children.Add(snowLayer);
                canvas.SizeChanged += delegate
                {
                    snowLayer.Width = canvas.ActualWidth;
                    snowLayer.Height = canvas.ActualHeight;
                };
                pileArt = new GiftArt(true);
                canvas.Children.Add(pileArt);
                Panel.SetZIndex(pileArt, 2);
                giftField = new GiftField();
                canvas.Children.Add(giftField);
                Panel.SetZIndex(giftField, 2);
                giftArt = new GiftArt(false);
                canvas.Children.Add(giftArt);
                Panel.SetZIndex(giftArt, 3);
                ScheduleSanta();
                SetupSanta();
                LoadSettings();
                SetupTray();
                timer = new DispatcherTimer(DispatcherPriority.Background);
                timer.Interval = TimeSpan.FromMilliseconds(lowPower ? 50 : 33);
                timer.Tick += delegate
                {
                    Tick();
                };
                timer.Start();
                santaTimer = new DispatcherTimer(DispatcherPriority.Render);
                santaTimer.Interval = TimeSpan.FromMilliseconds(lowPower ? 33 : 16);
                santaTimer.Tick += delegate
                {
                    AnimateSanta();
                };
                saveTimer = new DispatcherTimer();
                saveTimer.Interval = TimeSpan.FromMilliseconds(400);
                saveTimer.Tick += delegate
                {
                    saveTimer.Stop();
                    SaveSettings();
                };
#if DIRECT
                updateTimer = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
                updateTimer.Interval = TimeSpan.FromHours(1);
                updateTimer.Tick += delegate
                {
                    CheckUpdates();
                };
                updateTimer.Start();
                app.Dispatcher.BeginInvoke(
                    DispatcherPriority.ApplicationIdle,
                    new Action(CheckUpdates)
                );
#endif
                RefreshSettings();
                try
                {
                    if (!background || NotesPending)
                        ShowPanel(background);
                    app.Run();
                }
                finally
                {
#if DIRECT
                    updateTimer.Stop();
#endif
                    if (composer != null)
                        composer.Dispose();
                    if (updateExitEvent != null)
                        updateExitEvent.Dispose();
                    ArrowCursor.Restore();
                    if (candyHandle != null)
                        candyHandle.Dispose();
                    if (candyArrow != null)
                        candyArrow.Dispose();
                    timer.Stop();
                    if (santaTimer != null)
                        santaTimer.Stop();
                    if (saveTimer != null)
                        saveTimer.Stop();
                    SaveSettings();
                    if (tray != null)
                    {
                        tray.Visible = false;
                        tray.Dispose();
                    }
                    if (winterIcon != null)
                        winterIcon.Dispose();
                    if (showPanelEvent != null)
                        showPanelEvent.Dispose();
                }
            }
        }

#if DIRECT
        static void CheckUpdates()
        {
            if (!autoUpdate)
                return;
            try
            {
                string launcher = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "ChatGPT Winter",
                    "ChatGPT Winter.exe"
                );
                if (File.Exists(launcher))
                {
                    var psi = new ProcessStartInfo(launcher, "/check-update");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    using (var proc = Process.Start(psi)) { }
                }
            }
            catch { }
        }
#endif
    }
}
