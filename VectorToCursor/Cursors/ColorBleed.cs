using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

/// <summary>
/// Colors the transparent pixels around the artwork. Windows scales cursors without premultiplying alpha, so the color of
/// transparent pixels bleeds into the edges; left black, it shows up as a dark fringe.
/// </summary>
internal static class ColorBleed
{
    // Below this alpha, a pixel's un-premultiplied color is mostly rounding noise and must not spread.
    internal const byte MinimumColorAlpha = 16;

    /// <summary>
    /// Pixels within <paramref name="bandWidth"/> pixels of the artwork copy the nearest edge color; all farther ones share the
    /// average color of the band's outermost ring. Only pixels without a reliable color of their own change, and alpha never
    /// changes. A band width of 0 leaves the image untouched.
    /// </summary>
    public static void Apply(SquareImage image, int bandWidth)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegative(bandWidth);
        if (bandWidth > 0)
            new BleedPass(image).Run(bandWidth);
    }

    // Works on a copy with a border of one pixel, so that every pixel of the image has eight neighbors.
    private sealed class BleedPass
    {
        private const int Source = 0;
        private const int Unreached = -1;
        private const int Outside = int.MaxValue;
        private const int BorderWidth = 1;

        private readonly SquareImage _image;
        private readonly int _stride;
        private readonly int[] _ring;
        private readonly Rgba[] _colors;
        private readonly int[] _neighborOffsets;
        private readonly int[] _reached;
        private int _reachedCount;

        public BleedPass(SquareImage image)
        {
            _image = image;
            _stride = image.Size + 2 * BorderWidth;
            _ring = new int[_stride * _stride];
            _colors = new Rgba[_ring.Length];
            _reached = new int[image.Pixels.Length];
            // Straight neighbors first, so pixels equally near two edges follow the axes instead of skewing diagonally.
            _neighborOffsets = [-_stride, -1, 1, _stride, -_stride - 1, -_stride + 1, _stride - 1, _stride + 1];

            Array.Fill(_ring, Outside);
            for (int y = 0; y < image.Size; y++)
            {
                _ring.AsSpan(RowStart(y), image.Size).Fill(Unreached);
                RowOf(y).CopyTo(_colors.AsSpan(RowStart(y)));
            }
        }

        public void Run(int bandWidth)
        {
            ReachSources(MinimumColorAlpha);
            // When the whole artwork is fainter than that, every visible pixel counts.
            if (_reachedCount == 0)
                ReachSources(minimumAlpha: 1);
            if (_reachedCount == 0)
                return;

            FillBeyondBand(AverageColor(SpreadBand(bandWidth)));
            WriteColors();
        }

        private void ReachSources(byte minimumAlpha)
        {
            for (int y = 0; y < _image.Size; y++)
            {
                for (int index = RowStart(y); index < RowStart(y) + _image.Size; index++)
                {
                    if (_colors[index].A >= minimumAlpha)
                        Reach(index, Source);
                }
            }
        }

        // Ring k only reads ring k - 1, so the result does not depend on the order in which pixels are reached.
        private ReadOnlySpan<int> SpreadBand(int bandWidth)
        {
            int start = 0;
            for (int distance = 1; distance <= bandWidth; distance++)
            {
                int end = _reachedCount;
                for (int position = start; position < end; position++)
                    ReachNeighbors(_reached[position], distance);
                if (_reachedCount == end)
                    break;

                for (int position = end; position < _reachedCount; position++)
                {
                    int index = _reached[position];
                    _colors[index] = distance == 1 ? MostOpaqueSourceAround(index) : FirstColorAround(index, distance - 1);
                }
                start = end;
            }
            return _reached.AsSpan(start, _reachedCount - start);
        }

        private void ReachNeighbors(int index, int distance)
        {
            foreach (int offset in _neighborOffsets)
            {
                if (_ring[index + offset] == Unreached)
                    Reach(index + offset, distance);
            }
        }

        private void Reach(int index, int distance)
        {
            _ring[index] = distance;
            _reached[_reachedCount++] = index;
        }

        // Faint anti-aliasing pixels carry the least reliable color, so the first ring copies from the most opaque edge pixel.
        private Rgba MostOpaqueSourceAround(int index)
        {
            Rgba mostOpaque = default;
            foreach (int offset in _neighborOffsets)
            {
                if (_ring[index + offset] == Source && _colors[index + offset].A > mostOpaque.A)
                    mostOpaque = _colors[index + offset];
            }
            return mostOpaque;
        }

        private Rgba FirstColorAround(int index, int ring)
        {
            foreach (int offset in _neighborOffsets)
            {
                if (_ring[index + offset] == ring)
                    return _colors[index + offset];
            }
            throw new InvalidOperationException("Every reached pixel has a neighbor in the previous ring.");
        }

        private Rgba AverageColor(ReadOnlySpan<int> indices)
        {
            long red = 0, green = 0, blue = 0;
            foreach (int index in indices)
            {
                red += _colors[index].R;
                green += _colors[index].G;
                blue += _colors[index].B;
            }
            return new Rgba(Average(red, indices.Length), Average(green, indices.Length), Average(blue, indices.Length), 0);
        }

        private static byte Average(long sum, int count) => (byte)Math.Round((double)sum / count);

        // No scaler reads that far from an edge, so one flat color keeps the area compressible.
        private void FillBeyondBand(Rgba color)
        {
            for (int index = 0; index < _ring.Length; index++)
            {
                if (_ring[index] == Unreached)
                    _colors[index] = color;
            }
        }

        private void WriteColors()
        {
            for (int y = 0; y < _image.Size; y++)
            {
                Span<Rgba> row = RowOf(y);
                for (int x = 0; x < row.Length; x++)
                    row[x] = _colors[RowStart(y) + x] with { A = row[x].A };
            }
        }

        private Span<Rgba> RowOf(int y) => _image.Pixels.AsSpan(y * _image.Size, _image.Size);

        private int RowStart(int y) => (y + BorderWidth) * _stride + BorderWidth;
    }
}
