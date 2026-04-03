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
    private readonly DispatcherTimer _timer;

    public ToastWindow(string title, string message, ToastIcon icon = ToastIcon.Success)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;

        // Ant Design 配色
        var color = icon switch
        {
            ToastIcon.Success => Color.FromRgb(82, 196, 26),
            ToastIcon.Error => Color.FromRgb(255, 77, 79),
            ToastIcon.Info => Color.FromRgb(24, 144, 255),
            _ => Color.FromRgb(82, 196, 26)
        };

        LeftBar.Background = new SolidColorBrush(color);

        // 先 measure 和 arrange 获取真实高度
        Measure(new Size(Double.PositiveInfinity, Double.PositiveInfinity));
        Arrange(new Rect(DesiredSize));

        var workArea = SystemParameters.WorkArea;
        var targetLeft = workArea.Right - DesiredSize.Width - 20;
        var targetTop = workArea.Bottom - DesiredSize.Height - 20;

        Left = workArea.Right + DesiredSize.Width;
        Top = targetTop;
        Opacity = 0;

        Show();
        BeginSlideIn(targetLeft);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += (_, _) => BeginFadeOut();
        _timer.Start();
    }

    private void BeginSlideIn(double targetLeft)
    {
        var slideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var startLeft = Left;
        var endLeft = targetLeft;
        var duration = 250.0;
        var elapsed = 0.0;

        slideTimer.Tick += (_, _) =>
        {
            elapsed += 16;
            var t = Math.Min(elapsed / duration, 1.0);
            // easeOutQuart
            var ease = 1 - Math.Pow(1 - t, 4);

            Left = startLeft + (endLeft - startLeft) * ease;
            Opacity = ease;

            if (t >= 1.0)
            {
                slideTimer.Stop();
                Left = endLeft;
                Opacity = 1;
            }
        };
        slideTimer.Start();
    }

    private void BeginFadeOut()
    {
        _timer.Stop();

        var fadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var duration = 200.0;
        var elapsed = 0.0;

        fadeTimer.Tick += (_, _) =>
        {
            elapsed += 16;
            var t = Math.Min(elapsed / duration, 1.0);
            Opacity = 1 - t;

            if (t >= 1.0)
            {
                fadeTimer.Stop();
                Close();
            }
        };
        fadeTimer.Start();
    }

    private void CloseButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        BeginFadeOut();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
