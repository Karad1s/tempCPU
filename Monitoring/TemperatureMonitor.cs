using wpfApp = System.Windows.Application;
using System.Timers;

namespace tempCPU
{
    public class TemperatureMonitor
    {
        
        private readonly TrayManager _trayManager;

        private readonly System.Timers.Timer _timer;

    
            public TemperatureMonitor(TrayManager trayManager)
        {
            _trayManager = trayManager;

            _timer = new System.Timers.Timer(5000); // 5 секунд
            _timer.Elapsed += (_, __) => CheckOverheat();
            _timer.AutoReset = true;
        }

        public void Start() => _timer.Start();

        private void CheckOverheat()
        {
            try
            {
                float cpuTemp = ((App)wpfApp.Current).HotKeyManager.GetCpuTemperature();
                float gpuTemp = ((App)wpfApp.Current).HotKeyManager.GetGpuTemperature();

                bool show = false;

               
                if (cpuTemp >= 90)
                {
                    Logger.Warn($"Обнаружен перегрев CPU: {cpuTemp:F1}°C");
                    show = true;
                }

                if (gpuTemp >= 85)
                {
                    Logger.Warn($"Перегрев GPU: {gpuTemp:F1}°C");
                    show = true;
                }

                if (show)
                    _trayManager.ShowCpuAndGpuTemperature();
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка при проверке температуры", ex);
            }
        }
    }
}
