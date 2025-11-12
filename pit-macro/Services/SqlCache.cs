// FILE: Services/SqlCache.cs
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
    /// Lightweight file-based cache. Keeps one JSON file per country (ISO2).
    /// This replaces any older SQLite impl and removes the ToString overload errors.
    /// </summary>
    public sealed class SqlCache
    {
        private static readonly string CacheDir =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Cache");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public SqlCache()
        {
            Directory.CreateDirectory(CacheDir);
        }

        private static string PathFor(string iso2) =>
            Path.Combine(CacheDir, $"metrics_{(iso2 ?? "XX").ToUpperInvariant()}.json");

        /// <summary>
        /// Saves the latest metrics snapshot. This is fast, atomic, and safe for local use.
        /// </summary>
        public void Save(MacroMetrics m)
        {
            if (m is null) return;
            // Guarantee a timestamp; NOTE: format FIRST, then provider (fixes CS1503)
            m.LastUpdatedUtc ??= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

            var path = PathFor(m.CountryCode?.Length == 3
                ? Iso3ToIso2(m.CountryCode) ?? "XX"
                : m.CountryCode);

            var tmp = path + ".tmp";
            var json = JsonSerializer.Serialize(m, JsonOpts);
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        /// <summary>
        /// Attempts to read a cached snapshot. Returns null if not present or invalid.
        /// </summary>
        public MacroMetrics? TryGet(string iso2)
        {
            try
            {
                var path = PathFor(iso2);
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<MacroMetrics>(json, JsonOpts);
            }
            catch { return null; }
        }

        // Optional: async helpers (not required by callers, but handy)
        public async Task SaveAsync(MacroMetrics m)
        {
            if (m is null) return;
            m.LastUpdatedUtc ??= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

            var path = PathFor(m.CountryCode?.Length == 3
                ? Iso3ToIso2(m.CountryCode) ?? "XX"
                : m.CountryCode);

            var tmp = path + ".tmp";
            var json = JsonSerializer.Serialize(m, JsonOpts);
            await File.WriteAllTextAsync(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public async Task<MacroMetrics?> TryGetAsync(string iso2)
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

        /// <summary>
        /// Minimal ISO3→ISO2 helper (extend when needed). If unknown, return null.
        /// </summary>
        private static string? Iso3ToIso2(string iso3) => (iso3 ?? "").ToUpperInvariant() switch
        {
            "USA" => "US",
            "CAN" => "CA",
            "MEX" => "MX",
            "BRA" => "BR",
            "ARG" => "AR",
            "CHL" => "CL",
            "COL" => "CO",
            "PER" => "PE",
            "GBR" => "GB",
            "DEU" => "DE",
            "FRA" => "FR",
            "ITA" => "IT",
            "ESP" => "ES",
            "NLD" => "NL",
            "SWE" => "SE",
            "NOR" => "NO",
            "DNK" => "DK",
            "FIN" => "FI",
            "IRL" => "IE",
            "CHE" => "CH",
            "POL" => "PL",
            "CZE" => "CZ",
            "AUT" => "AT",
            "BEL" => "BE",
            "PRT" => "PT",
            "GRC" => "GR",
            "HUN" => "HU",
            "JPN" => "JP",
            "CHN" => "CN",
            "KOR" => "KR",
            "TWN" => "TW",
            "SGP" => "SG",
            "HKG" => "HK",
            "IND" => "IN",
            "IDN" => "ID",
            "THA" => "TH",
            "MYS" => "MY",
            "PHL" => "PH",
            "VNM" => "VN",
            "AUS" => "AU",
            "NZL" => "NZ",
            "TUR" => "TR",
            "SAU" => "SA",
            "ARE" => "AE",
            "ISR" => "IL",
            "EGY" => "EG",
            "ZAF" => "ZA",
            "NGA" => "NG",
            "KEN" => "KE",
            "MAR" => "MA",
            "PAK" => "PK",
            _ => null
        };
    }
}
