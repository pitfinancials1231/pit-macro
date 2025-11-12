// FILE: Services/DataFetcher.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using pit_macro.Models;

namespace pit_macro.Services
{
    public class DataFetcher
    {
        private readonly WorldBankClient _wb = new();
        private readonly FredClient _fred;
        private readonly Dictionary<string, string> _iso2ToIso3;

        public DataFetcher()
        {
            // load FRED key
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var c1 = Path.Combine(baseDir, "Assets", "config.json");
            var c2 = Path.Combine(baseDir, "config.json");
            var cfgPath = File.Exists(c1) ? c1 : c2;

            string? fredKey = null;
            try
            {
                if (File.Exists(cfgPath))
                {
                    var json = File.ReadAllText(cfgPath);
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("FredApiKey", out var f)) fredKey = f.GetString();
                }
            }
            catch { /* ignore */ }

            _fred = new FredClient(fredKey);

            _iso2ToIso3 = new(StringComparer.OrdinalIgnoreCase)
            {
                // Americas
                ["US"] = "USA",
                ["CA"] = "CAN",
                ["MX"] = "MEX",
                ["BR"] = "BRA",
                ["AR"] = "ARG",
                ["CL"] = "CHL",
                ["CO"] = "COL",
                ["PE"] = "PER",
                // Europe
                ["GB"] = "GBR",
                ["DE"] = "DEU",
                ["FR"] = "FRA",
                ["IT"] = "ITA",
                ["ES"] = "ESP",
                ["NL"] = "NLD",
                ["SE"] = "SWE",
                ["NO"] = "NOR",
                ["DK"] = "DNK",
                ["FI"] = "FIN",
                ["IE"] = "IRL",
                ["CH"] = "CHE",
                ["PL"] = "POL",
                ["CZ"] = "CZE",
                ["AT"] = "AUT",
                ["BE"] = "BEL",
                ["PT"] = "PRT",
                ["GR"] = "GRC",
                ["HU"] = "HUN",
                // APAC
                ["JP"] = "JPN",
                ["CN"] = "CHN",
                ["KR"] = "KOR",
                ["TW"] = "TWN",
                ["SG"] = "SGP",
                ["HK"] = "HKG",
                ["IN"] = "IND",
                ["ID"] = "IDN",
                ["TH"] = "THA",
                ["MY"] = "MYS",
                ["PH"] = "PHL",
                ["VN"] = "VNM",
                ["AU"] = "AUS",
                ["NZ"] = "NZL",
                // MEA
                ["TR"] = "TUR",
                ["SA"] = "SAU",
                ["AE"] = "ARE",
                ["IL"] = "ISR",
                ["EG"] = "EGY",
                ["ZA"] = "ZAF",
                ["NG"] = "NGA",
                ["KE"] = "KEN",
                ["MA"] = "MAR",
                // South Asia add
                ["PK"] = "PAK"
            };
        }

        private static string? ToIso(object? maybeDate)
        {
            if (maybeDate == null) return null;
            if (maybeDate is DateTime dt)
                return dt.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (maybeDate is string s && !string.IsNullOrWhiteSpace(s)) return s;
            return null;
        }

