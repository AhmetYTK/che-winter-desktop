using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;

namespace WinterOverlay
{
    public static partial class Program
    {
        static Forms.ToolStripMenuItem santaToggle,
            giftItem,
            clearGiftsItem;
        static Forms.ToolStripMenuItem strongItem;
        static Forms.ToolStripMenuItem snowToggle,
            economy;
        static System.Drawing.Icon winterIcon;
        static Forms.NotifyIcon tray;
        static Forms.ToolStripMenuItem toggle,
            frostToggle,
            lightItem,
            normalItem,
            heavyItem;
        static Forms.ToolStripMenuItem fastItem;

        static void SetupTray()
        {
            tray = new Forms.NotifyIcon();
            winterIcon = MakeIcon();
            tray.Icon = winterIcon ?? System.Drawing.SystemIcons.Information;
            tray.Text = "ChatGPT Winter v0.11";
            var menu = new Forms.ContextMenuStrip();
            var settings = new Forms.ToolStripMenuItem("Kontrol paneli");
            settings.Click += delegate
            {
                ShowPanel();
            };
            settings.Font = new System.Drawing.Font(settings.Font, System.Drawing.FontStyle.Bold);
            menu.Items.Add(settings);
            menu.Items.Add(new Forms.ToolStripSeparator());
            toggle = new Forms.ToolStripMenuItem("Kış teması açık");
            toggle.Click += delegate
            {
                Toggle();
            };
            menu.Items.Add(toggle);
            snowToggle = new Forms.ToolStripMenuItem("Kar yağışı");
            snowToggle.Click += delegate
            {
                snowOn = !snowOn;
                Changed();
            };
            menu.Items.Add(snowToggle);
            frostToggle = new Forms.ToolStripMenuItem("Buzlu üst kenar");
            frostToggle.Click += delegate
            {
                showFrost = !showFrost;
                Changed();
            };
            menu.Items.Add(frostToggle);
            var densityMenu = new Forms.ToolStripMenuItem("Kar yoğunluğu");
            lightItem = new Forms.ToolStripMenuItem("Hafif");
            normalItem = new Forms.ToolStripMenuItem("Normal");
            heavyItem = new Forms.ToolStripMenuItem("Yoğun");
            lightItem.Click += delegate
            {
                SetDensity(0);
            };
            normalItem.Click += delegate
            {
                SetDensity(1);
            };
            heavyItem.Click += delegate
            {
                SetDensity(2);
            };
            densityMenu.DropDownItems.Add(lightItem);
            densityMenu.DropDownItems.Add(normalItem);
            densityMenu.DropDownItems.Add(heavyItem);
            menu.Items.Add(densityMenu);
            economy = new Forms.ToolStripMenuItem("Düşük güç modu (20 FPS)");
            economy.Click += delegate
            {
                SetEco(!lowPower);
            };
            menu.Items.Add(economy);
            strongItem = new Forms.ToolStripMenuItem("Güçlü PC modu");
            strongItem.Click += delegate
            {
                SetStrong(!strongMode);
            };
            menu.Items.Add(strongItem);
            fastItem = new Forms.ToolStripMenuItem("60 FPS kar ve hediyeler");
            fastItem.Click += delegate
            {
                fastSnow = !fastSnow;
                Changed();
            };
            menu.Items.Add(fastItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            santaToggle = new Forms.ToolStripMenuItem("Noel Baba ve geyikler");
            santaToggle.Click += delegate
            {
                SetSanta(!showSanta);
            };
            menu.Items.Add(santaToggle);
            giftItem = new Forms.ToolStripMenuItem("Hediye modu");
            giftItem.Click += delegate
            {
                SetGiftMode(!giftMode);
            };
            menu.Items.Add(giftItem);
            clearGiftsItem = new Forms.ToolStripMenuItem("Hediyeleri temizle");
            clearGiftsItem.Click += delegate
            {
                ClearGifts();
            };
            menu.Items.Add(clearGiftsItem);
            var testSanta = new Forms.ToolStripMenuItem("Noel Baba'yı şimdi göster");
            testSanta.Click += delegate
            {
                TestSanta();
            };
            menu.Items.Add(testSanta);
            menu.Items.Add(new Forms.ToolStripSeparator());
            var exit = new Forms.ToolStripMenuItem("Çıkış");
            exit.Click += delegate
            {
                app.Shutdown();
            };
            menu.Items.Add(exit);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate
            {
                ShowPanel();
            };
            tray.Visible = true;
        }

        static System.Drawing.Icon MakeIcon()
        {
            try
            {
                using (var bitmap = new System.Drawing.Bitmap(32, 32))
                using (var g = System.Drawing.Graphics.FromImage(bitmap))
                using (
                    var red = new System.Drawing.SolidBrush(
                        System.Drawing.Color.FromArgb(207, 41, 60)
                    )
                )
                using (var pen = new System.Drawing.Pen(System.Drawing.Color.White, 1.7f))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(red, 1, 1, 30, 30);
                    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    for (int i = 0; i < 6; i++)
                    {
                        double a = i * Math.PI / 3;
                        float x = (float)Math.Cos(a),
                            y = (float)Math.Sin(a);
                        g.DrawLine(pen, 16, 16, 16 + 10 * x, 16 + 10 * y);
                        for (int j = -1; j <= 1; j += 2)
                        {
                            double b = a + j * Math.PI / 4;
                            g.DrawLine(
                                pen,
                                16 + 7 * x,
                                16 + 7 * y,
                                16 + 7 * x - 4 * (float)Math.Cos(b),
                                16 + 7 * y - 4 * (float)Math.Sin(b)
                            );
                        }
                    }
                    IntPtr h = bitmap.GetHicon();
                    try
                    {
                        return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(h).Clone();
                    }
                    finally
                    {
                        DestroyIcon(h);
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        static void Notify(string message)
        {
            tray.BalloonTipTitle = "ChatGPT Winter";
            tray.BalloonTipText = message;
            tray.ShowBalloonTip(4500);
        }
    }
}
