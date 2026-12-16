using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

// Autor: Miquel Garrigo
internal sealed class ZanarkandScene : AnimatedThemeScene
{
    private static readonly Lazy<ZanarkandArt> Resource = new Lazy<ZanarkandArt>(() => new ZanarkandArt());
    private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Stopwatch time = new Stopwatch();
    private ZanarkandArt art;
    private bool disposed;

    internal ZanarkandScene()
    {
        IsHitTestVisible = false;
        timer.Tick += Tick;
        Prepare();
    }

    private async void Prepare()
    {
        try
        {
            var prepared = await Task.Run(() => Resource.Value).ConfigureAwait(false);
            if (Dispatcher.HasShutdownStarted) return;
            await Dispatcher.InvokeAsync(delegate
            {
                if (disposed) return;
                art = prepared;
                InvalidateVisual();
            }).Task.ConfigureAwait(false);
        }
        catch (Exception ex) { Trace.TraceWarning("Error al preparar Zanarkand: " + ex.GetType().Name); }
    }

    internal override void SetRunning(bool value)
    {
        if (disposed) return;
        if (value && SystemParameters.ClientAreaAnimation) { time.Start(); timer.Start(); }
        else { time.Stop(); timer.Stop(); }
    }

    private void Tick(object sender, EventArgs args) { InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (art == null || ActualWidth <= 0 || ActualHeight <= 0) return;
        double scale = Math.Min(ActualWidth / ZanarkandBackdrop.Width, ActualHeight / ZanarkandBackdrop.Height);
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale,
            (ActualWidth - ZanarkandBackdrop.Width * scale) / 2, (ActualHeight - ZanarkandBackdrop.Height * scale) / 2));
        dc.PushClip(new RectangleGeometry(ZanarkandBackdrop.View));
        bool animate = SystemParameters.ClientAreaAnimation;
        art.Draw(dc, time.Elapsed.TotalSeconds, animate);
        dc.Pop();
        dc.Pop();
    }

    public override void Dispose()
    {
        if (disposed) return;
        SetRunning(false);
        disposed = true;
        timer.Tick -= Tick;
    }
}

internal sealed class ZanarkandArt
{
    private readonly ZanarkandBackdrop backdrop = new ZanarkandBackdrop();
    private readonly ZanarkandCast cast = new ZanarkandCast();

    internal void Draw(DrawingContext dc, double seconds, bool animate)
    {
        backdrop.Draw(dc, seconds);
        cast.Draw(dc, seconds);
        if (animate) ZanarkandLights.Draw(dc, seconds);
    }
}
