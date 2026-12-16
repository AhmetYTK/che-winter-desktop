#if TEST
using System;
using System.IO;
using Microsoft.Win32;

namespace WinterOverlay
{
    public static partial class Program
    {
        const string LoginKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string LoginName = "che Winter Preview";

        static string LoginCommand
        {
            get { return "\"" + typeof(Program).Assembly.Location + "\" /background"; }
        }

        static void SyncLoginSwitch()
        {
            var toggle = FindSwitch("LoginSwitch");
            syncing = true;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(LoginKey))
                {
                    string command = key == null ? null : key.GetValue(LoginName) as string;
                    toggle.IsChecked = string.Equals(command, LoginCommand, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception)
            {
                toggle.IsEnabled = false;
                FindLabel("LoginCaption").Text = "Windows başlangıç ayarlarına erişilemedi.";
            }
            finally
            {
                syncing = false;
            }
        }

        static void ChangeLogin(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(LoginKey))
                {
                    if (enable)
                    {
                        if (LoginCommand.Length > 260)
                            throw new PathTooLongException();
                        key.SetValue(LoginName, LoginCommand, RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(LoginName, false);
                    }
                }
                FindLabel("LoginCaption").Text = enable
                    ? "Oturum açınca sistem tepsisinde başlar."
                    : "Otomatik başlatma kapalı.";
            }
            catch (Exception)
            {
                FindLabel("LoginCaption").Text = "Ayar kaydedilemedi. Dosya konumunu ve izinleri kontrol et.";
            }
            SyncLoginSwitch();
        }
    }
}
#endif
