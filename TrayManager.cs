using System;
using System.Drawing;
using System.IO;
using System.Linq;
using Forms = System.Windows.Forms;

namespace tempCPU
{
    /// <summary>
    /// Класс, управляющий иконкой в трее и контекстным меню для отображения температуры CPU/GPU.
    /// </summary>
    public class TrayManager : IDisposable
    {
        private HotKeyManager? _hotKeyManager; // Ссылка на менеджер горячих клавиш. Может быть null, если не установлен.
        private Forms.NotifyIcon _trayIcon = null!; // Собственная иконка в трее. Не может быть null после инициализации.
        private Forms.ToolStripMenuItem _showTempMenuItem = null!; // Элемент контекстного меню для отображения температуры.

        /// <summary>
        /// Конструктор класса.
        /// </summary>
        public TrayManager()
        {
        }

        /// <summary>
        /// Устанавливает менеджер горячих клавиш для использования в менеджере трея.
        /// </summary>
        /// <param name="manager">Менеджер горячих клавиш.</param>
        public void SetHotKeyManager(HotKeyManager manager)
        {
            _hotKeyManager = manager;
        }

        /// <summary>
        /// Инициализирует менеджер трея. Создает и настраивает иконку в трее и контекстное меню.
        /// </summary>
        public void Initialize()
        {
            // Проверяем, установлен ли менеджер горячих клавиш. Если нет, выбрасываем исключение.
            if (_hotKeyManager == null)
            {
                throw new InvalidOperationException("HotKeyManager не установлен");
            }

            // Создаем новый элемент контекстного меню для показа температуры.
            _showTempMenuItem = new Forms.ToolStripMenuItem(GetShowTempText());

            // Добавляем обработчик события клика для элемента контекстного меню. При клике вызываем ShowCpuAndGpuTemperature().
            _showTempMenuItem.Click += (_, __) => ShowCpuAndGpuTemperature();

            // Создаем элемент "Выход" в контекстном меню. При клике завершаем работу приложения.
            var exitItem = new Forms.ToolStripMenuItem("Выход");
            exitItem.Click += (_, __) => System.Windows.Application.Current.Shutdown();

            // Создаем контекстное меню и добавляем в него элементы показа температуры и выхода.
            var contextMenu = new Forms.ContextMenuStrip();
            contextMenu.Items.Add(_showTempMenuItem);
            contextMenu.Items.Add(new Forms.ToolStripSeparator()); // Разделитель элементов в меню.
            contextMenu.Items.Add(exitItem);

            // Создаем иконку в трее. Устанавливаем иконку приложения, делаем ее видимой и добавляем контекстное меню.
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = Utils.LoadAppIconSafe(), // Загружаем иконку приложения из безопасного места.
                Visible = true, // Делаем иконку видимой в трее.
                Text = "CPU Temp", // Текст, который отображается при наведении курсора на иконку.
                ContextMenuStrip = contextMenu // Устанавливаем контекстное меню для иконки.
            };

            // Добавляем обработчик события клика по иконке в трее.
            _trayIcon.MouseClick += TrayIcon_MouseClick;
        }

        /// <summary>
        /// Возвращает текст, который будет отображаться в элементе контекстного меню для показа температуры.
        /// </summary>
        /// <returns>Текст для отображения.</returns>
        private string GetShowTempText()
        {
            // Если менеджер горячих клавиш установлен, возвращаем текст с указанием названия горячей клавиши.
            if (_hotKeyManager != null)
            {
                return $"Показать температуру CPU/GPU ({_hotKeyManager.GetHotKeyName()})";
            }
            // В противном случае возвращаем общий текст.
            return "Показать температуру CPU/GPU";
        }

        /// <summary>
        /// Обновляет текст элемента контекстного меню для показа температуры, если менеджер горячих клавиш и элемент меню установлены.
        /// </summary>
        public void UpdateShowTemperatureItemText()
        {
            if (_hotKeyManager != null && _showTempMenuItem != null)
            {
                _showTempMenuItem.Text = GetShowTempText();
            }
        }

        /// <summary>
        /// Получает температуры CPU и GPU от менеджера горячих клавиш, выводит их в лог и показывает уведомление.
        /// </summary>
        public void ShowCpuAndGpuTemperature()
        {
            // Если менеджер горячих клавиш не установлен, ничего не делаем.
            if (_hotKeyManager == null)
            {
                return;
            }

            // Получаем температуры CPU и GPU от менеджера горячих клавиш.
            float cpuTemp = _hotKeyManager.GetCpuTemperature();
            float gpuTemp = _hotKeyManager.GetGpuTemperature();

            // Формируем сообщение с температурами.
            string message = $"CPU: {cpuTemp:F1} °C | GPU: {gpuTemp:F1} °C"; // Форматируем температуру до одной десятичной знака.
            Logger.Info($"Температуры — {message}"); // Выводим сообщение в лог.

            // Показываем уведомление с температурой. Используем Dispatcher для безопасного доступа к UI-потоку.
            ShowNotification(message);
        }

        /// <summary>
        /// Вызывается при изменении горячей клавиши. Обновляет текст элемента контекстного меню для отображения температуры.
        /// </summary>
        public void OnHotKeyChanged()
        {
            UpdateShowTemperatureItemText();
        }

        /// <summary>
        /// Показывает уведомление с указанным сообщением. Использует Dispatcher для безопасного доступа к UI-потоку.
        /// </summary>
        /// <param name="message">Сообщение для отображения.</param>
        private void ShowNotification(string message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var window = new NotificationWindow(message); // Создаем новое окно уведомления с сообщением.
                window.Show(); // Показываем окно уведомления.
            });
        }

        /// <summary>
        /// Обработчик события клика по иконке в трее. Если клик был левой кнопкой мыши, открывает окно контекстного меню.
        /// </summary>
        /// <param name="sender">Отправитель события.</param>
        /// <param name="e">Событие клика.</param>
        private void TrayIcon_MouseClick(object? sender, Forms.MouseEventArgs e)
        {
            if (e.Button == Forms.MouseButtons.Left) // Если нажата левая кнопка мыши...
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var window = new CustomTrayMenuWindow(); // Создаем окно контекстного меню для трея.
                    window.ShowNearCursor(); // Отображаем окно рядом с курсором мыши.
                });
            }
            else if (e.Button == Forms.MouseButtons.Right)
            {
                // В данный момент обработка правой кнопки мыши отсутствует.
            }
        }

        /// <summary>
        /// Освобождает ресурсы, связанные с менеджером трея. Необходимо вызвать после завершения работы с объектом.
        /// </summary>
        public void Dispose()
        {
            // Если иконка в трее существует, скрываем ее и удаляем.
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }
    }
}
