namespace pit_macro.Models
{
    public class MacroMetrics
    {
        public string CountryCode { get; set; } = "";
        public string CountryName { get; set; } = "";

        // ---- Timestamp (added)
        // Preferred: LastUpdatedUtc; Back-compat alias: LastUpdated
        public string? LastUpdatedUtc { get; set; }
        public string? LastUpdated { get => LastUpdatedUtc; set => LastUpdatedUtc = value; }

        // World Bank (no key)
        public double? CPIYoY { get; set; }
        public string? CPIYoYDate { get; set; }
        public double? UnemploymentRate { get; set; }
        public string? UnemploymentDate { get; set; }
        public double? InterestRate { get; set; }
        public string? InterestRateDate { get; set; }
        public double? GovernmentDebtPctGDP { get; set; }
        public string? GovernmentDebtPctGDPDate { get; set; }
        public double? BroadMoneyYoY { get; set; }
        public string? BroadMoneyYoYDate { get; set; }

        // Liquidity axis (primary)
        public double? CBBalanceSheetYoY { get; set; }
        public string? CBBalanceSheetYoYDate { get; set; }

        // TradingEconomics
        public double? CoreCPIYoY { get; set; }
        public string? CoreCPIYoYDate { get; set; }
        public double? PPIMoM { get; set; }
        public string? PPIMoMDate { get; set; }
        public double? ManufacturingPMI { get; set; }
        public string? ManufacturingPMIDate { get; set; }
        public double? ServicesPMI { get; set; }
        public string? ServicesPMIDate { get; set; }
        public double? ConsumerConfidence { get; set; }
        public string? ConsumerConfidenceDate { get; set; }
        public double? JoblessClaims { get; set; }
        public string? JoblessClaimsDate { get; set; }

        // FRED (US only)
        public double? FedAssetsYoY { get; set; }
        public string? FedAssetsYoYDate { get; set; }
        public double? NonfarmPayrolls { get; set; }
        public string? NonfarmPayrollsDate { get; set; }
    }
}
