using System;
using System.Drawing;
using System.IO;
using System.Linq;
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
        }

        public void SetHotKeyManager(HotKeyManager manager)
        {
            _hotKeyManager = manager;
        }

        public void Initialize()
        {
            if (_hotKeyManager == null)
                throw new InvalidOperationException("HotKeyManager не установлен");


            _showTempMenuItem = new Forms.ToolStripMenuItem(GetShowTempText());
            _showTempMenuItem.Click += (_, __) => ShowCpuAndGpuTemperature();

            var exitItem = new Forms.ToolStripMenuItem("Выход");
            exitItem.Click += (_, __) => System.Windows.Application.Current.Shutdown();

            var contextMenu = new Forms.ContextMenuStrip();
            contextMenu.Items.Add(_showTempMenuItem);
            contextMenu.Items.Add(new Forms.ToolStripSeparator());
            contextMenu.Items.Add(exitItem);

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = Utils.LoadAppIconSafe(),
                Visible = true,
                Text = "CPU Temp",
                ContextMenuStrip = contextMenu
            };

            _trayIcon.MouseClick += TrayIcon_MouseClick;
        }

        private string GetShowTempText()
        {
            if (_hotKeyManager != null)
                return $"Показать температуру CPU/GPU ({_hotKeyManager.GetHotKeyName()})";
            return "Показать температуру CPU/GPU";
        }

        public void UpdateShowTemperatureItemText()
        {
            if (_hotKeyManager != null && _showTempMenuItem != null)
                _showTempMenuItem.Text = GetShowTempText();
        }

        public void ShowCpuAndGpuTemperature()
        {
            if (_hotKeyManager == null)
                return;

            float cpuTemp = _hotKeyManager.GetCpuTemperature();
            float gpuTemp = _hotKeyManager.GetGpuTemperature();

            string message = $"CPU: {cpuTemp:F1} °C | GPU: {gpuTemp:F1} °C";
            Logger.Info($"Температуры — {message}");

            ShowNotification(message);
        }

        public void OnHotKeyChanged()
        {
            UpdateShowTemperatureItemText();
        }

        private void ShowNotification(string message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var window = new NotificationWindow(message);
                window.Show();
            });
        }

        private void TrayIcon_MouseClick(object? sender, Forms.MouseEventArgs e)
        {
            if (e.Button == Forms.MouseButtons.Left)
            {

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var window = new CustomTrayMenuWindow();
                    window.ShowNearCursor();
                });
            }
            else if (e.Button == Forms.MouseButtons.Right)
            {
            }
        }

        public void Dispose()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }
    }
}
