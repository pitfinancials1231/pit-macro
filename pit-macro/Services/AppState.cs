// FILE: Services/AppState.cs
using System;

namespace pit_macro
{
    /// <summary>
    /// App-wide event hub to notify pages when data warms/updates.
    /// Keep exactly ONE copy of this class in the project.
    /// </summary>
    public static class AppState
    {
        // Fired when a country's metrics have been refreshed and cached.
        public static event Action<string>? CountryUpdated;

        /// <summary>Raise the CountryUpdated event.</summary>
        public static void RaiseCountryUpdated(string iso2)
        {
            CountryUpdated?.Invoke(iso2);
        }

        // Warm progress for startup prefetch: (completed, total, lastIso2)
        public static event Action<int, int, string?>? WarmProgress;

        /// <summary>Report warm progress to any listeners (e.g., Home page).</summary>
        public static void ReportWarmProgress(int completed, int total, string? lastIso2 = null)
        {
            WarmProgress?.Invoke(completed, total, lastIso2);
        }
    }
}
