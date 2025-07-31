using Microsoft.Win32;
using System;
using System.IO;

namespace tempCPU
{
    public static class AutostartManager
    {
        private const string AppName = "CpuTempTrayWpf";

        public static void EnableAutostart()
        {
            try
            {
                string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (!File.Exists(exePath)) return;

                RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                rk.SetValue(AppName, $"\"{exePath}\"");
                Logger.Info("Autostart включён.");
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось включить автозапуск", ex);
            }
        }

        public static void DisableAutostart()
        {
            try
            {
                RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                rk.DeleteValue(AppName, false);
                Logger.Info("Autostart отключён.");
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось отключить автозапуск", ex);
            }
        }

        public static bool IsAutostartEnabled()
        {
            try
            {
                RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
                string value = rk?.GetValue(AppName) as string;
                return !string.IsNullOrEmpty(value);
            }
            catch
            {
                return false;
            }
        }
    }
}
