
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Services;
using MindPalace.Views;
using System.Windows.Input;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// главное окно: меню, вкладки
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        [ObservableProperty]
        private string _statusText = "Работает";
        public MainViewModel(DatabaseService database)
        {
            _database = database;
        }

        [RelayCommand]
        private void OpenAbout()
        {
            LogService.Info("Открыто О программе");
            new AboutWindow().ShowDialog();
        }
        [RelayCommand]
        private void Exit()
        {
            LogService.Info("Выход через меню");

        }


        //public string StatusText
        //{
        //    get => _statusText;
        //    set => SetProperty(ref _statusText, value);
        //}
        //public ICommand ExitCommand { get; }
        //public ICommand OpenAboutCommand { get; }
    }
}
