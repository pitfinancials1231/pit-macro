using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace pit_macro.Pages
{
    public partial class CountrySelectionPage : Page
    {
        private readonly Frame _mainFrame;

        public CountrySelectionPage(Frame mainFrame)
        {
            InitializeComponent();
            _mainFrame = mainFrame;
            LoadCountries();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainFrame.Navigate(new HomePage(_mainFrame));
        }

        private void LoadCountries()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string path = File.Exists(Path.Combine(baseDir, "Assets", "config.json"))
                              ? Path.Combine(baseDir, "Assets", "config.json")
                              : Path.Combine(baseDir, "config.json");

                var json = File.ReadAllText(path);
                var cfg = JsonSerializer.Deserialize<ConfigRoot>(json);

                if (cfg?.Countries == null || cfg.Countries.Count == 0)
                {
                    MessageBox.Show("No countries found in config.json",
                                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                CountryDirectory.Children.Clear();

                foreach (var c in cfg.Countries)
                {
                    var btn = new Button
                    {
                        Content = c.Name ?? "Unknown",
                        Tag = c.Code ?? "NA",
                        Width = 220,
                        Height = 48,
                        Margin = new Thickness(10),
                        FontSize = 16,
                        Background = (Brush)new BrushConverter().ConvertFromString("#1A1A1A"),
                        Foreground = (Brush)new BrushConverter().ConvertFromString("#E6E6E6"),
                        BorderBrush = (Brush)new BrushConverter().ConvertFromString("#2C2C2C"),
                        BorderThickness = new Thickness(1),
                        Cursor = System.Windows.Input.Cursors.Hand
                    };

                    btn.Click += (_, __) =>
                    {
                        string code = c.Code ?? "NA";
                        string name = c.Name ?? "Unknown";
                        _mainFrame.Navigate(new DashboardPage(_mainFrame, code, name));
                    };

                    CountryDirectory.Children.Add(btn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load countries: " + ex.Message,
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // JSON models
        public class ConfigRoot
        {
            public List<CountryEntry> Countries { get; set; } = new();
        }
        public class CountryEntry
        {
            public string? Name { get; set; }
            public string? Code { get; set; }
        }
    }
}
