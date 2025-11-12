using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using pit_macro.Models;
using pit_macro.Services;

namespace pit_macro.Pages
{
    public partial class DashboardPage : Page
    {
        private readonly Frame _mainFrame;
        private readonly string _iso2;
        private readonly string _countryName;
        private readonly DataFetcher _fetcher = new();

        public DashboardPage(Frame mainFrame, string iso2, string countryName)
        {
            InitializeComponent();
            _mainFrame = mainFrame;
            _iso2 = (iso2 ?? "").ToUpperInvariant();
            _countryName = string.IsNullOrWhiteSpace(countryName) ? _iso2 : countryName;
            TitleText.Text = $"{_countryName} — Macro Dashboard";
            StatusText.Text = "Loading…";
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_mainFrame.CanGoBack) _mainFrame.GoBack();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var m = await _fetcher.FetchForCountryAsync(_iso2);

                MetricsGrid.ItemsSource = BuildRows(m);

                var idx = ComputePolicyVsCBIndices(m);
                RenderQuadrant(idx);

                LegendText.Text =
                    $"Policy now: {FmtPct(m.InterestRate)} vs avg {FmtPct(idx.PolicyAvg)} → X={idx.PolicyIndex:0.00}\n" +
                    $"CB Real YoY now: {FmtPct(idx.RealCbYoyNow)} vs avg {FmtPct(idx.RealCbYoyAvg)} → Y={idx.CbRealIndex:0.00}\n" +
                    $"(Real CB YoY = CB YoY − CPI YoY; indices clamped to [-1, 1])";

