using System.Windows;
using XRechnung.ViewModels;

namespace XRechnung
{
    /// Interaction logic for MainWindow.xaml
    public partial class MainWindow : Window
    {
        private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext;

        public MainWindow(MainWindowViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        }
        private async void BrowseButton_Click(Object sender, RoutedEventArgs e)
        {
            await ViewModel.SelectFileAsync();
        }
        private async void ValidateButton_Click(Object sender, RoutedEventArgs e)
        {
            if (ViewModel.CanValidate)
                await ViewModel.ValidateAsync();
        }
        private  void ClearButton_Click(Object sender, RoutedEventArgs e)
        {
            ViewModel.Clear();
        }
    }
}
