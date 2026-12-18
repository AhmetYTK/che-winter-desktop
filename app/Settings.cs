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
        static readonly string releaseId = System
            .Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(
                typeof(Program).Assembly
            )
            .InformationalVersion;
        static string seenRelease = releaseId;
        static bool NotesPending
        {
            get { return seenRelease != releaseId; }
        }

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
                ClearGifts();
            }
            else
                ScheduleSanta();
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
            if (!strongMode)
                candyCursor = false;
            ApplyCandyCursor();
            if (giftMode && !CanCollect)
            {
                giftMode = false;
                ClearGifts();
            }
            if (!enabled)
                ClearGifts();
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
                giftItem.Enabled = CanCollect;
                giftItem.Checked = giftMode;
                clearGiftsItem.Enabled = giftMode;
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
                FindSwitch("CandySwitch").IsEnabled = strongMode;
                FindSwitch("CandySwitch").IsChecked = candyCursor;
                FindSwitch("GiftSwitch").IsEnabled = CanCollect;
                FindSwitch("GiftSwitch").IsChecked = giftMode;
                FindLabel("GiftCaption").Text =
                    !strongMode ? "Güçlü PC modunu açarak kullanabilirsin."
                    : !showSanta ? "Önce Noel Baba ve geyikleri aç."
                    : !giftMode ? "Kızak geçerken hediyeler bırakır."
                    : fillWindow ? "Hediyeleri dağıtmak için fareyi üzerlerinde gezdir."
                    : "Hediyeler altta en fazla dört sıra birikir.";
                ((Border)settingsWindow.FindName("GiftOptions")).Visibility = giftMode
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                FindSwitch("FourRows").IsChecked = !fillWindow;
                FindSwitch("FillWindow").IsChecked = fillWindow;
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
                            ? "Açık · Efektler arka planda da devam eder"
                            : "Açık · Yalnızca ChatGPT masaüstünde"
                    )
                    : "Kapalı · Tüm efektler durduruldu";
                FindLabel("FpsLabel").Text =
                    lowPower ? "20 FPS kar · 30 FPS kızak"
                    : strongMode ? (fastSnow ? "60" : "30") + " FPS · Ön ve arka plan"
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
                // Older installations saved "enabled" before release acknowledgments existed.
                if (data.ContainsKey("enabled"))
                    data.TryGetValue("seenRelease", out seenRelease);
                enabled = ReadFlag(data, "enabled", true);
                snowOn = ReadFlag(data, "snow", true);
                showFrost = ReadFlag(data, "frost", true);
                showSanta = ReadFlag(data, "santa", true);
                lowPower = ReadFlag(data, "eco", false);
                strongMode = ReadFlag(data, "strong", false);
                giftMode = ReadFlag(data, "giftMode", false) && strongMode && showSanta;
                fillWindow = ReadFlag(data, "fillWindow", false);
                candyCursor = strongMode && ReadFlag(data, "candyArrow", false);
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
                        "seenRelease=" + seenRelease,
                        "snow=" + Flag(snowOn),
                        "pile=0",
                        "frost=" + Flag(showFrost),
                        "santa=" + Flag(showSanta),
                        "eco=" + Flag(lowPower),
                        "strong=" + Flag(strongMode),
                        "giftMode=" + Flag(giftMode),
                        "fillWindow=" + Flag(fillWindow),
                        "candyArrow=" + Flag(candyCursor),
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
