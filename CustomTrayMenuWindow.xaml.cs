using System.Windows;
using wpf = System.Windows;

namespace tempCPU
{
    public partial class CustomTrayMenuWindow : Window
    {
        public CustomTrayMenuWindow()
        {
            InitializeComponent();

            Loaded += (_, __) =>
            {
                var hotKeyName = ((App)wpf.Application.Current).HotKeyManager.GetHotKeyName();
                HotKeyLabel.Text = $"({hotKeyName})";
            };
        }

        private void ShowTemp_Click(object sender, RoutedEventArgs e)
        {
            ((App)wpf.Application.Current).TrayManager.ShowCpuAndGpuTemperature();
            Close();
        }

        private void ConfigHotKey_Click(object sender, RoutedEventArgs e)
        {
            ((App)wpf.Application.Current).HotKeyManager.OpenHotKeyConfig();
            Close();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            wpf.Application.Current.Shutdown();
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
