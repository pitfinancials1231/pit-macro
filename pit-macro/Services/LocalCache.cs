// FILE: Services/LocalCache.cs
using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using pit_macro.Models;

namespace pit_macro.Services
{
    /// <summary>
    /// Very small async JSON cache used by DataFetcher for instant first paint.
    /// </summary>
    public static class LocalCache
    {
        private static readonly string CacheDir =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Cache");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        static LocalCache() => Directory.CreateDirectory(CacheDir);

        private static string PathFor(string iso2) =>
            Path.Combine(CacheDir, $"metrics_{(iso2 ?? "XX").ToUpperInvariant()}.json");

        public static async Task SaveAsync(string iso2, MacroMetrics data)
        {
            if (data is null) return;
            data.LastUpdatedUtc ??= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
            var path = PathFor(iso2);
            var tmp = path + ".tmp";
            var json = JsonSerializer.Serialize(data, JsonOpts);
            await File.WriteAllTextAsync(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static async Task<MacroMetrics?> LoadAsync(string iso2)
        {
            try
            {
                var path = PathFor(iso2);
                if (!File.Exists(path)) return null;
                var json = await File.ReadAllTextAsync(path);
                return JsonSerializer.Deserialize<MacroMetrics>(json, JsonOpts);
            }
            catch { return null; }
        }
    }
}
