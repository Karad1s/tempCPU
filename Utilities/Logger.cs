using System;
using System.IO;
using System.Threading.Tasks;

namespace tempCPU
{
    public static class Logger
    {
        private static readonly string LogDirectory;
        private static readonly string LogFilePath;
        private static readonly object LockObj = new();

        public static bool EnableConsoleOutput { get; set; } = false;

        static Logger()
        {
            LogDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CpuTempTrayWpf", "logs"
            );

            if (!Directory.Exists(LogDirectory))
                Directory.CreateDirectory(LogDirectory);

            LogFilePath = Path.Combine(LogDirectory, $"log_{DateTime.Now:yyyy-MM-dd}.txt");

            CleanupOldLogs();
        }

        public enum LogLevel
        {
            Info,
            Warning,
            Error
        }

        // === Публичные методы ===

        public static void Info(string message) => Log(LogLevel.Info, message);
        public static void Info(string category, string message) => Log(LogLevel.Info, $"[{category}] {message}");

        public static void Warn(string message) => Log(LogLevel.Warning, message);
        public static void Warn(string category, string message) => Log(LogLevel.Warning, $"[{category}] {message}");

        public static void Error(string message) => Log(LogLevel.Error, message);
        public static void Error(Exception ex) => Log(LogLevel.Error, ex.ToString());
        public static void Error(string message, Exception ex) => Log(LogLevel.Error, $"{message}: {ex}");

        // === Основная логика ===

        private static void Log(LogLevel level, string message)
        {
            string timeStamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string levelString = level.ToString().ToUpper();
            string logLine = $"[{timeStamp}] [{levelString}] {message}";

            lock (LockObj)
            {
                try
                {
                    File.AppendAllText(LogFilePath, logLine + Environment.NewLine);
                }
                catch
                {
                    // Молча игнорируем, если файл недоступен
                }
            }

            if (EnableConsoleOutput)
                PrintToConsole(level, logLine);
        }

        private static void PrintToConsole(LogLevel level, string logLine)
        {
            var originalColor = Console.ForegroundColor;
            switch (level)
            {
                case LogLevel.Info:
                    Console.ForegroundColor = ConsoleColor.Green;
                    break;
                case LogLevel.Warning:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    break;
                case LogLevel.Error:
                    Console.ForegroundColor = ConsoleColor.Red;
                    break;
            }

            Console.WriteLine(logLine);
            Console.ForegroundColor = originalColor;
        }

        private static void CleanupOldLogs(int daysToKeep = 7)
        {
            var files = Directory.GetFiles(LogDirectory, "log_*.txt");
            foreach (var file in files)
            {
                try
                {
                    var creation = File.GetCreationTime(file);
                    if ((DateTime.Now - creation).TotalDays > daysToKeep)
                        File.Delete(file);
                }
                catch
                {
                    // Игнорируем ошибки удаления
                }
            }
        }
    }
}
