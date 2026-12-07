using MindPalace.Commands;
using System.Windows.Input;
using MindPalace.Services;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// главное окно: меню, вкладки
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        private string _statusText = "Работает";
        public MainViewModel()
        {
            ExitCommand = new RelayCommand(Exit);
        }

        private void Exit()
        {
            LogService.Info("Выход через меню");
        }

        /// <summary>
        /// текст в строке состояния
        /// </summary>
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }
        public ICommand ExitCommand { get; }
    }
}
