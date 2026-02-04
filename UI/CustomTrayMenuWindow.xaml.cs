using System.Windows;
using Wpf = System.Windows;

namespace tempCPU
{
    public partial class CustomTrayMenuWindow : Window
    {   
        private readonly Action _showTempAction;
        private readonly Action _configHotKeyAction;
        public CustomTrayMenuWindow(Action showTempAction, Action configHotKeyAction, string hotKeyName)
        {
            InitializeComponent();
            
            _showTempAction = showTempAction;
            _configHotKeyAction = configHotKeyAction;

            // Установка текста в HotKeyLabel
            Loaded += (_, __) =>
            {
                HotKeyLabel.Text = $"({hotKeyName})";
            };
        }

        private void ShowTemp_Click(object sender, RoutedEventArgs e)
        {
            _showTempAction(); 
            Close();
        }

        private void ConfigHotKey_Click(object sender, RoutedEventArgs e)
        {
            _configHotKeyAction();
            Close();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Wpf.Application.Current.Shutdown();
        }

        private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            Close(); // Автозакрытие при уводе мыши
        }

        public void ShowNearCursor()
        {
            var cursorPos = System.Windows.Forms.Cursor.Position;
            var screen = System.Windows.Forms.Screen.FromPoint(cursorPos);

            Measure(new System.Windows.Size(SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height));

            double x = cursorPos.X + 10;
            double y = cursorPos.Y + 10;

            if (x + ActualWidth > screen.WorkingArea.Right)
                x = screen.WorkingArea.Right - ActualWidth - 5;

            if (y + ActualHeight > screen.WorkingArea.Bottom)
                y = screen.WorkingArea.Bottom - ActualHeight - 5;

            Left = x;
            Top = y;

            Topmost = true;
            Show();
            Activate();
        }
    }
}
