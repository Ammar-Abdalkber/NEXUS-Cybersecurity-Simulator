namespace NEXUS.Text;

/// <summary>One horizontal run of lit pixels inside a glyph (merged to keep vertex counts low).</summary>
public readonly record struct GlyphRun(byte X, byte Y, byte Width);

/// <summary>
/// 5x7 bitmap font stored as data. Text is drawn as small rectangles, so no font file or
/// texture is needed. Lower case is mapped to upper case.
/// </summary>
public static class PixelFont
{
    public const int GlyphWidth = 5;
    public const int GlyphHeight = 7;
    public const int Advance = 6;
    public const int LineHeight = 9;

    private static readonly Dictionary<char, GlyphRun[]> Glyphs = new();

    private static readonly (char Ch, string Rows)[] Source =
    {
        ('A', ".###./#...#/#...#/#####/#...#/#...#/#...#"),
        ('B', "####./#...#/#...#/####./#...#/#...#/####."),
        ('C', ".###./#...#/#..../#..../#..../#...#/.###."),
        ('D', "####./#...#/#...#/#...#/#...#/#...#/####."),
        ('E', "#####/#..../#..../####./#..../#..../#####"),
        ('F', "#####/#..../#..../####./#..../#..../#...."),
        ('G', ".###./#...#/#..../#.###/#...#/#...#/.###."),
        ('H', "#...#/#...#/#...#/#####/#...#/#...#/#...#"),
        ('I', ".###./..#../..#../..#../..#../..#../.###."),
        ('J', "..###/...#./...#./...#./...#./#..#./.##.."),
        ('K', "#...#/#..#./#.#../##.../#.#../#..#./#...#"),
        ('L', "#..../#..../#..../#..../#..../#..../#####"),
        ('M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#"),
        ('N', "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#"),
        ('O', ".###./#...#/#...#/#...#/#...#/#...#/.###."),
        ('P', "####./#...#/#...#/####./#..../#..../#...."),
        ('Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#"),
        ('R', "####./#...#/#...#/####./#.#../#..#./#...#"),
        ('S', ".####/#..../#..../.###./....#/....#/####."),
        ('T', "#####/..#../..#../..#../..#../..#../..#.."),
        ('U', "#...#/#...#/#...#/#...#/#...#/#...#/.###."),
        ('V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#.."),
        ('W', "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#"),
        ('X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#"),
        ('Y', "#...#/#...#/.#.#./..#../..#../..#../..#.."),
        ('Z', "#####/....#/...#./..#../.#.../#..../#####"),
        ('0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###."),
        ('1', "..#../.##../..#../..#../..#../..#../.###."),
        ('2', ".###./#...#/....#/...#./..#../.#.../#####"),
        ('3', "####./....#/....#/.###./....#/....#/####."),
        ('4', "...#./..##./.#.#./#..#./#####/...#./...#."),
        ('5', "#####/#..../####./....#/....#/#...#/.###."),
        ('6', ".###./#..../#..../####./#...#/#...#/.###."),
        ('7', "#####/....#/...#./..#../.#.../.#.../.#..."),
        ('8', ".###./#...#/#...#/.###./#...#/#...#/.###."),
        ('9', ".###./#...#/#...#/.####/....#/....#/.###."),
        (' ', "...../...../...../...../...../...../....."),
        ('!', "..#../..#../..#../..#../..#../...../..#.."),
        ('.', "...../...../...../...../...../.##../.##.."),
        (',', "...../...../...../...../.##../..#../.#..."),
        (':', "...../.##../.##../...../.##../.##../....."),
        (';', "...../.##../.##../...../.##../..#../.#..."),
        ('-', "...../...../...../#####/...../...../....."),
        ('_', "...../...../...../...../...../...../#####"),
        ('+', "...../..#../..#../#####/..#../..#../....."),
        ('/', "....#/....#/...#./..#../.#.../#..../#...."),
        ('%', "##..#/##..#/...#./..#../.#.../#..##/#..##"),
        ('?', ".###./#...#/....#/...#./..#../...../..#.."),
        ('(', "...#./..#../.#.../.#.../.#.../..#../...#."),
        (')', ".#.../..#../...#./...#./...#./..#../.#..."),
        ('[', ".###./.#.../.#.../.#.../.#.../.#.../.###."),
        (']', ".###./...#./...#./...#./...#./...#./.###."),
        ('<', "...#./..#../.#.../#..../.#.../..#../...#."),
        ('>', ".#.../..#../...#./....#/...#./..#../.#..."),
        ('=', "...../...../#####/...../#####/...../....."),
        ('\'', "..#../..#../.#.../...../...../...../....."),
        ('"', ".#.#./.#.#./.#.#./...../...../...../....."),
        ('#', ".#.#./.#.#./#####/.#.#./#####/.#.#./.#.#."),
        ('*', "...../#.#.#/.###./#####/.###./#.#.#/....."),
        ('|', "..#../..#../..#../..#../..#../..#../..#.."),
        ('&', ".##../#..#./.##../.#.#./#..##/#..#./.##.#"),
        ('@', ".###./#...#/#.###/#.#.#/#.###/#..../.####"),
        ('^', "..#../.#.#./#...#/...../...../...../.....")
    };

    static PixelFont()
    {
        foreach (var (ch, rows) in Source)
        {
            var lines = rows.Split('/');
            if (lines.Length != GlyphHeight)
                throw new InvalidOperationException($"Glyph '{ch}' must have {GlyphHeight} rows.");

            var runs = new List<GlyphRun>();
            for (int y = 0; y < GlyphHeight; y++)
            {
                if (lines[y].Length != GlyphWidth)
                    throw new InvalidOperationException($"Glyph '{ch}' row {y} must be {GlyphWidth} wide.");
                int x = 0;
                while (x < GlyphWidth)
                {
                    if (lines[y][x] != '#') { x++; continue; }
                    int start = x;
                    while (x < GlyphWidth && lines[y][x] == '#') x++;
                    runs.Add(new GlyphRun((byte)start, (byte)y, (byte)(x - start)));
                }
            }
            Glyphs[ch] = runs.ToArray();
        }
    }

    public static bool HasGlyph(char c) => Glyphs.ContainsKey(char.ToUpperInvariant(c));

    /// <summary>Runs for the character, or the '?' glyph when it is not supported.</summary>
    public static GlyphRun[] GetRuns(char c)
    {
        if (Glyphs.TryGetValue(char.ToUpperInvariant(c), out var runs)) return runs;
        if (UnsupportedChars.Add(c)) NEXUS.Utilities.Logger.Warn($"PixelFont has no glyph for '{c}' (U+{(int)c:X4}).");
        return Glyphs['?'];
    }

    /// <summary>Characters that were requested but are not in the font (each reported once).</summary>
    public static HashSet<char> UnsupportedChars { get; } = new();

    public static int Measure(string text, int scale)
        => string.IsNullOrEmpty(text) ? 0 : text.Length * Advance * scale - scale;

    /// <summary>Greedy word wrap into lines no wider than maxWidth.</summary>
    public static List<string> Wrap(string text, int scale, int maxWidth)
    {
        var lines = new List<string>();
        var current = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = current.Length == 0 ? word : current + " " + word;
            if (Measure(candidate, scale) <= maxWidth || current.Length == 0) current = candidate;
            else
            {
                lines.Add(current);
                current = word;
            }
        }
        if (current.Length > 0) lines.Add(current);
        return lines;
    }
}
