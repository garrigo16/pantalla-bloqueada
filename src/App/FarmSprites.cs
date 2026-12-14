using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Autor: Miquel Garrigo
internal sealed class FarmSprites
{
    internal const int ReferencePersonHeight = 64, ReferenceHenHeight = 23, ReferenceDuckHeight = 22;
    internal const int HenColors = 4, PetCount = 2;
    private static readonly string[] Neighbors = { "Abigail", "Emily", "Maru", "Shane" };
    internal static int PeopleCount { get { return 3 + Neighbors.Length; } }
    internal readonly FarmSprite[,] Garden = Tiles("FarmCrops.png", 16, 16, 3, 1, 0);
    internal readonly FarmSprite[,] People = LoadPeople();
    private readonly FarmSprite[,,] hens = new FarmSprite[HenColors, 4, 4];
    private readonly FarmSprite[,] duck = Tiles("FarmDuck.png", 16, 16, 4, 4, 1);
    private readonly FarmSprite[,] cat = Tiles("FarmCat.png", 32, 32, 4, 4, 9);
    private readonly FarmSprite[,] dog = Tiles("FarmDog.png", 32, 32, 4, 4, 7);

    private static readonly uint[,] Feathers = {
        { 0xff1c1c1c, 0xff383838 },
        { 0xff9f7d61, 0xffe6c9a1 },
        { 0xff714532, 0xffc68954 },
        { 0xff514e62, 0xff9e98a7 }
    };

    internal FarmSprites()
    {
        var originals = Tiles("FarmHen.png", 22, 22, 4, 4, 2);
        for (int row = 0; row < originals.GetLength(0); row++)
            for (int frame = 0; frame < originals.GetLength(1); frame++)
            {
                var original = originals[row, frame];
                hens[0, row, frame] = original;
                for (int color = 1; color < HenColors; color++)
                    hens[color, row, frame] = Plumage(original, color);
            }
    }

    internal FarmSprite Hen(int color, FarmDirection direction, bool peck, int frame)
    {
        int row = peck ? 3 : direction == FarmDirection.Down ? 1 : direction == FarmDirection.Up ? 2 : 0;
        return hens[color, row, frame];
    }

    internal FarmSprite Duck(FarmDirection direction, int frame)
    {
        return duck[(int)direction, frame];
    }

    internal FarmSprite Pet(int species, FarmDirection direction, int frame)
    {
        return (species == 0 ? cat : dog)[(int)direction, frame];
    }

    private static FarmSprite[,] LoadPeople()
    {
        var people = new FarmSprite[4, PeopleCount * 4];
        CopyTiles(Tiles("FarmVisitors.png", 16, 32, 12, 4, 4), people, 0);
        for (int i = 0; i < Neighbors.Length; i++)
            CopyTiles(Tiles("Farm" + Neighbors[i] + ".png", 16, 32, 4, 4, Neighbors[i] == "Shane" ? 3 : 4),
                people, (i + 3) * 4);
        return people;
    }

    private static void CopyTiles(FarmSprite[,] source, FarmSprite[,] destination, int firstColumn)
    {
        for (int row = 0; row < source.GetLength(0); row++)
            for (int column = 0; column < source.GetLength(1); column++)
                destination[row, firstColumn + column] = source[row, column];
    }

    private static FarmSprite[,] Tiles(string resource, int width, int height, int columns, int rows, int topPadding)
    {
        var source = new FormatConvertedBitmap(FarmBackdrop.LoadBitmap(resource), PixelFormats.Bgra32, null, 0);
        source.Freeze();
        var tiles = new FarmSprite[rows, columns];
        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                var bounds = new Int32Rect(column * width, row * height + topPadding, width, height - topPadding);
                var pixels = new uint[width * bounds.Height];
                source.CopyPixels(bounds, pixels, width * 4, 0);
                tiles[row, column] = new FarmSprite(width, bounds.Height, pixels);
            }
        return tiles;
    }

    private static FarmSprite Plumage(FarmSprite original, int color)
    {
        var bitmap = original.Bitmap;
        int width = bitmap.PixelWidth, height = bitmap.PixelHeight;
        var pixels = new uint[width * height];
        bitmap.CopyPixels(pixels, width * 4, 0);
        for (int index = 0; index < pixels.Length; index++)
        {
            if (pixels[index] == Feathers[0, 0]) pixels[index] = Feathers[color, 0];
            else if (pixels[index] == Feathers[0, 1]) pixels[index] = Feathers[color, 1];
        }
        return new FarmSprite(width, height, pixels);
    }
}

internal sealed class FarmSprite
{
    internal readonly BitmapSource Bitmap;
    private readonly DrawingGroup drawing = new DrawingGroup();

    internal FarmSprite(int width, int height, uint[] pixels)
    {
        Bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        Bitmap.Freeze();

        // Apply pixel sampling on the drawing itself so it survives the scene and DPI transforms.
        RenderOptions.SetBitmapScalingMode(drawing, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(drawing, EdgeMode.Aliased);
        using (var context = drawing.Open()) context.DrawImage(Bitmap, new Rect(0, 0, width, height));
        drawing.Freeze();
    }

    internal double WidthForHeight(double height)
    {
        return height * Bitmap.PixelWidth / Bitmap.PixelHeight;
    }

    internal void Draw(DrawingContext dc, Rect bounds)
    {
        dc.PushTransform(new MatrixTransform(bounds.Width / Bitmap.PixelWidth, 0, 0,
            bounds.Height / Bitmap.PixelHeight, bounds.X, bounds.Y));
        dc.DrawDrawing(drawing);
        dc.Pop();
    }
}
