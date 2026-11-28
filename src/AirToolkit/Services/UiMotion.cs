using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace AirToolkit.Services;

public static class UiMotion
{
    public static void SetDropHighlight(Border target, bool active)
    {
        var brush = target.Background as SolidColorBrush;
        if (brush is null || brush.IsFrozen)
        {
            brush = new SolidColorBrush(Color.FromRgb(245, 248, 254));
            target.Background = brush;
        }

        var color = active ? Color.FromRgb(229, 238, 255) : Color.FromRgb(245, 248, 254);
        brush.BeginAnimation(SolidColorBrush.ColorProperty,
            new ColorAnimation(color, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        target.BorderBrush = new SolidColorBrush(active
            ? Color.FromRgb(40, 100, 232)
            : Color.FromRgb(184, 201, 236));
    }

    public static void Reveal(FrameworkElement element)
    {
        element.Opacity = 0;
        element.RenderTransform = new TranslateTransform(0, 7);
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
        var slide = new DoubleAnimation(7, 0, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        element.BeginAnimation(UIElement.OpacityProperty, fade);
        element.RenderTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    public static void Pulse(FrameworkElement element, bool success)
    {
        var original = element.Opacity;
        var pulse = new DoubleAnimation
        {
            From = 0.45,
            To = original,
            Duration = TimeSpan.FromMilliseconds(260),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        element.BeginAnimation(UIElement.OpacityProperty, pulse);
        if (element is System.Windows.Controls.TextBlock text)
            text.Foreground = new SolidColorBrush(success
                ? Color.FromRgb(30, 151, 112)
                : Color.FromRgb(196, 75, 75));
    }

    public static void AnimateItem(ListBox list, object item)
    {
        list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (list.ItemContainerGenerator.ContainerFromItem(item) is ListBoxItem container)
                Reveal(container);
        }));
    }
}
