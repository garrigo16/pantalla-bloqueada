using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

// Autor: Miquel Garrigo
internal sealed class FarmScene : AnimatedThemeScene
{
    private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Stopwatch time = new Stopwatch();
    private readonly FarmVisitors visitors = new FarmVisitors();
    private FarmArt art;
    private bool disposed;

    internal FarmScene()
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        timer.Tick += Tick;
        Prepare();
    }

    private async void Prepare()
    {
        try
        {
            var prepared = await Task.Run(() => FarmArt.Resource.Value).ConfigureAwait(false);
            if (Dispatcher.HasShutdownStarted) return;
            await Dispatcher.InvokeAsync(delegate
            {
                if (disposed) return;
                art = prepared;
                InvalidateVisual();
            }).Task.ConfigureAwait(false);
        }
        catch (Exception ex) { Trace.TraceWarning("Error al preparar la granja: " + ex.GetType().Name); }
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
        double scale = Math.Min(ActualWidth / FarmBackdrop.Width, ActualHeight / FarmBackdrop.Height);
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale,
            (ActualWidth - FarmBackdrop.Width * scale) / 2, (ActualHeight - FarmBackdrop.Height * scale) / 2));
        bool animate = SystemParameters.ClientAreaAnimation;
        double seconds = animate ? time.Elapsed.TotalSeconds : 5;
        art.Draw(dc, seconds);
        if (animate) visitors.Draw(dc, seconds, art.Sprites);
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

internal sealed class FarmArt
{
    internal static readonly Lazy<FarmArt> Resource = new Lazy<FarmArt>(() => new FarmArt());
    private readonly FarmBackdrop backdrop = new FarmBackdrop();
    internal readonly FarmSprites Sprites = new FarmSprites();
    private const int Pumpkin = 0, Sunflower = 1, Apple = 2;
    private static readonly Brush PinkGlint = Solid(241, 158, 192);
    private static readonly Brush BlueGlint = Solid(142, 168, 233);
    private static readonly Brush LightSmoke = Solid(164, 168, 209);
    private static readonly Brush DarkSmoke = Solid(133, 134, 183);
    private static readonly int[,] Ripples = {
        {859, 304, 21}, {882, 316, 27}, {920, 298, 26}, {941, 322, 20},
        {974, 309, 19}, {983, 333, 32}, {1012, 297, 22}, {1016, 319, 26},
        {1055, 308, 26}, {1075, 326, 35}, {1127, 311, 20}
    };
    private static readonly int[,] SmokeRows = {{-1, 2}, {-2, 4}, {-3, 5}, {-2, 5}, {-1, 3}};

    private sealed class Crop
    {
        internal readonly int Kind;
        internal readonly Rect Bounds;

        internal Crop(int kind, double x, double y, double width)
        {
            Kind = kind;
            double size = FarmBackdrop.Width * width / 100 * (kind == Sunflower ? .9 : .77);
            Bounds = new Rect(FarmBackdrop.Width * x / 100 - size / 2, FarmBackdrop.Height * y / 100 - size,
                size, size);
        }
    }

    private static readonly Crop[] Plants = {
        new Crop(Sunflower, 54.2, 72.8, 3.05), new Crop(Sunflower, 59.2, 72.3, 3.25),
        new Crop(Sunflower, 64.5, 72.75, 3.15), new Crop(Sunflower, 69.8, 72.25, 3.32),
        new Crop(Sunflower, 75.2, 72.6, 3.15), new Crop(Sunflower, 80.65, 72.2, 3.35),
        new Crop(Sunflower, 86.05, 72.7, 3.02), new Crop(Sunflower, 91.45, 72.45, 3.2),
        new Crop(Pumpkin, 54.3, 79.7, 2.4), new Crop(Pumpkin, 61.65, 79.55, 2.38),
        new Crop(Pumpkin, 68.7, 79.65, 2.55), new Crop(Pumpkin, 76.1, 79.65, 2.36),
        new Crop(Pumpkin, 83.8, 79.4, 2.46), new Crop(Pumpkin, 91.35, 79.2, 2.13),
        new Crop(Pumpkin, 57.65, 82.3, 2.85), new Crop(Pumpkin, 65.6, 82.5, 2.9),
        new Crop(Pumpkin, 73.45, 82.45, 2.75), new Crop(Pumpkin, 81.4, 82.25, 3),
        new Crop(Pumpkin, 89.65, 82.45, 2.79), new Crop(Pumpkin, 23.2, 47.5, 2.2),
        new Crop(Pumpkin, 24.85, 47.65, 1.77), new Crop(Apple, 22.72, 42.7, 1.18),
        new Crop(Apple, 23.62, 42.65, 1.05)
    };

    internal void Draw(DrawingContext dc, double seconds)
    {
        double breeze = FarmBackdrop.Breeze(seconds);
        backdrop.Draw(dc, seconds, breeze);
        DrawReflections(dc, seconds);
        DrawSmoke(dc, seconds);
        FarmFallingLeaves.Draw(dc, seconds, breeze);
        for (int i = 0; i < Plants.Length; i++)
        {
            var crop = Plants[i];
            bool bends = crop.Kind == Sunflower;
            if (bends)
            {
                double angle = breeze * (6.2 + .3 * (i % 4));
                dc.PushTransform(new RotateTransform(angle, crop.Bounds.Left + crop.Bounds.Width / 2,
                    crop.Bounds.Bottom - 1));
            }
            Sprites.Garden[0, crop.Kind].Draw(dc, crop.Bounds);
            if (bends) dc.Pop();
        }
    }

    private static void DrawReflections(DrawingContext dc, double seconds)
    {
        dc.PushClip(FarmBackdrop.Pond);
        for (int i = 0; i < Ripples.GetLength(0); i++)
        {
            double shine = (1 + Math.Sin(seconds * 2.1 + i * 1.9)) / 2;
            double x = Ripples[i, 0] - Math.Round(5 * Math.Sin(seconds * 1.1 + i * .8));
            double width = Math.Round(Ripples[i, 2] * (.48 + shine * .52));
            bool pink = i % 3 == 0;
            dc.PushOpacity(.06 + shine * .23);
            dc.DrawRectangle(pink ? PinkGlint : BlueGlint, null, new Rect(x, Ripples[i, 1], width, pink ? 2 : 1));
            dc.Pop();
        }
        dc.Pop();
    }

    private static void DrawSmoke(DrawingContext dc, double seconds)
    {
        for (int i = 11; i >= 0; i--)
        {
            double age = ((seconds + i * .57) % 6.84) / 6.84;
            double x = Math.Round(310 + 76 * age + 5 * age * Math.Sin(age * 11 + seconds));
            double y = Math.Round(143 - 79 * age);
            double block = 1.35 + age * 2.55;
            dc.PushOpacity(.67 * Math.Min(1, age * 28) * Math.Pow(1 - age, .58));
            for (int row = 0; row < SmokeRows.GetLength(0); row++)
            {
                var part = new Rect(Math.Round(x + SmokeRows[row, 0] * block), Math.Round(y + (row - 2) * block),
                    Math.Ceiling(SmokeRows[row, 1] * block), Math.Ceiling(block));
                dc.DrawRectangle(row < 2 ? LightSmoke : DarkSmoke, null, part);
            }
            dc.Pop();
        }
    }

    private static Brush Solid(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }
}
