using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace tempCPU
{
    public partial class NotificationWindow : Window
    {
        public NotificationWindow(string message)
        {
            InitializeComponent();
            NotificationText.Text = message;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 20;
            Top = workArea.Bottom - Height - 20;

            var fadeIn = (Storyboard)FindResource("FadeInStoryboard");
            fadeIn.Begin(this);

            DispatcherTimer timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            timer.Tick += (_, __) =>
            {
                timer.Stop();
                var fadeOut = (Storyboard)FindResource("FadeOutStoryboard");
                fadeOut.Completed += (_, __) => Close();
                fadeOut.Begin(this);
            };
            timer.Start();
        }
    }
}
