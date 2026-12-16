
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Services;
using MindPalace.Views;
using System.Windows;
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
        /// <summary>
        /// Конструктор без параметров — нужен XAML и редактору для DataContext
        /// </summary>
        public MainViewModel() : this(CreateDatabase())
        {
        }
        /// <summary>
        /// Создает модель главного окна
        /// </summary>
        public MainViewModel(DatabaseService database)
        {
            _database = database;
        }
        /// <summary>
        /// Создает сервис базы и готовит ее для конструктора без параметров
        /// </summary>
        private static DatabaseService CreateDatabase()
        {
            var database = new DatabaseService();
            database.Init();
            return database;
        }

        [RelayCommand]
        private void OpenAbout()
        {
            LogService.Info("Открыто О программе");
            new AboutWindow().ShowDialog();
        }
        /// <summary>
        /// Закрывает приложение
        /// </summary>
        [RelayCommand]
        private void Exit()
        {
            LogService.Info("Выход через меню");
            //для закрытия 
            Application.Current.Shutdown();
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