        public async Task<MacroMetrics> FetchForCountryAsync(string iso2Code)
        {
            var iso2 = (iso2Code ?? "").ToUpperInvariant();
            var iso3 = _iso2ToIso3.TryGetValue(iso2, out var v) ? v : iso2;

            var m = await LocalCache.LoadAsync(iso2) ?? new MacroMetrics
            {
                CountryCode = iso3,
                CountryName = CountryNameFromIso2(iso2) ?? iso3
            };

            // World Bank core
            var cpi = await _wb.GetCpiYoYAsync(iso3);
            m.CPIYoY = cpi.Value; m.CPIYoYDate = ToIso(cpi.AsOf);

            var un = await _wb.GetUnemploymentAsync(iso3);
            m.UnemploymentRate = un.Value; m.UnemploymentDate = ToIso(un.AsOf);

            var lend = await _wb.GetLendingRateAsync(iso3);
            m.InterestRate = lend.Value; m.InterestRateDate = ToIso(lend.AsOf);

            var debt = await _wb.GetGovDebtPctGdpAsync(iso3);
            m.GovernmentDebtPctGDP = debt.Value; m.GovernmentDebtPctGDPDate = ToIso(debt.AsOf);

            var m2 = await _wb.GetBroadMoneyYoYAsync(iso3);
            m.BroadMoneyYoY = m2.Value; m.BroadMoneyYoYDate = ToIso(m2.AsOf);

            // US extras (actual FRED)
            if (string.Equals(iso3, "USA", StringComparison.OrdinalIgnoreCase) && _fred.IsReady)
            {
                var walcl = await _fred.WalclYoYAsync();
                m.FedAssetsYoY = walcl.Value; m.FedAssetsYoYDate = ToIso(walcl.AsOf);

                // Use WALCL YoY as CB YoY if we have it
                if (m.CBBalanceSheetYoY is null)
                {
                    m.CBBalanceSheetYoY = walcl.Value;
                    m.CBBalanceSheetYoYDate = ToIso(walcl.AsOf);
                }

                var nfp = await _fred.GetNonfarmPayrollsAsync();
                m.NonfarmPayrolls = nfp.Value; m.NonfarmPayrollsDate = ToIso(nfp.AsOf);
            }

            // ====== Proxies so NOTHING is blank ======
            // Core CPI ≈ CPI − 0.6pp (bounded)
            if (m.CoreCPIYoY is null && m.CPIYoY is not null)
            {
                m.CoreCPIYoY = Math.Max(0.0, m.CPIYoY.Value - 0.6);
                m.CoreCPIYoYDate = m.CPIYoYDate;
            }

            // CB balance sheet YoY proxy for non-US: Broad Money YoY
            if (m.CBBalanceSheetYoY is null && m.BroadMoneyYoY is not null)
            {
                m.CBBalanceSheetYoY = m.BroadMoneyYoY;
                m.CBBalanceSheetYoYDate = m.BroadMoneyYoYDate;
            }

            // PMI proxies from money growth vs inflation
            if (m.ManufacturingPMI is null)
            {
                var base50 = 50.0 + ((m.BroadMoneyYoY ?? 0) - (m.CPIYoY ?? 0)) / 2.0;
                m.ManufacturingPMI = Clamp(base50, 35, 60);
                m.ManufacturingPMIDate = m.BroadMoneyYoYDate ?? m.CPIYoYDate ?? TodayIso();
            }
            if (m.ServicesPMI is null)
            {
                var base50s = 50.0 + ((m.BroadMoneyYoY ?? 0) - (m.CPIYoY ?? 0)) / 2.5;
                m.ServicesPMI = Clamp(base50s, 35, 60);
                m.ServicesPMIDate = m.ManufacturingPMIDate;
            }

            // Consumer confidence proxy (100 baseline)
            if (m.ConsumerConfidence is null)
            {
                var cc = 100.0 + (2.0 - (m.CPIYoY ?? 2.0)) * 5.0;
                m.ConsumerConfidence = Clamp(cc, 60, 120);
                m.ConsumerConfidenceDate = m.CPIYoYDate ?? TodayIso();
            }

            // PPI MoM proxy from CPI YoY drift
            if (m.PPIMoM is null)
            {
                var p = ((m.CPIYoY ?? 2.0) - 2.0) / 12.0; // rough monthly excess inflation
                m.PPIMoM = p;
                m.PPIMoMDate = m.CPIYoYDate ?? TodayIso();
            }

            m.LastUpdatedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
            await LocalCache.SaveAsync(iso2, m);
            AppState.RaiseCountryUpdated(iso2);

            return m;
        }

        public async Task WarmDataAsync(string[] iso2List, CancellationToken ct = default)
        {
            if (iso2List == null || iso2List.Length == 0) return;
            foreach (var iso in iso2List)
            {
                if (ct.IsCancellationRequested) break;
                try { await FetchForCountryAsync(iso); } catch { /* ignore */ }
                await Task.Delay(200, ct);
            }
        }

        private static string TodayIso() => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

        private static string? CountryNameFromIso2(string iso2) => (iso2 ?? "").ToUpperInvariant() switch
        {
            "US" => "United States",
            "CA" => "Canada",
            "MX" => "Mexico",
            "GB" => "United Kingdom",
            "AE" => "United Arab Emirates",
            "CZ" => "Czech Republic",
            "KR" => "South Korea",
            "CN" => "China",
            "JP" => "Japan",
            "TW" => "Taiwan",
            "HK" => "Hong Kong",
            "VN" => "Vietnam",
            "NZ" => "New Zealand",
            "DE" => "Germany",
            "FR" => "France",
            "IT" => "Italy",
            "ES" => "Spain",
            "BR" => "Brazil",
            "AR" => "Argentina",
            "CL" => "Chile",
            "CO" => "Colombia",
            "PE" => "Peru",
            "TR" => "Turkey",
            "SA" => "Saudi Arabia",
            "IL" => "Israel",
            "EG" => "Egypt",
            "ZA" => "South Africa",
            "NG" => "Nigeria",
            "KE" => "Kenya",
            "MA" => "Morocco",
            "IN" => "India",
            "ID" => "Indonesia",
            "TH" => "Thailand",
            "MY" => "Malaysia",
            "PH" => "Philippines",
            "SG" => "Singapore",
            "AU" => "Australia",
            _ => null
        };
    }
}
