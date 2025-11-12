using System.Windows;
using pit_macro.Pages;

namespace pit_macro
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Load the home page into the frame, keeping the logo reference
            MainFrame.Navigate(new HomePage(MainFrame, MainLogoRef));
        }
    }
}
