using pit_macro.Models;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    public static class LlmClient
    {
        public static async Task<string> GetSummaryAsync(string country, CountryState state)
        {
            await Task.Delay(400);
            return $"Macro summary for {country}:\n" +
                   $"- Liquidity score: {state.LiquidityScore:0.00}\n" +
                   $"- Interest score: {state.InterestScore:0.00}\n\n" +
                   "Interpretation: If liquidity is high and interest is low, risk assets may perform better.";
        }
    }
}
