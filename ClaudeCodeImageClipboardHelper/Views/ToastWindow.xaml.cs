using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace ClaudeCodeImageClipboardHelper.Views;

public enum ToastIcon
{
    Success,
    Error,
    Info
}

public partial class ToastWindow : Window
{
    private DispatcherTimer? _fadeTimer;
    private DispatcherTimer? _autoCloseTimer;

    public ToastWindow(string title, string message, ToastIcon icon = ToastIcon.Success)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;

        var color = icon switch
        {
            ToastIcon.Success => Color.FromRgb(82, 196, 26),
            ToastIcon.Error => Color.FromRgb(255, 77, 79),
            ToastIcon.Info => Color.FromRgb(24, 144, 255),
            _ => Color.FromRgb(82, 196, 26)
        };

        LeftBar.Background = new SolidColorBrush(color);

        Loaded += (_, _) =>
        {
            var workArea = SystemParameters.WorkArea;
            Left = 20;
            Top = workArea.Bottom - ActualHeight - 20;
            Opacity = 0;
            Show();
            BeginFadeIn();
        };

        _autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _autoCloseTimer.Tick += (_, _) =>
        {
            _autoCloseTimer?.Stop();
            BeginFadeOut();
        };
    }

    private void BeginFadeIn()
    {
        _fadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var elapsed = 0.0;
        var duration = 150.0;

        _fadeTimer.Tick += (_, _) =>
        {
            elapsed += 16;
            var t = Math.Min(elapsed / duration, 1.0);
            Opacity = t;
            if (t >= 1.0)
            {
                _fadeTimer?.Stop();
                _autoCloseTimer?.Start();
            }
        };
        _fadeTimer.Start();
    }

    private void BeginFadeOut()
    {
        _fadeTimer?.Stop();
        _autoCloseTimer?.Stop();

        _fadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var elapsed = 0.0;
        var duration = 150.0;

        _fadeTimer.Tick += (_, _) =>
        {
            elapsed += 16;
            var t = Math.Min(elapsed / duration, 1.0);
            Opacity = 1 - t;
            if (t >= 1.0)
            {
                _fadeTimer?.Stop();
                Close();
            }
        };
        _fadeTimer.Start();
    }

    private void CloseButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        BeginFadeOut();
    }

    protected override void OnClosed(EventArgs e)
    {
        _fadeTimer?.Stop();
        _autoCloseTimer?.Stop();
        base.OnClosed(e);
    }
}
