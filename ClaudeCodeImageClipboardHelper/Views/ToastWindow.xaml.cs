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

        // 初始在屏幕右下角外
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right;
        Top = workArea.Bottom;

        Show();

        // 等窗口渲染完成后定位，再播放动画
        Dispatcher.BeginInvoke(new Action(() =>
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Right - ActualWidth - 20;
            Top = wa.Bottom - ActualHeight - 20;
            BeginFadeIn();
        }), DispatcherPriority.Loaded);

        // 3秒后淡出
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            BeginFadeOut();
        };
        timer.Start();
    }

    private void BeginFadeIn()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        double elapsed = 0;
        const double duration = 200;

        t.Tick += (_, _) =>
        {
            elapsed += 16;
            var progress = Math.Min(elapsed / duration, 1.0);
            // easeOut
            var ease = 1 - Math.Pow(1 - progress, 3);
            Opacity = ease;
            if (progress >= 1.0) t.Stop();
        };
        t.Start();
    }

    private void BeginFadeOut()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        double elapsed = 0;
        const double duration = 200;

        t.Tick += (_, _) =>
        {
            elapsed += 16;
            var progress = Math.Min(elapsed / duration, 1.0);
            Opacity = 1 - progress;
            if (progress >= 1.0)
            {
                t.Stop();
                Close();
            }
        };
        t.Start();
    }

    private void CloseButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        BeginFadeOut();
    }
}
