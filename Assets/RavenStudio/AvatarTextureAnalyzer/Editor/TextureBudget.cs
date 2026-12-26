using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RavenStudio.AvatarTextures
{
    // This part deliberately has no dependency on the Unity runtime.
    internal static class TextureBudget
    {
        internal static long Estimate(int width, int height, int levels, int cap,
            Func<int,int,long> bytesAtLevel)
        {
            if (width <= 0 || height <= 0 || levels <= 0 || cap < 0) return -1;
            // Keep the source mip policy: one level stays one. An imported partial
            // chain loses only the top levels that were dropped by the cap.
            while (cap > 0 && Math.Max(width, height) > cap)
            {
                width = Math.Max(1, width / 2);
                height = Math.Max(1, height / 2);
                levels = Math.Max(1, levels - 1);
            }
            long total = 0;
            for (int i = 0; i < levels; i++)
            {
                long size = bytesAtLevel(width, height);
                if (size <= 0 || size > long.MaxValue - total) return -1;
                total += size;
                if (width == 1 && height == 1) break;
                width = Math.Max(1, width / 2);
                height = Math.Max(1, height / 2);
            }
            return total;
        }

        internal static string Size(long bytes)
        {
            if (bytes < 0) return "—";
            if (bytes < 1024) return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1048576) return (bytes / 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " KiB";
            return (bytes / 1048576.0).ToString("0.##", CultureInfo.InvariantCulture) + " MiB";
        }

        // Spreadsheet-safe text, including leading whitespace and full width characters.
        internal static string Cell(string text)
        {
            text = (text ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('\t',' ');
            string stripped = text.TrimStart();
            if (stripped.Length > 0 && "=+-@＝＋－＠".IndexOf(stripped[0]) >= 0)
                text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        internal static bool Contains(string field, string query)
        {
            return string.IsNullOrEmpty(query) ||
                   (field != null && field.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    internal sealed class Usage
    {
        internal readonly string Hierarchy, Material, Property;
        internal readonly int Slot;
        internal Usage(string hierarchy, int slot, string material, string property)
        {
            Hierarchy = hierarchy;
            Slot = slot;
            Material = material;
            Property = property;
        }
        public override string ToString() => Hierarchy + "   ›   [" + Slot + "] " + Material + "   ›   " + Property;
    }

    internal sealed class TextureRecord
    {
        internal int Id, Width, Height, Levels;
        internal string Name, Format, Path;
        internal bool Readable, Streaming;
        internal long Bytes = -1;
        internal readonly Dictionary<int, long> Savings = new Dictionary<int, long>();
        internal readonly List<Usage> Uses = new List<Usage>();
        internal readonly HashSet<int> Materials = new HashSet<int>();
        internal readonly HashSet<int> Renderers = new HashSet<int>();
        internal bool Shared => Materials.Count > 1 || Renderers.Count > 1;
        internal bool Review => Readable || Bytes >= 8L * 1024 * 1024 || Math.Max(Width, Height) > 2048;
        internal long Saving(int cap) => Savings.TryGetValue(cap, out var value) ? value : 0;
        internal bool Matches(string query)
        {
            if (TextureBudget.Contains(Name, query) || TextureBudget.Contains(Path, query) ||
                TextureBudget.Contains(Format, query)) return true;
            foreach (var use in Uses)
                if (TextureBudget.Contains(use.Material, query) || TextureBudget.Contains(use.Property, query) ||
                    TextureBudget.Contains(use.Hierarchy, query)) return true;
            return false;
        }
    }

    internal sealed class TextureReport
    {
        internal static readonly int[] Caps = { 4096, 2048, 1024, 512 };
        internal readonly Dictionary<int, TextureRecord> Rows = new Dictionary<int, TextureRecord>();
        internal readonly HashSet<int> Materials = new HashSet<int>();
        internal readonly HashSet<int> Skipped = new HashSet<int>();
        internal int RendererCount, Errors, EmptySlots, Unknown;
        internal long Total;
        internal string FirstWarning;
        internal void Add(int id, Func<TextureRecord> create, int renderer, int material, Usage use)
        {
            if (!Rows.TryGetValue(id, out var row))
            {
                row = create();
                row.Id = id;
                Rows.Add(id, row);
                if (row.Bytes >= 0) Total += row.Bytes;
                else Unknown++;
            }
            row.Materials.Add(material);
            row.Renderers.Add(renderer);
            row.Uses.Add(use);
        }

        internal static string Csv(IEnumerable<TextureRecord> rows, int cap)
        {
            var sb = new StringBuilder();
            sb.Append("texture,width,height,format,mip_levels,read_write,streaming,estimated_bytes,saving_at_")
              .Append(cap).Append("_bytes,renderers,materials,references,asset_path,usage\r\n");
            foreach (var row in rows)
            {
                sb.Append(TextureBudget.Cell(row.Name)).Append(',').Append(row.Width).Append(',')
                  .Append(row.Height).Append(',').Append(TextureBudget.Cell(row.Format)).Append(',')
                  .Append(row.Levels).Append(',').Append(row.Readable).Append(',').Append(row.Streaming).Append(',');
                if (row.Bytes >= 0) sb.Append(row.Bytes);
                sb.Append(',');
                if (row.Savings.TryGetValue(cap, out var value)) sb.Append(value);
                sb.Append(',').Append(row.Renderers.Count).Append(',').Append(row.Materials.Count).Append(',')
                  .Append(row.Uses.Count).Append(',').Append(TextureBudget.Cell(row.Path)).Append(',')
                  .Append(TextureBudget.Cell(string.Join(" | ", row.Uses))).Append("\r\n");
            }
            return sb.ToString();
        }
    }
}
