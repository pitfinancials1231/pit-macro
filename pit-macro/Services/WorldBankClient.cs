using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using pit_macro.Models;

namespace pit_macro.Services
{
    /// <summary>
    /// Minimal World Bank client that always materializes values (no leaking JsonDocument/JsonElement).
    /// </summary>
    public sealed class WorldBankClient
    {
        private static readonly HttpClient _http = new()
        {
            Timeout = TimeSpan.FromSeconds(25),
            BaseAddress = new Uri("https://api.worldbank.org/")
        };

        // Mappings to World Bank indicator codes (stable & free)
        // - CPI YoY: FP.CPI.TOTL.ZG
        // - Unemployment rate (%): SL.UEM.TOTL.ZS
        // - Lending interest rate (%): FR.INR.LEND
        // - Government debt (% of GDP): GC.DOD.TOTL.GD.ZS
        // - Broad money YoY (%): FM.LBL.BMNY.ZG
        public Task<SeriesPoint> GetCpiYoYAsync(string iso3) => GetLatestAnnualAsync(iso3, "FP.CPI.TOTL.ZG");
        public Task<SeriesPoint> GetUnemploymentAsync(string iso3) => GetLatestAnnualAsync(iso3, "SL.UEM.TOTL.ZS");
        public Task<SeriesPoint> GetLendingRateAsync(string iso3) => GetLatestAnnualAsync(iso3, "FR.INR.LEND");
        public Task<SeriesPoint> GetGovDebtPctGdpAsync(string iso3) => GetLatestAnnualAsync(iso3, "GC.DOD.TOTL.GD.ZS");
        public Task<SeriesPoint> GetBroadMoneyYoYAsync(string iso3) => GetLatestAnnualAsync(iso3, "FM.LBL.BMNY.ZG");

        private static async Task<SeriesPoint> GetLatestAnnualAsync(string iso3, string indicator)
        {
            // Example: /v2/country/USA/indicator/FP.CPI.TOTL.ZG?format=json&per_page=60
            var url = $"v2/country/{Uri.EscapeDataString(iso3)}/indicator/{indicator}?format=json&per_page=100";
            using var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
                return new SeriesPoint(); // empty

            await using var s = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(s);

            // World Bank returns: [ {meta...}, [ { "date":"2023", "value": 3.1 }, ... ] ]
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() < 2)
                return new SeriesPoint();

            var data = doc.RootElement[1];
            if (data.ValueKind != JsonValueKind.Array || data.GetArrayLength() == 0)
                return new SeriesPoint();

            foreach (var el in data.EnumerateArray())
            {
                // iterate in order; API gives newest first
                if (!el.TryGetProperty("value", out var vEl)) continue;
                if (vEl.ValueKind is JsonValueKind.Null) continue;

                if (double.TryParse(vEl.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
                {
                    string? year = el.TryGetProperty("date", out var dEl) ? dEl.GetString() : null;

                    DateTime? asOf = null;
                    if (int.TryParse(year, out var y))
                        asOf = new DateTime(y, 12, 31);

                    return new SeriesPoint
                    {
                        Value = val,
                        AsOf = asOf
                    };
                }
            }

            return new SeriesPoint();
        }
    }
}
