using System.Windows;
using MindPalace.ViewModels;

namespace MindPalace
{
    /// <summary>
    /// главное окно приложения: меню, шапка с неделей и выбранным днем,
    /// семь вкладок и строка состояния
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// создает главное окно и подключает ViewModel
        /// </summary>
        /// <param name="viewModel">модель главного окна</param>
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}