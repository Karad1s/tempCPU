using wpfApp = System.Windows.Application;
using System.Timers;

namespace tempCPU
{
    public class TemperatureMonitor
    {
        
        private readonly TrayManager _trayManager;

        private readonly System.Timers.Timer _timer;
        
        private readonly Func<float> _getCpuTemp;
        private readonly Func<float> _getGpuTemp; 
    
            public TemperatureMonitor(TrayManager trayManager, Func<float> getCpuTemp, Func<float> getGpuTemp)
        {
            _trayManager = trayManager;
            _getCpuTemp = getCpuTemp;
            _getGpuTemp = getGpuTemp;

            _timer = new System.Timers.Timer(5000); // 5 секунд
            _timer.Elapsed += (_, __) => CheckOverheat();
            _timer.AutoReset = true;
        }

        public void Start() => _timer.Start();

        private void CheckOverheat()
        {
            try
            {
                float cpuTemp = _getCpuTemp();
                float gpuTemp = _getGpuTemp();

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
