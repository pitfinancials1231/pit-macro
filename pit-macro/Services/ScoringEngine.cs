using pit_macro.Models;
using System;

namespace pit_macro.Services
{
    // X-axis: Interest (lower = supportive)
    // Y-axis: Central Bank Balance Sheet YoY (higher = supportive)
    public class ScoringEngine
    {
        private static double Clamp(double x) => Math.Max(-1, Math.Min(1, x));
        private static double Z(double val, double mid, double halfSpan) => Clamp((val - mid) / halfSpan);

        public CountryState Score(MacroMetrics m)
        {
            // Interest: invert lending rate so lower rates score higher
            double interestScore = 0;
            if (m.InterestRate is double r)
                interestScore = Clamp(-Z(r, mid: 6.0, halfSpan: 8.0)); // ~ -1@>14%, +1@<-2%

            // Liquidity: prefer actual central-bank balance sheet YoY; fallback to M2 YoY
            double? bs = m.CBBalanceSheetYoY;
            if (bs is null && m.FedAssetsYoY is double usWalcl) bs = usWalcl; // US special
            if (bs is null) bs = m.BroadMoneyYoY;

            double liqScore = 0;
            if (bs is double y)
                liqScore = Z(y, mid: 0.0, halfSpan: 15.0); // >+15% strongly supportive; <−15% strongly tight

            return new CountryState
            {
                InterestScore = interestScore,
                LiquidityScore = liqScore
            };
        }
    }
}
