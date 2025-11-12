// FILE: Services/StartupLoader.cs
using System;
using System.Linq;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    public static class StartupLoader
    {
        private static bool _started;

        // Countries we want to pre-warm (ISO2)
        private static readonly string[] WarmIso2 =
        {
            "US","CA","GB","DE","FR","IT","ES","NL","SE","NO","DK","FI","IE","CH","PL","CZ",
            "JP","CN","KR","TW","SG","HK","IN","ID","TH","MY","PH","VN","AU","NZ",
            "BR","AR","CL","CO","PE",
            "TR","SA","AE","IL","EG","ZA","NG","KE","MA"
        };

        public static void StartWarmLoad(DataFetcher fetcher)
        {
            if (_started) return;
            _started = true;

            _ = Task.Run(async () =>
            {
                // small stagger so the window can render first
                await Task.Delay(500);
                int completed = 0, total = WarmIso2.Length;

                // tell the UI we’re starting
                AppState.ReportWarmProgress(0, total, null);

                foreach (var iso2 in WarmIso2.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    try { await fetcher.FetchForCountryAsync(iso2); }
                    catch { /*continue*/ }

                    completed++;
                    AppState.ReportWarmProgress(completed, total, iso2);
                    await Task.Delay(500); // gentle throttle; TE is picky
                }

                // final tick
                AppState.ReportWarmProgress(total, total, null);
            });
        }
    }
}
