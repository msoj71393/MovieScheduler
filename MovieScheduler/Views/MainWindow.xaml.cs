using MovieScheduler.ViewModels;
using System.Windows;

namespace MovieScheduler.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}