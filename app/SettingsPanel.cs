using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Path = System.IO.Path;

namespace WinterOverlay
{
    public static partial class Program
    {
        static ToggleButton FindSwitch(string name)
        {
            return (ToggleButton)settingsWindow.FindName(name);
        }

        static Slider SliderAt(string name)
        {
            return (Slider)settingsWindow.FindName(name);
        }

        static TextBlock FindLabel(string name)
        {
            return (TextBlock)settingsWindow.FindName(name);
        }

        static Button ButtonAt(string name)
        {
            return (Button)settingsWindow.FindName(name);
        }

        static void BindSwitch(string name, Action<bool> change)
        {
            ToggleButton t = FindSwitch(name);
            RoutedEventHandler handler = delegate
            {
                if (!syncing)
                    change(t.IsChecked == true);
            };
            t.Checked += handler;
            t.Unchecked += handler;
        }

        static void ShowAdvanced(bool advanced)
        {
            ((StackPanel)settingsWindow.FindName("EffectsPage")).Visibility = advanced
                ? Visibility.Collapsed
                : Visibility.Visible;
            ((StackPanel)settingsWindow.FindName("AdvancedPage")).Visibility = advanced
                ? Visibility.Visible
                : Visibility.Collapsed;
            ButtonAt("EffectsTab").Background = advanced
                ? MakeBrush(44, 44, 48)
                : MakeBrush(185, 36, 56);
            ButtonAt("AdvancedTab").Background = advanced
                ? MakeBrush(185, 36, 56)
                : MakeBrush(44, 44, 48);
            ((ScrollViewer)settingsWindow.FindName("PageScroll")).ScrollToTop();
        }

        static void HidePanel()
        {
            if (settingsWindow != null && settingsWindow.IsVisible)
            {
                settingsWindow.Hide();
                SaveSettings();
            }
        }

        static bool quietLaunch;

