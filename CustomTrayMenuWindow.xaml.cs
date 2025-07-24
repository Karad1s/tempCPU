using System.Windows;

namespace tempCPU
{
    public partial class CustomTrayMenuWindow : Window
    {
        public CustomTrayMenuWindow()
        {
            InitializeComponent();
            
        }

        private void ShowTemp_Click(object sender, RoutedEventArgs e)
        {
            ((App)System.Windows.Application.Current).TrayManager.ShowCpuAndGpuTemperature();
            Close();
        }

        private void ConfigHotKey_Click(object sender, RoutedEventArgs e)
        {
            ((App)System.Windows.Application.Current).HotKeyManager.OpenHotKeyConfig();
            Close();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            Close(); // Автозакрытие при уводе мыши
        }

        public void ShowAtCursor()
        {
            var position = System.Windows.Forms.Cursor.Position;
            var screen = System.Windows.Forms.Screen.FromPoint(position);
            
            double screenWidth = screen.WorkingArea.Width;
            double screenHeight = screen.WorkingArea.Height;

            Left = Math.Min(position.X, screenWidth - Width);
            Top = Math.Min(position.Y, screenHeight - Height);

            Topmost = true;
            Show();
            Activate();
        }

    }
}
