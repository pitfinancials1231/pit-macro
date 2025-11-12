using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    public sealed class OecdClient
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

        // ---- helpers --------------------------------------------------------

        private static (double? val, string? dateIso) LatestFromSdmx(JsonElement root)
        {
            if (!root.TryGetProperty("dataSets", out var dataSets) || dataSets.ValueKind != JsonValueKind.Array)
                return (null, null);
            var ds0 = dataSets[0];

            if (!ds0.TryGetProperty("series", out var series) || series.ValueKind != JsonValueKind.Object)
                return (null, null);

            foreach (var kv in series.EnumerateObject())
            {
                if (!kv.Value.TryGetProperty("observations", out var obs) || obs.ValueKind != JsonValueKind.Object)
                    continue;

                double? last = null;
                string? lastIdx = null;
                foreach (var ob in obs.EnumerateObject())
                {
                    var arr = ob.Value;
                    if (arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0 &&
                        arr[0].TryGetDouble(out var v))
                    {
                        last = v;
                        lastIdx = ob.Name;
                    }
                }

                if (last.HasValue)
                {
                    if (root.TryGetProperty("structure", out var st) &&
                        st.TryGetProperty("dimensions", out var dims) &&
                        dims.ValueKind == JsonValueKind.Array &&
                        dims.GetArrayLength() > 1 &&
                        dims[1].TryGetProperty("values", out var timeVals) &&
                        int.TryParse(lastIdx, out var i) &&
                        i >= 0 && i < timeVals.GetArrayLength())
                    {
                        var id = timeVals[i].GetProperty("id").GetString(); // e.g., 2024-10
                        var iso = id is null ? null
                                             : (id.Length == 7 ? id + "-01" : id); // monthly -> pad day
                        return (last, iso);
                    }
                }
            }
            return (null, null);
        }

        // ---- API calls ------------------------------------------------------

        // Consumer Confidence Index (MEI_CLI / CCI)
        public async Task<(double? val, string? dateIso)> GetConsumerConfidenceAsync(string oecdIso3)
        {
            var url = $"https://stats.oecd.org/sdmx-json/data/MEI_CLI/CCI.{oecdIso3}.M/all?contentType=json";
            var root = await GetRootAsync(url);
            if (root is null) return (null, null);
            return LatestFromSdmx(root.Value);
        }

        // Core CPI YoY (PRICES_CPI / subject=XCFE, measure=GY, monthly)
        public async Task<(double? yoy, string? dateIso)> GetCoreCpiYoyAsync(string oecdIso3)
        {
            var url = $"https://stats.oecd.org/sdmx-json/data/PRICES_CPI/XCFE.GY.{oecdIso3}.M/all?contentType=json";
            var root = await GetRootAsync(url);
            if (root is null) return (null, null);
            return LatestFromSdmx(root.Value);
        }
    }
}