        static void ShowReleaseNotes(bool show)
        {
            var body = (Grid)settingsWindow.FindName("SettingsBody");
            var footer = (Grid)settingsWindow.FindName("SettingsFooter");
            var notes = (Grid)settingsWindow.FindName("ReleaseNotes");
            settingsWindow.Height = show ? 488 : 705;
            body.Visibility = footer.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
            notes.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        static void ShowPanel(bool background = false)
        {
            try
            {
                if (settingsWindow == null)
                {
                    using (
                        var markup = typeof(Program).Assembly.GetManifestResourceStream(
                            "Winter.Settings.xaml"
                        )
                    )
                    {
                        if (markup == null)
                            throw new InvalidOperationException("Ayar paneli bulunamadı.");
                        settingsWindow = (Window)XamlReader.Load(markup);
                    }
                    composerStatus = FindLabel("ComposerStatus");
#if TEST
                    tray.Text = "che Winter 0.11 · Test";
                    FindLabel("VersionLabel").Text = "CHE WINTER  ·  0.11  ·  ÖNİZLEME 2";
#endif
                    if (winterIcon != null)
                        settingsWindow.Icon = Imaging.CreateBitmapSourceFromHIcon(
                            winterIcon.Handle,
                            Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions()
                        );
                    settingsWindow.MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 20);
                    settingsWindow.MaxWidth = Math.Max(300, SystemParameters.WorkArea.Width - 20);
                    settingsWindow.Closing += delegate(
                        object sender,
                        System.ComponentModel.CancelEventArgs e
                    )
                    {
                        if (!app.Dispatcher.HasShutdownStarted)
                        {
                            e.Cancel = true;
                            HidePanel();
                        }
                    };
                    // A dedicated, fully hit-testable drag surface, separate from the close button.
                    var dragArea = (Grid)settingsWindow.FindName("DragArea");
                    dragArea.PreviewMouseLeftButtonDown += delegate(
                        object sender,
                        System.Windows.Input.MouseButtonEventArgs e
                    )
                    {
                        if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
                            return;
                        e.Handled = true;
                        // Let Windows manage the move loop (including cross-monitor movement).
                        // The panel is borderless, so explicitly initiate a caption move.
                        var hwnd = new WindowInteropHelper(settingsWindow).Handle;
                        if (hwnd == IntPtr.Zero)
                            return;
                        System.Windows.Input.Mouse.Capture(null);
                        ReleaseCapture();
                        SendMessage(hwnd, 0x0112, new IntPtr(0xF012), IntPtr.Zero); // WM_SYSCOMMAND, SC_MOVE | HTCAPTION
                    };
                    ButtonAt("CloseButton").Click += delegate
                    {
                        HidePanel();
                    };
                    ButtonAt("NotesDone").Click += delegate
                    {
                        seenRelease = releaseId;
                        ShowReleaseNotes(false);
                        if (quietLaunch)
                            HidePanel();
                        else
                            SaveSettings();
                    };
                    ButtonAt("DoneButton").Click += delegate
                    {
                        HidePanel();
                    };
                    ButtonAt("SantaTest").Click += delegate
                    {
                        TestSanta();
                    };
                    ButtonAt("EffectsTab").Click += delegate
                    {
                        ShowAdvanced(false);
                    };
                    ButtonAt("AdvancedTab").Click += delegate
                    {
                        ShowAdvanced(true);
                    };
                    ShowAdvanced(false);
                    BindSwitch(
                        "ThemeSwitch",
                        delegate(bool v)
                        {
                            enabled = v;
                            Changed();
                        }
                    );
                    BindSwitch(
                        "SnowSwitch",
                        delegate(bool v)
                        {
                            snowOn = v;
                            Changed();
                        }
                    );
                    BindSwitch(
                        "FrostSwitch",
                        delegate(bool v)
                        {
                            showFrost = v;
                            Changed();
                        }
                    );
                    BindSwitch("SantaSwitch", SetSanta);
                    BindSwitch("EcoSwitch", SetEco);
                    BindSwitch("StrongSwitch", SetStrong);
                    BindSwitch("GiftSwitch", SetGiftMode);
                    BindSwitch(
                        "CandySwitch",
                        delegate(bool value)
                        {
                            candyCursor = value && strongMode;
                            Changed();
                        }
                    );
                    BindSwitch(
                        "FourRows",
                        delegate(bool selected)
                        {
                            if (selected)
                                SetFillWindow(false);
                        }
                    );
                    BindSwitch(
                        "FillWindow",
                        delegate(bool selected)
                        {
                            if (selected)
                                SetFillWindow(true);
                        }
                    );
#if TEST
                    ((Border)settingsWindow.FindName("LoginCard")).Visibility = Visibility.Visible;
                    BindSwitch("LoginSwitch", ChangeLogin);
#endif
                    BindSwitch(
                        "ComposerSwitch",
                        delegate(bool v)
                        {
                            composerOn = v;
                            Changed();
                        }
                    );
#if DIRECT
                    BindSwitch(
                        "UpdateSwitch",
                        delegate(bool v)
                        {
                            autoUpdate = v;
                            Changed();
                            SaveSettings();
                            if (v)
                                CheckUpdates();
                        }
                    );
                    FindLabel("UpdateCaption").Text =
                        "GitHub üzerinden günde bir imzalı sürüm kontrolü.";
#else
                    FindSwitch("UpdateSwitch").Visibility = Visibility.Collapsed;
#if STORE
                    FindLabel("UpdateCaption").Text = "Güncellemeleri Microsoft Store yönetir.";
#else
                    FindLabel("UpdateCaption").Text = "Test sürümünde güncelleme kapalı.";
#endif
#endif
                    SliderAt("DensitySlider").ValueChanged += delegate
                    {
                        if (!syncing)
                        {
                            intensity = (int)Math.Round(SliderAt("DensitySlider").Value);
                            Changed();
                        }
                    };
                    SliderAt("SpeedSlider").ValueChanged += delegate
                    {
                        if (!syncing)
                        {
                            snowSpeed = (int)Math.Round(SliderAt("SpeedSlider").Value);
                            Changed();
                        }
                    };
                    settingsWindow.PreviewKeyDown += delegate(
                        object sender,
                        System.Windows.Input.KeyEventArgs e
                    )
                    {
                        if (e.Key == System.Windows.Input.Key.Escape)
                        {
                            HidePanel();
                            e.Handled = true;
                        }
                    };
                }
                RefreshSettings();
#if TEST
                SyncLoginSwitch();
#endif
                quietLaunch = background;
                ShowReleaseNotes(NotesPending);
                if (!settingsWindow.IsVisible)
                {
                    settingsWindow.ShowActivated = !background && !NotesPending;
                    settingsWindow.Show();
                }
                if (!background && !NotesPending)
                    settingsWindow.Activate();
            }
            catch (Exception ex)
            {
                settingsWindow = null;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                    File.WriteAllText(
                        Path.Combine(Path.GetDirectoryName(SettingsPath), "panel-error.log"),
                        ex.ToString()
                    );
                }
                catch { }
                Notify("Kontrol paneli açılamadı. Tepsi menüsü kullanılabilir.");
            }
        }
    }
}
