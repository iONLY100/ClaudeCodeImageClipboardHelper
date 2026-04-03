using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace ClaudeCodeImageClipboardHelper.Views;

public partial class ToastWindow : Window
{
    private DispatcherTimer? _timer;

    public ToastWindow(string title, string message, ToastIcon icon = ToastIcon.Success)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;

        IconText.Text = icon switch
        {
            ToastIcon.Success => "✓",
            ToastIcon.Error => "✗",
            ToastIcon.Info => "ℹ",
            _ => "✓"
        };

        IconText.Foreground = icon switch
        {
            ToastIcon.Success => TypeToColor("#60A917"),
            ToastIcon.Error => TypeToColor("#E74856"),
            ToastIcon.Info => TypeToColor("#60A917"),
            _ => TypeToColor("#60A917")
        };

        PositionBottomRight();
        Show();
        StartTimer();
    }

    private static System.Windows.Media.SolidColorBrush TypeToColor(string hex)
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        return new System.Windows.Media.SolidColorBrush(color);
    }

    private void PositionBottomRight()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 20;
        Top = workArea.Bottom - Height - 20;
    }

    private void StartTimer()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Close();
        };
        _timer.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer?.Stop();
        base.OnClosed(e);
    }
}

public enum ToastIcon
{
    Success,
    Error,
    Info
}
