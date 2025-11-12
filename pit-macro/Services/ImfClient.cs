using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    public sealed class ImfClient
    {
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(25) };

        // Return a cloned root JsonElement so no disposed JsonDocument ever leaks
        private static async Task<JsonElement?> GetRootAsync(string url)
        {
            using var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            await using var s = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(s);
            return doc.RootElement.Clone();   // <-- safe clone
        }

        private static (double? val, string? period) LatestFromCompact(JsonElement root)
        {
            // CompactData -> DataSet -> Series -> Obs[]
            if (!root.TryGetProperty("CompactData", out var cd)) return (null, null);
            if (!cd.TryGetProperty("DataSet", out var ds)) return (null, null);
            if (!ds.TryGetProperty("Series", out var series)) return (null, null);
            if (!series.TryGetProperty("Obs", out var obs) || obs.ValueKind != JsonValueKind.Array) return (null, null);

            for (int i = obs.GetArrayLength() - 1; i >= 0; i--)
            {
                var o = obs[i];
                if (o.TryGetProperty("@TIME_PERIOD", out var t) &&
                    o.TryGetProperty("@OBS_VALUE", out var vEl))
                {
                    var ts = t.GetString();
                    var vs = vEl.GetString();
                    if (double.TryParse(vs, NumberStyles.Any, CultureInfo.InvariantCulture, out var dv))
                        return (dv, ts);
                }
            }
            return (null, null);
        }

        // PPI (index) MoM computed from last two observations
        public async Task<(double? momPct, string? asOf)> GetPpiMoMAsync(string imfIso, string frequency = "M")
        {
            var url = $"https://dataservices.imf.org/REST/SDMX_JSON.svc/CompactData/IFS/{imfIso}.PPI_IX.{frequency}.?startPeriod=2019";
            var root = await GetRootAsync(url);
            if (root is null) return (null, null);

            if (!root.Value.TryGetProperty("CompactData", out var cd) ||
                !cd.TryGetProperty("DataSet", out var ds) ||
                !ds.TryGetProperty("Series", out var series) ||
                !series.TryGetProperty("Obs", out var obs) ||
                obs.ValueKind != JsonValueKind.Array || obs.GetArrayLength() < 2)
                return (null, null);

            var last = obs[obs.GetArrayLength() - 1];
            var prev = obs[obs.GetArrayLength() - 2];

            if (!last.TryGetProperty("@OBS_VALUE", out var lv) ||
                !prev.TryGetProperty("@OBS_VALUE", out var pv))
                return (null, null);

            if (!double.TryParse(lv.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v2) ||
                !double.TryParse(pv.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v1) ||
                v1 == 0) return (null, null);

            var mom = (v2 - v1) / v1 * 100.0;
            var asOf = last.TryGetProperty("@TIME_PERIOD", out var t) ? t.GetString() : null;
            return (mom, asOf);
        }

        // Central bank balance sheet total assets level (CBAS_XDC or similar concept)
        public async Task<(double? latest, string? asOf)> GetCbAssetsAsync(string imfIso, string frequency = "M")
        {
            var url = $"https://dataservices.imf.org/REST/SDMX_JSON.svc/CompactData/IFS/{imfIso}.CBAS_XDC.{frequency}.?startPeriod=2019";
            var root = await GetRootAsync(url);
            if (root is null) return (null, null);
            return LatestFromCompact(root.Value);
        }
    }
}
