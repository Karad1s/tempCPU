// Utils.cs
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;

namespace tempCPU
{
    public static class Utils
    {
        public static bool IsRunAsAdmin()
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        public static void RelaunchAsAdmin()
        {
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            var psi = new ProcessStartInfo(exePath)
            {
                Verb = "runas",
                UseShellExecute = true
            };

            try
            {
                Process.Start(psi);
                Environment.Exit(0); // <-- Закрываем текущий процесс
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Не удалось перезапустить с правами администратора:\n" + ex.Message);
            }
        }


        public static void AddToStartup()
        {
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            using var rk = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
            rk?.SetValue("CpuTempTrayWpf", exePath);
        }

        public static void SaveHotKeyToRegistry(uint vk)
        {
            using var rk = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\CpuTempTrayWpf");
            rk?.SetValue("HotKey", vk, RegistryValueKind.DWord);
        }

        public static uint LoadHotKeyFromRegistry()
        {
            using var rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\CpuTempTrayWpf");
            var value = rk?.GetValue("HotKey");
            if (value != null && uint.TryParse(value.ToString(), out uint vk))
                return vk;
            return 0x6B; // VK_ADD
        }

        public static Icon LoadAppIconSafe()
        {
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "Icon.ico");
                if (File.Exists(iconPath))
                    return new Icon(iconPath);
            }
            catch { }
            return SystemIcons.Information;
        }
    }
    public static class TaskbarHelper
{
    [DllImport("shell32.dll")]
    private static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

    private const int ABM_GETTASKBARPOS = 5;

    private enum ABE : int
    {
        Left = 0,
        Top = 1,
        Right = 2,
        Bottom = 3
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public ABE uEdge;
        public RECT rc;
        public int lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
{
    public int left;
    public int top;
    public int right;
    public int bottom;
}
    public static Rect GetTaskbarPosition()
{
    APPBARDATA data = new APPBARDATA();
    data.cbSize = Marshal.SizeOf(typeof(APPBARDATA));

    IntPtr result = SHAppBarMessage(ABM_GETTASKBARPOS, ref data);
    if (result == IntPtr.Zero)
        return Rect.Empty; // <-- безопасный выход

    var rect = data.rc;
    return new Rect(rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
}

    public static string GetTaskbarEdge()
    {
        APPBARDATA data = new APPBARDATA();
        data.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
        SHAppBarMessage(ABM_GETTASKBARPOS, ref data);
        return data.uEdge.ToString();
    }
}
}
