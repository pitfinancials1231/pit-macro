namespace pit_macro.Models
{
    public class CountryState
    {
        // Range: -1..+1 where +1 is most supportive / easy
        public double InterestScore { get; set; }
        public double LiquidityScore { get; set; }

        public string InterestLabel =>
            InterestScore >= 0.35 ? "Low (Supportive)" :
            InterestScore <= -0.35 ? "High (Tight)" : "In-between";

        public string LiquidityLabel =>
            LiquidityScore >= 0.35 ? "BS ↑ (Supportive)" :
            LiquidityScore <= -0.35 ? "BS ↓ (Tight)" : "In-between";
    }
}
