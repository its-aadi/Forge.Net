namespace Forge.Net.App;

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

public static class UiTransitions
{
    private static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(280);
    private static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(200);
    private static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };
    private static readonly IEasingFunction EaseIn = new CubicEase { EasingMode = EasingMode.EaseIn };

    public static void RunPageEnter(FrameworkElement page)
    {
        EnsureTransform(page);
        page.Opacity = 0;
        SetTranslateY(page, 16);

        var storyboard = new Storyboard();
        storyboard.Children.Add(CreateDoubleAnimation(page, UIElement.OpacityProperty, 0, 1, EnterDuration, EaseOut));
        storyboard.Children.Add(CreateTransformAnimation(page, 16, 0, EnterDuration, EaseOut));
        storyboard.Begin();
    }

    public static void RunPageExit(FrameworkElement page, Action onComplete)
    {
        EnsureTransform(page);

        var storyboard = new Storyboard();
        storyboard.Children.Add(CreateDoubleAnimation(page, UIElement.OpacityProperty, page.Opacity, 0, ExitDuration, EaseIn));
        storyboard.Children.Add(CreateTransformAnimation(page, GetTranslateY(page), -10, ExitDuration, EaseIn));
        storyboard.Completed += (_, _) => onComplete();
        storyboard.Begin();
    }

    public static void TransitionPanels(FrameworkElement? outgoing, FrameworkElement incoming, bool forward, bool animate = true)
    {
        if (!animate)
        {
            if (outgoing is not null)
            {
                outgoing.Visibility = Visibility.Collapsed;
                ResetPanel(outgoing);
            }

            incoming.Visibility = Visibility.Visible;
            ResetPanel(incoming);
            incoming.IsHitTestVisible = true;
            return;
        }

        var enterFrom = forward ? 20.0 : -20.0;
        var exitTo = forward ? -14.0 : 14.0;

        incoming.Visibility = Visibility.Visible;
        incoming.IsHitTestVisible = false;
        EnsureTransform(incoming);
        incoming.Opacity = 0;
        SetTranslateY(incoming, enterFrom);

        var enterBoard = new Storyboard();
        enterBoard.Children.Add(CreateDoubleAnimation(incoming, UIElement.OpacityProperty, 0, 1, EnterDuration, EaseOut));
        enterBoard.Children.Add(CreateTransformAnimation(incoming, enterFrom, 0, EnterDuration, EaseOut));
        enterBoard.Completed += (_, _) => incoming.IsHitTestVisible = true;
        enterBoard.Begin();

        if (outgoing is null || outgoing.Visibility != Visibility.Visible)
            return;

        outgoing.IsHitTestVisible = false;
        EnsureTransform(outgoing);

        var exitBoard = new Storyboard();
        exitBoard.Children.Add(CreateDoubleAnimation(outgoing, UIElement.OpacityProperty, outgoing.Opacity, 0, ExitDuration, EaseIn));
        exitBoard.Children.Add(CreateTransformAnimation(outgoing, GetTranslateY(outgoing), exitTo, ExitDuration, EaseIn));
        exitBoard.Completed += (_, _) =>
        {
            outgoing.Visibility = Visibility.Collapsed;
            ResetPanel(outgoing);
        };
        exitBoard.Begin();
    }

    private static void ResetPanel(FrameworkElement element)
    {
        element.Opacity = 1;
        SetTranslateY(element, 0);
        element.IsHitTestVisible = true;
    }

    private static void EnsureTransform(FrameworkElement element)
    {
        if (element.RenderTransform is not TranslateTransform)
            element.RenderTransform = new TranslateTransform();
        element.RenderTransformOrigin = new Point(0.5, 0.5);
    }

    private static double GetTranslateY(FrameworkElement element) =>
        element.RenderTransform is TranslateTransform tt ? tt.Y : 0;

    private static void SetTranslateY(FrameworkElement element, double y)
    {
        EnsureTransform(element);
        ((TranslateTransform)element.RenderTransform).Y = y;
    }

    private static DoubleAnimation CreateDoubleAnimation(
        FrameworkElement target,
        DependencyProperty property,
        double from,
        double to,
        TimeSpan duration,
        IEasingFunction easing)
    {
        var animation = new DoubleAnimation(from, to, duration) { EasingFunction = easing };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath(property));
        return animation;
    }

    private static DoubleAnimation CreateTransformAnimation(
        FrameworkElement target,
        double from,
        double to,
        TimeSpan duration,
        IEasingFunction easing)
    {
        var animation = new DoubleAnimation(from, to, duration) { EasingFunction = easing };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
        return animation;
    }
}
