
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
        /// номер выбранной вкладки
        /// </summary>
        [ObservableProperty]
        private int _selectedTabIndex;

        /// <summary>
        /// модель вкладки заметки
        /// </summary>
        public NoteViewModel Notes { get; }

        /// <summary>
        /// модель вкладки предметы
        /// </summary>
        public SubjectViewModel Subjects { get; }

        /// <summary>
        /// модель вкладки звонки
        /// </summary>
        public BellViewModel Bells { get; }

        /// <summary>
        /// Конструктор без параметров — нужен XAML и редактору для DataContext
        /// перенесен в сервис
        /// </summary>
        public MainViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        /// <summary>
        /// Создает модель главного окна
        /// </summary>
        public MainViewModel(DatabaseService database)
        {
            Notes = new NoteViewModel(database);
            Subjects = new SubjectViewModel(database);
            Bells = new BellViewModel(database);
            Notes.Changed += UpdateStatus;
            Subjects.Changed += UpdateStatus;
            Bells.Changed += UpdateStatus;
            UpdateStatus();
        }
        ///// <summary>
        ///// Создает сервис базы и готовит ее для конструктора без параметров
        ///// </summary>
        //private static DatabaseService CreateDatabase()
        //{
        //    var database = new DatabaseService();
        //    database.Init();
        //    return database;
        //}

        private void UpdateStatus()
        {
            StatusText = $"База готова. Предметов: {Subjects.Subjects.Count}, звонков: {Bells.Bells.Count}, заметок: {Notes.Notes.Count}";
        }

        [RelayCommand]
        private void ShowSubjects()
        {
            SelectedTabIndex = 4;
        }

        [RelayCommand]
        private void ShowNotes()
        {
            SelectedTabIndex = 2;
        }

        [RelayCommand]
        private void ShowBells()
        {
            SelectedTabIndex = 5;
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
