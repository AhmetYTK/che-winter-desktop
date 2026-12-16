using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Path = System.IO.Path;

namespace WinterOverlay
{
    public static partial class Program
    {
        static bool lowPower,
            strongMode,
            snowOn = true,
            inBackground;
        static int intensity = 55,
            snowSpeed = 100;
        static Window settingsWindow;
        static bool syncing;
        static DispatcherTimer saveTimer;
#if TEST
        const string SettingsFolder = "CheWinterPreview";
#else
        const string SettingsFolder = "ChatGPTWinter";
#endif
        static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    SettingsFolder,
                    "settings.ini"
                );
            }
        }

        static void Toggle()
        {
            enabled = !enabled;
            Changed();
        }

        static void SetDensity(int v)
        {
            intensity =
                v == 0 ? 25
                : v == 1 ? 55
                : 90;
            Changed();
        }

        static void SetSanta(bool value)
        {
            showSanta = value;
            if (!value)
            {
                santaRequested = false;
                EndSanta();
                gifts.Clear();
                giftArt.InvalidateVisual();
            }
            else
                nextSanta = activeTime + 30 + random.NextDouble() * 60;
            Changed();
        }

        static void TestSanta()
        {
            enabled = true;
            showSanta = true;
            santaRequested = true;
            Changed();
            HidePanel();
            Notify("ChatGPT'ye dön; Noel Baba geliyor!");
        }

        static void SetEco(bool v)
        {
            lowPower = v;
            if (v)
                strongMode = false;
            Changed();
        }

        static void SetStrong(bool v)
        {
            strongMode = v;
            if (v)
                lowPower = false;
            Changed();
        }

        static void Changed()
        {
            RefreshSettings();
            if (saveTimer != null)
            {
                saveTimer.Stop();
                saveTimer.Start();
            }
        }

        static void RefreshSettings()
        {
            density =
                intensity < 40 ? 0
                : intensity < 75 ? 1
                : 2;
            if (toggle != null)
            {
                toggle.Checked = enabled;
                snowToggle.Checked = snowOn;
                frostToggle.Checked = showFrost;
                lightItem.Checked = density == 0;
                normalItem.Checked = density == 1;
                heavyItem.Checked = density == 2;
                economy.Checked = lowPower;
                strongItem.Checked = strongMode;
                fastItem.Enabled = strongMode;
                fastItem.Checked = strongMode && fastSnow;
                santaToggle.Checked = showSanta;
            }
            if (timer != null)
                SetTickInterval(enabled ? (lowPower ? 50 : 33) : 500);
            if (santaTimer != null)
                santaTimer.Interval = TimeSpan.FromMilliseconds(lowPower ? 33 : 16);
            if (frost != null)
                frost.Visibility = showFrost ? Visibility.Visible : Visibility.Collapsed;
            if (!snowOn && canvas != null)
            {
                snowLayer.Items.Clear();
                flakes.Clear();
            }
            if (overlay != null && (!enabled || (inBackground && !strongMode)))
                Hide();
            if (!composerOn)
                ClearComposer();
            if (settingsWindow == null)
                return;
            syncing = true;
            try
            {
                if (composerTarget == IntPtr.Zero)
                    FindLabel("ComposerStatus").Text = composerOn
                        ? lastComposerStatus
                        : "Buzlanma kapalı";
                FindSwitch("ThemeSwitch").IsChecked = enabled;
                FindSwitch("SnowSwitch").IsChecked = snowOn;
                FindSwitch("FrostSwitch").IsChecked = showFrost;
                FindSwitch("SantaSwitch").IsChecked = showSanta;
                FindSwitch("EcoSwitch").IsChecked = lowPower;
                FindSwitch("StrongSwitch").IsChecked = strongMode;
                FindSwitch("ComposerSwitch").IsChecked = composerOn;
                FindSwitch("UpdateSwitch").IsChecked = autoUpdate;
                SliderAt("DensitySlider").Value = intensity;
                SliderAt("SpeedSlider").Value = snowSpeed;
                SliderAt("DensitySlider").IsEnabled = snowOn;
                SliderAt("SpeedSlider").IsEnabled = snowOn;
                FindLabel("DensityValue").Text = intensity + "%";
                FindLabel("SpeedValue").Text = (snowSpeed / 100.0).ToString("0.0") + "×";
                FindLabel("ThemeStatus").Text = enabled
                    ? (
                        strongMode
                            ? "Açık · Kar ve buz arka planda da görünür"
                            : "Açık · Yalnızca ChatGPT masaüstünde"
                    )
                    : "Kapalı · Tüm efektler durduruldu";
                FindLabel("FpsLabel").Text =
                    lowPower ? "20 FPS kar · 30 FPS kızak"
                    : strongMode ? (fastSnow ? "60" : "30") + " FPS kar · 15 FPS arka plan"
                    : "30 FPS kar · 60 FPS kızak";
            }
            finally
            {
                syncing = false;
            }
        }

        static bool ReadFlag(Dictionary<string, string> data, string key, bool fallback)
        {
            string v;
            return data.TryGetValue(key, out v) ? v == "1" : fallback;
        }

        static int ReadNumber(
            Dictionary<string, string> data,
            string key,
            int fallback,
            int min,
            int max
        )
        {
            string v;
            int n;
            return data.TryGetValue(key, out v) && int.TryParse(v, out n)
                ? Math.Max(min, Math.Min(max, n))
                : fallback;
        }

        static void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                    return;
                var data = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0)
                        data[line.Substring(0, i)] = line.Substring(i + 1);
                }
                enabled = ReadFlag(data, "enabled", true);
                snowOn = ReadFlag(data, "snow", true);
                showFrost = ReadFlag(data, "frost", true);
                showSanta = ReadFlag(data, "santa", true);
                lowPower = ReadFlag(data, "eco", false);
                strongMode = ReadFlag(data, "strong", false);
                fastSnow = ReadFlag(data, "fastSnow", false);
                composerOn = ReadFlag(data, "composerFrost", true);
                autoUpdate = ReadFlag(data, "autoUpdate", true);
                if (strongMode)
                    lowPower = false;
                intensity = ReadNumber(data, "intensity", 55, 10, 100);
                snowSpeed = ReadNumber(data, "speed", 100, 50, 150);
            }
            catch { }
        }

        static string Flag(bool v)
        {
            return v ? "1" : "0";
        }

        static void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                string temp = SettingsPath + ".tmp";
                File.WriteAllLines(
                    temp,
                    new string[]
                    {
                        "enabled=" + Flag(enabled),
                        "snow=" + Flag(snowOn),
                        "pile=0",
                        "frost=" + Flag(showFrost),
                        "santa=" + Flag(showSanta),
                        "eco=" + Flag(lowPower),
                        "strong=" + Flag(strongMode),
                        "fastSnow=" + Flag(fastSnow),
                        "composerFrost=" + Flag(composerOn),
                        "autoUpdate=" + Flag(autoUpdate),
                        "intensity=" + intensity,
                        "speed=" + snowSpeed,
                    }
                );
                if (File.Exists(SettingsPath))
                    File.Replace(temp, SettingsPath, null);
                else
                    File.Move(temp, SettingsPath);
            }
            catch
            {
                Notify("Ayarlar kaydedilemedi.");
            }
        }
    }
}
