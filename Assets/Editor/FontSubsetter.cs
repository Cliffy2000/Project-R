// Trims a TrueType font (.ttf, glyf outlines) to the characters it's given: the glyphs those
// characters map to (and the parts of composite glyphs) keep their outlines, every other
// glyph is left empty, and the character map lists only the kept characters, so a character
// left out is missing from the font (not drawn blank). Glyph numbers don't change, so the
// metrics, kerning (GPOS, kern) and substitution (GSUB) tables stay valid as they are. Glyph
// names (post) are dropped, and so are the tables only print and vertical text use. Plain
// C#, no Unity: FontSubsetBuild runs it on every build.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Dropped is fixed data
public static class FontSubsetter
{
    // Tables no renderer here reads: glyph names are cut from post, the rest go.
    static readonly HashSet<string> Dropped = new() { "DSIG", "hdmx", "LTSH", "VDMX", "vhea", "vmtx", "PCLT", "EBDT", "EBLC", "EBSC", "CBDT", "CBLC", "sbix", "SVG ", "BASE", "JSTF", "MATH", "meta" };

    // null when the font isn't TrueType outlines (CFF .otf, a collection): left as it is.
    public static byte[] Subset(byte[] font, ICollection<int> codepoints)
    {
        if (font.Length < 12 || U32(font, 0) != 0x00010000) return null;
        var tables = new Dictionary<string, byte[]>();
        int count = U16(font, 4);
        for (int i = 0; i < count; i++)
        {
            int rec = 12 + i * 16;
            string tag = System.Text.Encoding.ASCII.GetString(font, rec, 4);
            int offset = (int)U32(font, rec + 8), length = (int)U32(font, rec + 12);
            var data = new byte[length];
            Array.Copy(font, offset, data, 0, length);
            tables[tag] = data;
        }
        if (!tables.ContainsKey("glyf") || !tables.ContainsKey("loca") || !tables.ContainsKey("cmap") || !tables.ContainsKey("head") || !tables.ContainsKey("maxp")) return null;

        var head = tables["head"];
        int numGlyphs = U16(tables["maxp"], 4);
        bool longLoca = S16(head, 50) == 1;
        var loca = tables["loca"];
        var glyf = tables["glyf"];
        int Start(int g) => longLoca ? (int)U32(loca, g * 4) : U16(loca, g * 2) * 2;

        // The kept characters and their glyphs, then the parts of composites.
        var map = ReadCmap(tables["cmap"]);
        var kept = new SortedDictionary<int, int>(); // codepoint -> glyph
        foreach (int c in codepoints)
            if (map.TryGetValue(c, out int g) && g > 0 && g < numGlyphs) kept[c] = g;
        var glyphs = new HashSet<int> { 0 };
        var todo = new Stack<int>(kept.Values);
        while (todo.Count > 0)
        {
            int g = todo.Pop();
            if (!glyphs.Add(g)) continue;
            int s = Start(g), e = Start(g + 1);
            if (e - s < 10 || S16(glyf, s) >= 0) continue; // empty or simple
            int p = s + 10;
            while (true)
            {
                int flags = U16(glyf, p), part = U16(glyf, p + 2);
                if (part < numGlyphs && !glyphs.Contains(part)) todo.Push(part);
                p += 4 + ((flags & 0x0001) != 0 ? 4 : 2);
                if ((flags & 0x0008) != 0) p += 2;
                else if ((flags & 0x0040) != 0) p += 4;
                else if ((flags & 0x0080) != 0) p += 8;
                if ((flags & 0x0020) == 0) break;
            }
        }

        // glyf and loca: kept outlines copied (4-byte aligned), the rest empty; loca long.
        var newGlyf = new MemoryStream();
        var newLoca = new byte[(numGlyphs + 1) * 4];
        for (int g = 0; g < numGlyphs; g++)
        {
            W32(newLoca, g * 4, (uint)newGlyf.Length);
            if (!glyphs.Contains(g)) continue;
            int s = Start(g), e = Start(g + 1);
            if (e > s) newGlyf.Write(glyf, s, e - s);
            while (newGlyf.Length % 4 != 0) newGlyf.WriteByte(0);
        }
        W32(newLoca, numGlyphs * 4, (uint)newGlyf.Length);
        tables["glyf"] = newGlyf.ToArray();
        tables["loca"] = newLoca;
        head = (byte[])head.Clone();
        W16(head, 50, 1);
        tables["head"] = head;

        tables["cmap"] = WriteCmap(kept);
        if (tables.TryGetValue("post", out var post) && post.Length >= 32)
        {
            var p3 = post.Take(32).ToArray();
            W32(p3, 0, 0x00030000);
            tables["post"] = p3;
        }
        foreach (var tag in Dropped) tables.Remove(tag);
        return Write(tables);
    }