                StatusText.Text = $"Last updated: {m.LastUpdatedUtc}";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Failed to load data";
                MessageBox.Show("Failed to load data: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string F(double? v) => v.HasValue ? v.Value.ToString("0.###", CultureInfo.InvariantCulture) : "—";
        private static string FmtPct(double? v) => v.HasValue ? v.Value.ToString("0.##", CultureInfo.InvariantCulture) + "%" : "—";

        public record MetricRow(string Metric, string Value, string AsOf, string Source, string Tag);

        private static List<MetricRow> BuildRows(MacroMetrics m)
        {
            string Tag(bool actual) => actual ? "Actual" : "Proxy";
            string As(string? d) => string.IsNullOrWhiteSpace(d) ? "—" : d;

            var L = new List<MetricRow>
            {
                new("Unemployment Rate",      F(m.UnemploymentRate),     As(m.UnemploymentDate),       "World Bank",         Tag(m.UnemploymentRate.HasValue)),
                new("Nonfarm Payrolls",       F(m.NonfarmPayrolls),      As(m.NonfarmPayrollsDate),    "FRED (US)",          Tag(m.CountryCode=="USA" && m.NonfarmPayrolls.HasValue)),
                new("CPI (YoY)",              F(m.CPIYoY),               As(m.CPIYoYDate),             "World Bank",         Tag(m.CPIYoY.HasValue)),
                new("Core CPI (YoY)",         F(m.CoreCPIYoY),           As(m.CoreCPIYoYDate),         "Proxy",              Tag(false)),
                new("PPI (MoM)",              F(m.PPIMoM),               As(m.PPIMoMDate),             "Proxy",              Tag(false)),
                new("Manufacturing PMI",      F(m.ManufacturingPMI),     As(m.ManufacturingPMIDate),   "Proxy",              Tag(false)),
                new("Services PMI",           F(m.ServicesPMI),          As(m.ServicesPMIDate),        "Proxy",              Tag(false)),
                new("Consumer Confidence",    F(m.ConsumerConfidence),   As(m.ConsumerConfidenceDate), "Proxy",              Tag(false)),
                new("Policy / Short Rate",    F(m.InterestRate),         As(m.InterestRateDate),       "World Bank",         Tag(m.InterestRateDate!=null)),
                new("CB Balance Sheet (YoY)", F(m.CBBalanceSheetYoY),    As(m.CBBalanceSheetYoYDate),  "FRED/Proxy",         Tag(m.CBBalanceSheetYoYDate!=null)),
                new("Fed Assets YoY",         F(m.FedAssetsYoY),         As(m.FedAssetsYoYDate),       "FRED (US)",          Tag(m.CountryCode=="USA" && m.FedAssetsYoY.HasValue)),
                new("Broad Money (YoY)",      F(m.BroadMoneyYoY),        As(m.BroadMoneyYoYDate),      "World Bank",         Tag(m.BroadMoneyYoY.HasValue)),
                new("Gov’t Debt (% GDP)",     F(m.GovernmentDebtPctGDP), As(m.GovernmentDebtPctGDPDate),"World Bank",        Tag(m.GovernmentDebtPctGDP.HasValue))
            };
            return L;
        }

        private sealed class Indices
        {
            public double PolicyAvg;
            public double PolicyIndex;   // -1..+1 (right=tighter)
            public double RealCbYoyNow;
            public double RealCbYoyAvg;
            public double CbRealIndex;   // -1..+1 (up=more support)
        }

        private static double Clamp(double v, double a, double b) => v < a ? a : (v > b ? b : v);

        private static Indices ComputePolicyVsCBIndices(MacroMetrics m)
        {
            // Policy baseline (fallback): max(1.5, CPIyoy or 2.0)
            double policyNow = m.InterestRate ?? 0.0;
            double cpi = m.CPIYoY ?? 2.0;
            double policyAvg = Math.Max(1.5, cpi);

            double policyIndex = Clamp((policyNow - policyAvg) / 8.0, -1, 1);

            // CB Real YoY = CB YoY − CPI YoY ; baseline 0
            double cbYoy = m.CBBalanceSheetYoY ?? (m.FedAssetsYoY ?? (m.BroadMoneyYoY ?? 0.0));
            double realCbNow = cbYoy - cpi;
            double realAvg = 0.0;
            double cbIndex = Clamp((realCbNow - realAvg) / 20.0, -1, 1);

            return new Indices
            {
                PolicyAvg = policyAvg,
                PolicyIndex = policyIndex,
                RealCbYoyNow = realCbNow,
                RealCbYoyAvg = realAvg,
                CbRealIndex = cbIndex
            };
        }

        private void RenderQuadrant(Indices idx)
        {
            var model = new PlotModel
            {
                Background = OxyColors.Black,
                TextColor = OxyColors.White,
                PlotMargins = new OxyThickness(50, 10, 20, 40)
            };

            var x = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Minimum = -1,
                Maximum = 1,
                MajorStep = 0.5,
                Title = "Policy vs Average  (← looser | tighter →)",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromAColor(40, OxyColors.White)
            };
            var y = new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = -1,
                Maximum = 1,
                MajorStep = 0.5,
                Title = "CB Real YoY vs Average  (↓ less support | more support ↑)",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromAColor(40, OxyColors.White)
            };
            model.Axes.Add(x);
            model.Axes.Add(y);

            var crossX = new LineSeries { Color = OxyColor.FromAColor(80, OxyColors.White) };
            crossX.Points.Add(new DataPoint(0, -1)); crossX.Points.Add(new DataPoint(0, 1));
            model.Series.Add(crossX);

            var crossY = new LineSeries { Color = OxyColor.FromAColor(80, OxyColors.White) };
            crossY.Points.Add(new DataPoint(-1, 0)); crossY.Points.Add(new DataPoint(1, 0));
            model.Series.Add(crossY);

            var scatter = new ScatterSeries
            {
                MarkerType = MarkerType.Circle,
                MarkerFill = OxyColors.Cyan,
                MarkerSize = 6
            };
            scatter.Points.Add(new ScatterPoint(idx.PolicyIndex, idx.CbRealIndex));
            model.Series.Add(scatter);

            QuadrantPlot.Model = model;
        }
    }
}
