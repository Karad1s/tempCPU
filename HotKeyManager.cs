using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Threading.Tasks;
using Forms = System.Windows.Forms;
using LibreHardwareMonitor.Hardware;

namespace tempCPU
{
    public class HotKeyManager : IDisposable
    {
        private const int HOTKEY_ID = 9000;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint MOD_NONE = 0x0000;

        private uint _hotKey;
        private bool _hotKeyRegistered = false;
        private bool _isPressed = false;

        private HwndSource _source = null!;
        private readonly Computer _computer;

        public event Action? HotKeyPressed;
        public event Action? HotKeyChanged;

        public HotKeyManager()
        {
            _computer = new Computer { IsCpuEnabled = true, IsGpuEnabled = true };
            _computer.Open();
        }

        public void Initialize()
        {
            _hotKey = Utils.LoadHotKeyFromRegistry();

            HwndSourceParameters param = new("HotKeyCaptureWindow")
            {
                Width = 0,
                Height = 0,
                WindowStyle = unchecked((int)0x80000000), // WS_DISABLED
                ParentWindow = IntPtr.Zero,
                UsesPerPixelOpacity = false
            };

            _source = new HwndSource(param);
            _source.AddHook(HwndHook);

            RegisterHotKey(_hotKey);
        }

        private void RegisterHotKey(uint vk)
        {
            if (_hotKeyRegistered)
                NativeMethods.UnregisterHotKey(_source.Handle, HOTKEY_ID);

            if (NativeMethods.RegisterHotKey(_source.Handle, HOTKEY_ID, MOD_NOREPEAT | MOD_NONE, vk))
            {
                _hotKey = vk;
                _hotKeyRegistered = true;
            }
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                if (_isPressed) return IntPtr.Zero;

                _isPressed = true;
                Logger.Info("HotKey нажат");

                HotKeyPressed?.Invoke();

                _ = Task.Delay(200).ContinueWith(_ => _isPressed = false);
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void OpenHotKeyConfig()
        {
            var configWindow = new HotKeyConfigWindow(UpdateHotKey);
            configWindow.ShowDialog();
        }

        private void UpdateHotKey(uint newVk)
        {
            RegisterHotKey(newVk);
            Utils.SaveHotKeyToRegistry(newVk);
            HotKeyChanged?.Invoke();
        }

        public string GetHotKeyName() => ((Forms.Keys)_hotKey).ToString();

        public float GetCpuTemperature() =>
            GetMaxTemperature(HardwareType.Cpu);

        public float GetGpuTemperature() =>
            GetMaxTemperature(HardwareType.GpuNvidia, HardwareType.GpuAmd);

        private float GetMaxTemperature(params HardwareType[] types)
        {
            float result = 0f;

            foreach (var hw in _computer.Hardware)
            {
                if (!Array.Exists(types, t => t ==~ hw.HardwareType))
                    continue;

                hw.Update();

                foreach (var sensor in hw.Sensors)
                {
                    if (sensor.SensorType == SensorType.Temperature && sensor.Value.HasValue)
                    {
                        // Ищем только GPU Core
                        if (sensor.Name.ToLower().Contains("core"))
                        {
                            result = sensor.Value.Value;
                            return result; // Сразу возвращаем
                        }
                    }
                }
            }

            return result;
        }


        public void Dispose()
        {
            if (_hotKeyRegistered)
                NativeMethods.UnregisterHotKey(_source.Handle, HOTKEY_ID);

            _computer.Close();
            _source?.Dispose();
        }
    }
}
