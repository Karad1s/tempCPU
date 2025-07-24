using System;
using System.Drawing;
using System.IO;
using Forms = System.Windows.Forms;


namespace tempCPU
{
    public class TrayManager : IDisposable
    {
        private HotKeyManager? _hotKeyManager;
        private Forms.NotifyIcon _trayIcon = null!;
        private Forms.ToolStripMenuItem _showTempMenuItem = null!;

        public TrayManager()
        {
            // Пустой конструктор — всё инициализируем позже
        }

        public void SetHotKeyManager(HotKeyManager manager)
        {
            _hotKeyManager = manager;
        }

        public void Initialize()
        {
            if (_hotKeyManager == null)
                throw new InvalidOperationException("HotKeyManager не установлен");

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = Utils.LoadAppIconSafe(),
                Visible = true,
                Text = "CPU Temp"
            };

            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    var window = new CustomTrayMenuWindow();
                    window.ShowNearTray();
                }
            };
        }

        public void UpdateShowTemperatureItemText()
        {
            if (_hotKeyManager != null && _showTempMenuItem != null)
                _showTempMenuItem.Text = $"Показать температуру CPU/GPU ({_hotKeyManager.GetHotKeyName()})";
        }

        public void ShowCpuAndGpuTemperature()
        {
            if (_hotKeyManager == null)
                return;

            float cpuTemp = _hotKeyManager.GetCpuTemperature();
            float gpuTemp = _hotKeyManager.GetGpuTemperature();

            string message = $"CPU: {cpuTemp:F1} °C | GPU: {gpuTemp:F1} °C";
            Logger.Info($"Температуры — {message}");

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var window = new NotificationWindow(message);
                window.Show();
            });
        }

        public void OnHotKeyChanged()
        {
            UpdateShowTemperatureItemText();
        }

        public void Dispose()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        private void ShowCustomNotification(string message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var window = new NotificationWindow(message);
                window.Show();
            });
        }

        private void TrayIcon_MouseClick(object? sender, Forms.MouseEventArgs e)
        {
            if (e.Button == Forms.MouseButtons.Right)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var menuWindow = new CustomTrayMenuWindow();
                    menuWindow.Show();
                });
            }
        }
    }
}
