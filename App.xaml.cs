using System;
using System.Threading;
using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.IO.Compression;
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
            Logger.Info("=== Проверка обновлений ===");
            
            AutoUpdate();
            Logger.Info("=== Проверка обновлений завершена ===");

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
            try
            {
                Logger.Info("=== Проверка обновлений ===");

                string apiUrl = "https://api.github.com/repos/Karad1s/tempCPU/releases/latest";

                using var client = new HttpClient();
                client.DefaultRequestHeaders.UserAgent.ParseAdd("tempCPU-Updater");              

                string json = client.GetStringAsync(apiUrl).Result;
                Logger.Info($"GitHub ответ: {json.Substring(0, Math.Min(200, json.Length))}");
                using var doc = JsonDocument.Parse(json);

                string latestVersion = doc.RootElement.GetProperty("tag_name").GetString() ?? "0.0.0";
                string downloadUrl = doc.RootElement
                    .GetProperty("assets")[0]
                    .GetProperty("browser_download_url").GetString() ?? "";

                Version current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0,0,0);
                Version latest = new Version(latestVersion.TrimStart('v'));

                if (latest > current)
                {
                    Logger.Info($"Доступна новая версия: {latest}, текущая: {current}");
                    string zipPath = Path.Combine(Path.GetTempPath(), "update.zip");

                    // Скачиваем архив
                    var data = client.GetByteArrayAsync(downloadUrl).Result;
                    File.WriteAllBytes(zipPath, data);

                    string extractPath = Path.Combine(Path.GetTempPath(), "update_temp");
                    if (Directory.Exists(extractPath))
                        Directory.Delete(extractPath, true);
                    Directory.CreateDirectory(extractPath);

                    // Распаковываем
                    ZipFile.ExtractToDirectory(zipPath, extractPath);

                    // Копируем поверх текущих файлов
                    string appPath = AppDomain.CurrentDomain.BaseDirectory;
                    foreach (var file in Directory.GetFiles(extractPath, "*", SearchOption.AllDirectories))
                    {
                        string relative = Path.GetRelativePath(extractPath, file);
                        string dest = Path.Combine(appPath, relative);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        File.Copy(file, dest, true);
                    }

                    Logger.Info("Обновление установлено, перезапуск приложения...");

                    // Перезапуск
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = Path.Combine(appPath, "tempCPU.exe"),
                        UseShellExecute = true
                    });

                    Environment.Exit(0);
                }
                else
                {
                    Logger.Info("Обновлений не найдено");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка при автообновлении", ex);
            }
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
