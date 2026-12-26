namespace SlimeMechanics
{
    /// <summary>
    /// Tile grid with row 0 at the bottom. Legend: # ground, I ice, S sticky, ^ spikes, ~ lava,
    /// o coin, C checkpoint, E exit, P start, J spring, W saw, e enemy.
    /// </summary>
    public sealed class Level
    {
        private readonly char[] _cells;

        public int Width { get; }
        public int Height { get; }

        public Level(string[] rowsTopToBottom)
        {
            Height = rowsTopToBottom.Length;
            foreach (string row in rowsTopToBottom)
                if (row.Length > Width) Width = row.Length;

            _cells = new char[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                string row = rowsTopToBottom[Height - 1 - y];
                for (int x = 0; x < Width; x++) _cells[y * Width + x] = x < row.Length ? row[x] : '.';
            }
        }

        public char this[int x, int y] => x < 0 || y < 0 || x >= Width || y >= Height ? '.' : _cells[y * Width + x];

        public static bool IsSolidTile(char c) => c == '#' || c == 'I' || c == 'S';

        /// <summary>The left and right edges of a level are walls; above and below are open.</summary>
        public bool Solid(int x, int y) => x < 0 || x >= Width || IsSolidTile(this[x, y]);

        public SurfaceKind SurfaceAt(int x, int y)
        {
            char c = this[x, y];
            return c == 'I' ? SurfaceKind.Slippery : c == 'S' ? SurfaceKind.Sticky : SurfaceKind.Normal;
        }
    }
}