    // Every Unicode mapping of the font: format 12 (all planes) or 4 (the BMP), platform 3 or 0.
    static Dictionary<int, int> ReadCmap(byte[] cmap)
    {
        int n = U16(cmap, 2), best = -1, bestRank = -1;
        for (int i = 0; i < n; i++)
        {
            int platform = U16(cmap, 4 + i * 8), encoding = U16(cmap, 6 + i * 8);
            int offset = (int)U32(cmap, 8 + i * 8), format = U16(cmap, offset);
            int rank = format == 12 && (platform == 3 && encoding == 10 || platform == 0) ? 2
                     : format == 4 && (platform == 3 && encoding == 1 || platform == 0) ? 1 : -1;
            if (rank > bestRank) { bestRank = rank; best = offset; }
        }
        var map = new Dictionary<int, int>();
        if (best < 0) return map;
        if (U16(cmap, best) == 12)
        {
            int groups = (int)U32(cmap, best + 12);
            for (int i = 0; i < groups; i++)
            {
                int p = best + 16 + i * 12;
                int from = (int)U32(cmap, p), to = (int)U32(cmap, p + 4), glyph = (int)U32(cmap, p + 8);
                for (int c = from; c <= to; c++) map[c] = glyph + (c - from);
            }
        }
        else
        {
            int segs = U16(cmap, best + 6) / 2;
            int ends = best + 14, starts = ends + segs * 2 + 2, deltas = starts + segs * 2, ranges = deltas + segs * 2;
            for (int i = 0; i < segs; i++)
            {
                int end = U16(cmap, ends + i * 2), start = U16(cmap, starts + i * 2);
                int delta = S16(cmap, deltas + i * 2), range = U16(cmap, ranges + i * 2);
                if (start == 0xFFFF) continue;
                for (int c = start; c <= end; c++)
                {
                    int g;
                    if (range == 0) g = (c + delta) & 0xFFFF;
                    else
                    {
                        int at = ranges + i * 2 + range + (c - start) * 2;
                        g = U16(cmap, at);
                        if (g != 0) g = (g + delta) & 0xFFFF;
                    }
                    if (g != 0) map[c] = g;
                }
            }
        }
        return map;
    }

    // A format 4 table (the BMP, one segment per run of characters with consecutive glyphs)
    // for platform 3 encoding 1, and a format 12 table for every plane (3, 10).
    static byte[] WriteCmap(SortedDictionary<int, int> kept)
    {
        var runs = new List<(int from, int to, int glyph)>();
        foreach (var kv in kept)
        {
            if (runs.Count > 0 && runs[^1].to == kv.Key - 1 && runs[^1].glyph + (kv.Key - runs[^1].from) == kv.Value)
                runs[^1] = (runs[^1].from, kv.Key, runs[^1].glyph);
            else runs.Add((kv.Key, kv.Key, kv.Value));
        }
        var bmp = runs.Where(r => r.to < 0xFFFF).ToList();
        int segs = bmp.Count + 1;
        var f4 = new byte[16 + segs * 8];
        W16(f4, 0, 4);
        W16(f4, 2, (ushort)Math.Min(f4.Length, 0xFFFF));
        W16(f4, 6, (ushort)(segs * 2));
        int pow = 1, log = 0;
        while (pow * 2 <= segs) { pow *= 2; log++; }
        W16(f4, 8, (ushort)(pow * 2));
        W16(f4, 10, (ushort)log);
        W16(f4, 12, (ushort)(segs * 2 - pow * 2));
        int endsAt = 14, startsAt = 16 + segs * 2, deltasAt = startsAt + segs * 2, rangesAt = deltasAt + segs * 2;
        for (int i = 0; i < segs; i++)
        {
            bool last = i == bmp.Count;
            int from = last ? 0xFFFF : bmp[i].from, to = last ? 0xFFFF : bmp[i].to;
            int delta = last ? 1 : bmp[i].glyph - bmp[i].from;
            W16(f4, endsAt + i * 2, (ushort)to);
            W16(f4, startsAt + i * 2, (ushort)from);
            W16(f4, deltasAt + i * 2, (ushort)(delta & 0xFFFF));
            W16(f4, rangesAt + i * 2, 0);
        }
        var f12 = new byte[16 + runs.Count * 12];
        W16(f12, 0, 12);
        W32(f12, 4, (uint)f12.Length);
        W32(f12, 12, (uint)runs.Count);
        for (int i = 0; i < runs.Count; i++)
        {
            W32(f12, 16 + i * 12, (uint)runs[i].from);
            W32(f12, 20 + i * 12, (uint)runs[i].to);
            W32(f12, 24 + i * 12, (uint)runs[i].glyph);
        }
        var cmap = new byte[4 + 2 * 8 + f4.Length + f12.Length];
        W16(cmap, 2, 2);
        W16(cmap, 4, 3); W16(cmap, 6, 1); W32(cmap, 8, (uint)(4 + 16));
        W16(cmap, 12, 3); W16(cmap, 14, 10); W32(cmap, 16, (uint)(4 + 16 + f4.Length));
        Array.Copy(f4, 0, cmap, 20, f4.Length);
        Array.Copy(f12, 0, cmap, 20 + f4.Length, f12.Length);
        return cmap;
    }

