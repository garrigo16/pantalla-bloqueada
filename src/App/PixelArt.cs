using System;

// Autor: Miquel Garrigo
internal static class PixelArt
{
    // Scale2x follows adjacent contours without blending neighbouring colours. https://www.scale2x.it/algorithm
    internal static uint[] Scale2x(uint[] source, int width, int height)
    {
        int stride = width * 2;
        var enlarged = new uint[stride * height * 2];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                uint center = source[i];
                uint above = y == 0 ? center : source[i - width];
                uint below = y == height - 1 ? center : source[i + width];
                uint left = x == 0 ? center : source[i - 1];
                uint right = x == width - 1 ? center : source[i + 1];
                int p = 2 * y * stride + 2 * x;
                bool corner = above != below && left != right;
                enlarged[p] = corner && left == above ? left : center;
                enlarged[p + 1] = corner && above == right ? right : center;
                enlarged[p + stride] = corner && left == below ? left : center;
                enlarged[p + stride + 1] = corner && below == right ? right : center;
            }
        return enlarged;
    }

    // Blend nearby shades inside a silhouette while preserving outlines and transparency.
    internal static uint[] RefineTones(uint[] source, int width, int height)
    {
        var result = (uint[])source.Clone();
        int[] nearby = { -width, -1, 1, width };
        for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
            {
                int i = y * width + x;
                uint pixel = source[i];
                if ((pixel >> 24) != 255) continue;
                int blue = (int)(pixel & 255), green = (int)((pixel >> 8) & 255), red = (int)((pixel >> 16) & 255);
                int sumBlue = 4 * blue, sumGreen = 4 * green, sumRed = 4 * red, weight = 4;
                foreach (int offset in nearby)
                {
                    uint neighbour = source[i + offset];
                    if ((neighbour >> 24) != 255) continue;
                    int b = (int)(neighbour & 255), g = (int)((neighbour >> 8) & 255), r = (int)((neighbour >> 16) & 255);
                    if (Math.Abs(blue - b) + Math.Abs(green - g) + Math.Abs(red - r) > 105) continue;
                    sumBlue += b; sumGreen += g; sumRed += r; weight++;
                }
                result[i] = 0xff000000u | ((uint)(sumRed / weight) << 16) | ((uint)(sumGreen / weight) << 8) | (uint)(sumBlue / weight);
            }
        return result;
    }
}
