using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Autor: Miquel Garrigo
internal abstract class AnimatedThemeScene : FrameworkElement, IDisposable
{
    internal abstract void SetRunning(bool value);
    public abstract void Dispose();
}

internal sealed partial class LockWindow
{
    private AnimatedThemeScene themeScene;
    private DispatcherTimer themeDelayTimer;

    private void PrepareThemeScene()
    {
        switch (preferences.Theme)
        {
            case AppTheme.Pokemon: themeScene = new LunarScene(); break;
            case AppTheme.StardewValley: themeScene = new FarmScene(); break;
            case AppTheme.FinalFantasyX: themeScene = new ZanarkandScene(); break;
            default: return;
        }
        themeScene.Visibility = Visibility.Collapsed;
        themeScene.Opacity = 0;
        Panel.SetZIndex(themeScene, 10);
        Surface.Children.Add(themeScene);
    }

    private void ScheduleThemeScene()
    {
        if (themeScene == null || themeDelayTimer != null || themeScene.Visibility == Visibility.Visible) return;
        themeDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(1, preferences.LunarDelaySeconds * 1000.0)) };
        themeDelayTimer.Tick += ShowThemeScene;
        themeDelayTimer.Start();
    }

    private void ShowThemeScene(object sender, EventArgs args)
    {
        CancelThemeDelay();
        peekTimer.Stop();
        imageLayer.Visibility = Visibility.Collapsed;
        if (timer != null) timer.Stop();
        themeScene.Visibility = Visibility.Visible;
        themeScene.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(2400))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        themeScene.SetRunning(!HasPinball);
    }

    private void CancelThemeDelay()
    {
        if (themeDelayTimer == null) return;
        themeDelayTimer.Stop();
        themeDelayTimer.Tick -= ShowThemeScene;
        themeDelayTimer = null;
    }

    private void StopThemeScene()
    {
        CancelThemeDelay();
        if (themeScene == null) return;
        themeScene.BeginAnimation(OpacityProperty, null);
        themeScene.Dispose();
        Surface.Children.Remove(themeScene);
        themeScene = null;
    }
}
