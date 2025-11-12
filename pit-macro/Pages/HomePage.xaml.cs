// FILE: Pages/HomePage.xaml.cs
using System.Windows;
using System.Windows.Controls;

namespace pit_macro.Pages
{
    public partial class HomePage : Page
    {
        private readonly Frame _mainFrame;

        // NEW: single-arg ctor (current pattern)
        public HomePage(Frame mainFrame)
        {
            InitializeComponent();
            _mainFrame = mainFrame;
            HookWarmProgress();
        }

        // NEW: backward-compat ctor so MainWindow(MainFrame, MainLogoRef) compiles
        public HomePage(Frame mainFrame, Image _/*mainLogoRef*/) : this(mainFrame)
        {
            // We don't need the logo reference here; kept only to satisfy the old call site.
        }

        private void HookWarmProgress()
        {
            // Show/hide the warm strip as startup prefetch progresses
            AppState.WarmProgress += OnWarmProgress;
            Unloaded += (_, __) => AppState.WarmProgress -= OnWarmProgress;
        }

        private void OnWarmProgress(int completed, int total, string? lastIso2)
        {
            if (WarmPanel == null || WarmBar == null || WarmText == null) return;

            WarmPanel.Visibility = Visibility.Visible;
            WarmBar.Value = total > 0 ? (completed * 100.0 / total) : 0;
            WarmText.Text = total > 0
                ? $"{completed}/{total}" + (string.IsNullOrWhiteSpace(lastIso2) ? "" : $" • {lastIso2}")
                : "Preparing…";

            if (total > 0 && completed >= total)
                WarmPanel.Visibility = Visibility.Collapsed;
        }

        // ====== Button handlers ======
        private void CountryButton_Click(object sender, RoutedEventArgs e)
            => _mainFrame.Navigate(new CountrySelectionPage(_mainFrame));

        private void SupplyChain_Click(object sender, RoutedEventArgs e)
            => _mainFrame.Navigate(new SupplyPage(_mainFrame));

        private void TradeButton_Click(object sender, RoutedEventArgs e)
            => _mainFrame.Navigate(new TradePage(_mainFrame));
    }
}
