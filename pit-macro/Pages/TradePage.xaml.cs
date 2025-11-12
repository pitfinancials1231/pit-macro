using System.Windows;
using System.Windows.Controls;

namespace pit_macro.Pages
{
    public partial class TradePage : Page
    {
        private readonly Frame _mainFrame;
        public TradePage(Frame mainFrame)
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
