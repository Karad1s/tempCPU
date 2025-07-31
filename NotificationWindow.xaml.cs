using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace tempCPU
{
    public partial class NotificationWindow : Window
    {
        private DispatcherTimer _autoCloseTimer;
        private bool _isClosing;

        public NotificationWindow(string message)
        {
            InitializeComponent();
            NotificationText.Text = message;

            _autoCloseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            _autoCloseTimer.Tick += AutoCloseTimer_Tick;

            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)

        {
            PositionWindow();
            PlayFadeIn();
            _autoCloseTimer.Start();
        }

        private void PositionWindow()
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 40;
            Top = workArea.Bottom - Height - 40;
        }

        private void PlayFadeIn()
        {
            if (FindResource("FadeInStoryboard") is Storyboard fadeIn)
                fadeIn.Begin(this);
        }

        private void AutoCloseTimer_Tick(object? sender, EventArgs e)
        {
            _autoCloseTimer.Stop();
            BeginFadeOut();
        }

        private void BeginFadeOut()
        {
            if (_isClosing)
                return;

            _isClosing = true;

            if (FindResource("FadeOutStoryboard") is Storyboard fadeOut)
            {
                fadeOut.Completed += (_, __) => Close();
                fadeOut.Begin(this);
            }
            else
            {
                Close(); // fallback
            }
        }
    }
}
