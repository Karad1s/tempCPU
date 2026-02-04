using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Threading.Tasks;
using System.Windows.Forms;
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

        private HwndSource _source = null!;
        private readonly Computer _computer;

        private ISensor? _cpuSensor;
        private ISensor? _gpuSensor;

        private DateTime _lastPressTime = DateTime.MinValue;

        public event Action? HotKeyPressed;
        public event Action? HotKeyChanged;

        public HotKeyManager()
        {
            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true
            };
            _computer.Open();
        }

        public void Initialize()
        {
            _hotKey = Utils.LoadHotKeyFromRegistry();

            var param = new HwndSourceParameters("HotKeyCaptureWindow")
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
            FindSensors(); // 🔍 Кэшируем сенсоры при старте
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
                if ((DateTime.Now - _lastPressTime).TotalMilliseconds < 300)
                    return IntPtr.Zero;

                _lastPressTime = DateTime.Now;

                Logger.Info("HotKey нажат");
                HotKeyPressed?.Invoke();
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

        public string GetHotKeyName() =>
            ((Keys)_hotKey).ToString();

        public float GetCpuTemperature()
        {
            _cpuSensor?.Hardware.Update();
            return _cpuSensor?.Value ?? 0f;
        }

        public float GetGpuTemperature()
        {
            _gpuSensor?.Hardware.Update();
            return _gpuSensor?.Value ?? 0f;
        }

        private void FindSensors()
        {
            foreach (var hw in _computer.Hardware)
            {
                hw.Update();

                if (hw.HardwareType == HardwareType.Cpu)
                {
                    _cpuSensor = hw.Sensors
                .FirstOrDefault(s => s.SensorType == SensorType.Temperature &&
                                     s.Name.ToLower().Contains("package") || s.Name.ToLower().Contains("cpu"));
                }
                if (_cpuSensor == null)
            {
                 _cpuSensor = hw.Sensors
                    .FirstOrDefault(s => s.SensorType == SensorType.Temperature);
            }

                if (hw.HardwareType == HardwareType.GpuNvidia || hw.HardwareType == HardwareType.GpuAmd)
                {
                    //Ищем главный сенсор температуры GPU
                    _gpuSensor = hw.Sensors
                        .FirstOrDefault(s => s.SensorType == SensorType.Temperature &&
                                            s.Name.ToLower().Contains("gpu"));
                }
            }

            Logger.Info($"CPU Sensor: {_cpuSensor?.Name}, GPU Sensor: {_gpuSensor?.Name}");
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