    // The font file: the table directory (tags in order), each table 4-byte aligned with its
    // checksum, and head's checkSumAdjustment for the whole file.
    static byte[] Write(Dictionary<string, byte[]> tables)
    {
        var tags = tables.Keys.OrderBy(t => t, StringComparer.Ordinal).ToList();
        W32(tables["head"], 8, 0);
        int n = tags.Count, pow = 1, log = 0;
        while (pow * 2 <= n) { pow *= 2; log++; }
        var dir = new byte[12 + n * 16];
        W32(dir, 0, 0x00010000);
        W16(dir, 4, (ushort)n);
        W16(dir, 6, (ushort)(pow * 16));
        W16(dir, 8, (ushort)log);
        W16(dir, 10, (ushort)(n * 16 - pow * 16));
        var body = new MemoryStream();
        int headAt = 0;
        for (int i = 0; i < n; i++)
        {
            var data = tables[tags[i]];
            int offset = dir.Length + (int)body.Length;
            if (tags[i] == "head") headAt = offset;
            System.Text.Encoding.ASCII.GetBytes(tags[i]).CopyTo(dir, 12 + i * 16);
            W32(dir, 16 + i * 16, Checksum(data));
            W32(dir, 20 + i * 16, (uint)offset);
            W32(dir, 24 + i * 16, (uint)data.Length);
            body.Write(data, 0, data.Length);
            while (body.Length % 4 != 0) body.WriteByte(0);
        }
        var file = new byte[dir.Length + body.Length];
        dir.CopyTo(file, 0);
        body.ToArray().CopyTo(file, dir.Length);
        W32(file, headAt + 8, unchecked(0xB1B0AFBA - Checksum(file)));
        return file;
    }

    // Every character the game can show: everything in the text files (Assets/Data, all
    // languages, keys and all, \u escapes read), typed into scenes and prefabs, and written
    // in the scripts (the shop's token mark ●, the HP preview's −), plus printable ASCII,
    // Latin-1, general punctuation, arrows, math signs, shapes, common symbols, CJK
    // punctuation, the kana and the full-width forms, whatever the text uses today.
    public static SortedSet<int> GameCharacters(string assets)
    {
        var chars = new SortedSet<int>();
        void Range(int from, int to) { for (int c = from; c <= to; c++) chars.Add(c); }
        Range(0x20, 0x7E); Range(0xA0, 0xFF); Range(0x2000, 0x206F); Range(0x2190, 0x22FF); Range(0x25A0, 0x26FF);
        Range(0x3000, 0x30FF); Range(0xFF00, 0xFFEF);
        chars.Add(0x25A1); // □, TMP's missing-character mark
        var escape = new System.Text.RegularExpressions.Regex(@"\\u([0-9a-fA-F]{4})");
        void Add(string text)
        {
            text = escape.Replace(text, m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
            for (int i = 0; i < text.Length; i++)
            {
                int c = char.ConvertToUtf32(text, i);
                if (char.IsHighSurrogate(text[i])) i++;
                if (c >= 0x20) chars.Add(c);
            }
        }
        foreach (var f in Directory.EnumerateFiles(Path.Combine(assets, "Data"), "*.json", SearchOption.AllDirectories)) Add(File.ReadAllText(f));
        foreach (var f in Directory.EnumerateFiles(assets, "*.cs", SearchOption.AllDirectories))
            if (!f.Contains("Legacy~")) Add(File.ReadAllText(f));
        foreach (var pattern in new[] { "*.prefab", "*.unity" })
            foreach (var f in Directory.EnumerateFiles(assets, pattern, SearchOption.AllDirectories))
            {
                if (f.Contains("Legacy~")) continue;
                foreach (var line in File.ReadLines(f))
                    if (line.TrimStart().StartsWith("m_text:")) Add(line);
            }
        return chars;
    }

    static uint Checksum(byte[] data)
    {
        uint sum = 0;
        for (int i = 0; i < data.Length; i += 4)
        {
            uint v = 0;
            for (int k = 0; k < 4; k++) v = (v << 8) | (i + k < data.Length ? data[i + k] : 0u);
            sum = unchecked(sum + v);
        }
        return sum;
    }

    static int U16(byte[] b, int p) => b[p] << 8 | b[p + 1];
    static int S16(byte[] b, int p) => (short)(b[p] << 8 | b[p + 1]);
    static uint U32(byte[] b, int p) => (uint)(b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]);
    static void W16(byte[] b, int p, int v) { b[p] = (byte)(v >> 8); b[p + 1] = (byte)v; }
    static void W32(byte[] b, int p, uint v) { b[p] = (byte)(v >> 24); b[p + 1] = (byte)(v >> 16); b[p + 2] = (byte)(v >> 8); b[p + 3] = (byte)v; }
}
