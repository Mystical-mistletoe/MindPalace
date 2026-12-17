
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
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

        [ObservableProperty]
        private string _statusText = "Работает";

        /// <summary>
        /// номер выбранной вкладки
        /// </summary>
        [ObservableProperty]
        private int _selectedTabIndex;

        /// <summary>
        /// модель вкладки расписание
        /// </summary>
        public ScheduleViewModel Schedule { get; }

        /// <summary>
        /// модель вкладки заполнить неделю
        /// </summary>
        public WeekViewModel Weeks { get; }

        /// <summary>
        /// модель вкладки заметки
        /// </summary>
        public NoteViewModel Notes { get; }
        /// <summary>
        /// модель вкладки задачи
        /// </summary>
        public TaskViewModel Tasks { get; }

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
            Tasks = new TaskViewModel(database);
            Bells = new BellViewModel(database);

            Schedule = new ScheduleViewModel(database);
            Weeks = new WeekViewModel(database);

            Notes.Changed += UpdateStatus;
            Tasks.Changed += UpdateStatus;
            Subjects.Changed += UpdateStatus;
            Bells.Changed += UpdateStatus;

            Bells.Changed += Schedule.Reload;
            Weeks.Changed += Schedule.Reload;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            StatusText = $"Предметов: {Subjects.Subjects.Count}, " +
                $"звонков: {Bells.Bells.Count}, " +
                $"заметок: {Notes.Notes.Count}, " +
                $"задач: {Tasks.Tasks.Count}";
        }
        [RelayCommand]
        private void ShowSchedule()
        {
            SelectedTabIndex = 0;
        }
        [RelayCommand]
        private void ShowWeeks()
        {
            SelectedTabIndex = 1;
        }

        [RelayCommand]
        private void ShowNotes()
        {
            SelectedTabIndex = 2;
        }

        [RelayCommand]
        private void ShowTasks()
        {
            SelectedTabIndex = 3;
        }

        [RelayCommand]
        private void ShowSubjects()
        {
            SelectedTabIndex = 4;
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
