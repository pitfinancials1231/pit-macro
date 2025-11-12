using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using pit_macro.Models;

namespace pit_macro.Services
{
    /// <summary>
    /// Minimal FRED client that returns plain values (no JsonDocument leaks).
    /// Needs an API key but will still be "ready=false" if missing.
    /// </summary>
    public sealed class FredClient
    {
        private readonly string? _key;
        public bool IsReady => !string.IsNullOrWhiteSpace(_key);

        private static readonly HttpClient _http = new()
        {
            Timeout = TimeSpan.FromSeconds(25),
            BaseAddress = new Uri("https://api.stlouisfed.org/fred/")
        };

        public FredClient(string? apiKey) => _key = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey;

        // WALCL = Fed Total Assets (levels). We'll compute YoY from observations.
        public async Task<SeriesPoint> WalclYoYAsync()
        {
            if (!IsReady) return new SeriesPoint();

            var (last, lastDate, oneYrAgo) = await GetTwoPointsAsync("series/observations?series_id=WALCL");
            if (last is null || oneYrAgo is null) return new SeriesPoint();

            var yoy = (oneYrAgo == 0) ? (double?)null : ((last.Value - oneYrAgo.Value) / oneYrAgo.Value) * 100.0;
            return new SeriesPoint { Value = yoy, AsOf = lastDate };
        }

        // Nonfarm Payrolls (PAYEMS) latest level
        public async Task<SeriesPoint> GetNonfarmPayrollsAsync()
        {
            if (!IsReady) return new SeriesPoint();

            var (last, lastDate, _) = await GetTwoPointsAsync("series/observations?series_id=PAYEMS");
            return new SeriesPoint { Value = last, AsOf = lastDate };
        }

        // Effective Fed Funds Rate (DFF) latest level (daily series; we just take the latest)
        public async Task<SeriesPoint> GetPolicyRateAsync()
        {
            if (!IsReady) return new SeriesPoint();
            var (last, lastDate, _) = await GetTwoPointsAsync("series/observations?series_id=DFF");
            return new SeriesPoint { Value = last, AsOf = lastDate };
        }

        // -------- internals --------

        private async Task<(double? last, DateTime? lastDate, double? oneYearAgo)> GetTwoPointsAsync(string pathWithQuery)
        {
            // Pull ~15 months to safely compute YoY
            var start = DateTime.UtcNow.AddMonths(-15).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var url = $"{pathWithQuery}&api_key={Uri.EscapeDataString(_key!)}&file_type=json&observation_start={start}";

            using var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return (null, null, null);

            await using var s = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(s);

            if (!doc.RootElement.TryGetProperty("observations", out var obs) || obs.ValueKind != JsonValueKind.Array || obs.GetArrayLength() == 0)
                return (null, null, null);

            double? last = null;
            DateTime? lastDate = null;
            double? oneYearAgo = null;

            for (int i = 0; i < obs.GetArrayLength(); i++)
            {
                var o = obs[i];
                var ds = o.TryGetProperty("date", out var dEl) ? dEl.GetString() : null;
                var vs = o.TryGetProperty("value", out var vEl) ? vEl.GetString() : null;

                if (!DateTime.TryParse(ds, out var dt)) continue;
                if (!double.TryParse(vs, NumberStyles.Any, CultureInfo.InvariantCulture, out var val)) continue;

                last = val; lastDate = dt; // running last

                // pick the first observation that's ~12 months behind the last to estimate YoY baseline
                // (simple linear scan is ok for small window)
            }

            if (last.HasValue && lastDate.HasValue)
            {
                var target = lastDate.Value.AddYears(-1);
                // second pass: get closest to one year ago
                double? bestVal = null;
                TimeSpan bestDiff = TimeSpan.MaxValue;

                foreach (var o in doc.RootElement.GetProperty("observations").EnumerateArray())
                {
                    if (!DateTime.TryParse(o.GetProperty("date").GetString(), out var d)) continue;
                    if (!double.TryParse(o.GetProperty("value").GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) continue;
                    var diff = (d - target).Duration();
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        bestVal = v;
                    }
                }
                oneYearAgo = bestVal;
            }

            return (last, lastDate, oneYearAgo);
        }
    }
}
