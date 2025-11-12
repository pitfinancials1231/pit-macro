using System.Windows;
using System.Windows.Controls;

namespace pit_macro.Pages
{
    public partial class SupplyPage : Page
    {
        private readonly Frame _mainFrame;
        public SupplyPage(Frame mainFrame)
        {
            InitializeComponent();
            _mainFrame = mainFrame;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainFrame.Navigate(new HomePage(_mainFrame));
        }
    }
}
