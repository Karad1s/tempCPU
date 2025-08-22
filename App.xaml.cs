using System;
using System.Threading;
using System.Windows;
using wpfApp = System.Windows.Application;

namespace tempCPU
{
    public partial class App : wpfApp
    {
        private Mutex? _mutex;
        private const string MutexName = "CPU_TEMP_TRAY_MUTEX";
        private const string EventName = "CPU_TEMP_TRAY_EVENT";

        private HotKeyManager? _hotKeyManager;
        public HotKeyManager HotKeyManager => _hotKeyManager!;

        public TrayManager TrayManager { get; private set; } = null!;
        private TemperatureMonitor _temperatureMonitor = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            Logger.Info("=== Запуск приложения ===");

            

            _mutex = new Mutex(true, MutexName, out bool isNewInstance);
            if (!isNewInstance)
            {
                try
                {
                    using var waitHandle = EventWaitHandle.OpenExisting(EventName);
                    waitHandle.Set();
                }
                catch (WaitHandleCannotBeOpenedException ex)
                {
                    Logger.Error("Не удалось найти EventWaitHandle", ex);
                }
            }

            Logger.Info("ШАГ 1 — стартуем OnStartup");
            _mutex.WaitOne();
            Logger.Info("ШАГ 2 — Mutex создан");

            if (!Utils.IsRunAsAdmin())
            {
                Utils.RelaunchAsAdmin();
                Logger.Info("Перезапуск как админ завершён — выходим из текущего процесса");
                Shutdown();
                Environment.Exit(0);
                return;
            }

            Logger.Info("ШАГ 3 — проверка админа");
            base.OnStartup(e);

            if (!AutostartManager.IsAutostartEnabled())
                AutostartManager.EnableAutostart();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                Logger.Info("ШАГ 4 — инициализация компонентов");

                _hotKeyManager = new HotKeyManager();
                TrayManager = new TrayManager();
                _hotKeyManager.HotKeyPressed += () => TrayManager.ShowCpuAndGpuTemperature();


                TrayManager.SetHotKeyManager(_hotKeyManager);

                HotKeyManager.HotKeyChanged += TrayManager.UpdateShowTemperatureItemText;
                Logger.Info("Вызван UpdateShowTemperatureItemText из HotKey");


                _temperatureMonitor = new TemperatureMonitor(TrayManager);
                TrayManager.Initialize();
                HotKeyManager.Initialize();
                _temperatureMonitor.Start();

                Utils.AddToStartup();

                Logger.Info("=== Приложение полностью готово ===");
            }
            catch (Exception ex)
            {
                Logger.Error("Произошла ошибка при инициализации компонентов", ex);
                System.Windows.MessageBox.Show(
                    $"Ошибка при запуске приложения:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                Shutdown();
            }
        }

        public void AutoUpdate()
        {
            
        }
        protected override void OnExit(ExitEventArgs e)
        {
            Logger.Info("=== Завершение приложения ===");

            TrayManager?.Dispose();
            _hotKeyManager?.Dispose();

            _mutex?.ReleaseMutex();
            base.OnExit(e);
        }
    }
}
