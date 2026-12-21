using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Services;
using MindPalace.Views;
using System.Windows;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель главного окна: меню, вкладки, строка состояния и связь
    /// между отдельными моделями разделов
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _database;

        [ObservableProperty]
        private string _statusText = "Готово";

        [ObservableProperty]
        private string _statsText = string.Empty;

        /// <summary>
        /// номер выбранной вкладки
        /// </summary>
        [ObservableProperty]
        private int _selectedTabIndex;

        public MainViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));

            Schedule = new ScheduleViewModel(database);
            Weeks = new WeekViewModel(database, Schedule);
            Notes = new NoteViewModel(database, Schedule);
            Tasks = new TaskViewModel(database);
            Subjects = new SubjectViewModel(database);
            Bells = new BellViewModel(database);
            Homeworks = new HomeworkViewModel(database);

            Schedule.StatusChanged += SetStatus;
            Weeks.StatusChanged += SetStatus;
            Notes.StatusChanged += SetStatus;
            Tasks.StatusChanged += SetStatus;
            Subjects.StatusChanged += SetStatus;
            Bells.StatusChanged += SetStatus;
            Homeworks.StatusChanged += SetStatus;

            Schedule.PairsChanged += OnSchedulePairsChanged;
            Weeks.PairsChanged += OnWeekPairsChanged;
            Schedule.NotesChanged += OnScheduleNotesChanged;
            Schedule.OpenNoteRequested += OnOpenNoteRequested;
            Schedule.HomeworksChanged += OnScheduleHomeworksChanged;

            Notes.Changed += OnNotesChanged;
            Notes.OpenNotesRequested += () => SelectedTabIndex = 2;

            Subjects.SubjectsChanged += OnSubjectsChanged;
            Bells.Changed += OnBellsChanged;
            Homeworks.Changed += OnHomeworksChanged;
            Tasks.Changed += UpdateStatus;

            UpdateStatus();
        }

        /// <summary>
        /// создает модель главного окна с базой данных по умолчанию
        /// </summary>
        public MainViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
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

        public SubjectViewModel Subjects { get; }

        public BellViewModel Bells { get; }
        /// <summary>
        /// модель вкладки долги и ДЗ
        /// </summary>
        public HomeworkViewModel Homeworks { get; }

        private void SetStatus(string message) => StatusText = message;

        private void UpdateStatus()
        {
            StatsText = $"Заметок: {Notes.ActiveNoteCount} * Задач: {_database.CountTasks()} * Долгов: {_database.CountDebts()}";
        }

        /// <summary>
        /// обновляет сетку недели и зависимые разделы после изменения пар
        /// </summary>
        private void OnSchedulePairsChanged()
        {
            Weeks.ReloadGrid();
            Subjects.ReloadStats();
            Notes.ReloadPairOptions();
            Homeworks.LoadHomeworks();
            UpdateStatus();
        }

        /// <summary>
        /// обновляет зависимые разделы после изменения пары через сетку недели
        /// </summary>
        private void OnWeekPairsChanged()
        {
            Subjects.ReloadStats();
            Notes.ReloadPairOptions();
            Homeworks.LoadHomeworks();
            UpdateStatus();
        }

        /// <summary>
        /// обновляет заметки и счетчики после действий с заметками пары
        /// </summary>
        private void OnScheduleNotesChanged()
        {
            Notes.LoadNotes(Notes.SelectedNote?.Id);
            UpdateStatus();
        }

        private void OnOpenNoteRequested(int noteId)
        {
            Notes.OpenNote(noteId);
            SelectedTabIndex = 2;
        }

        /// <summary>
        /// обновляет домашние задания после добавления из расписания
        /// </summary>
        private void OnScheduleHomeworksChanged()
        {
            Homeworks.LoadHomeworks();
            UpdateStatus();
        }

        /// <summary>
        /// обновляет расписание и счетчики после изменения заметок
        /// </summary>
        private void OnNotesChanged()
        {
            Schedule.Reload();
            UpdateStatus();
        }

        /// <summary>
        /// обновляет списки предметов во всех разделах
        /// </summary>
        private void OnSubjectsChanged()
        {
            Schedule.LoadSubjects();
            Weeks.LoadSubjects();
            Notes.LoadSubjects();
            Tasks.LoadSubjects();
            Homeworks.LoadSubjects();
            Notes.ReloadPairOptions();
        }

        /// <summary>
        /// обновляет расписание и сетку недели после изменения звонков
        /// </summary>
        private void OnBellsChanged()
        {
            Schedule.Reload();
            Weeks.ReloadGrid();
        }

        /// <summary>
        /// обновляет расписание и счетчики после изменения домашних заданий
        /// </summary>
        private void OnHomeworksChanged()
        {
            Schedule.Reload();
            UpdateStatus();
        }


        [RelayCommand]
        private void ShowSchedule() => SelectedTabIndex = 0;

        [RelayCommand]
        private void ShowWeeks() => SelectedTabIndex = 1;

        [RelayCommand]
        private void ShowNotes() => SelectedTabIndex = 2;

        [RelayCommand]
        private void ShowTasks() => SelectedTabIndex = 3;

        [RelayCommand]
        private void ShowSubjects() => SelectedTabIndex = 4;

        [RelayCommand]
        private void ShowBells() => SelectedTabIndex = 5;

        [RelayCommand]
        private void ShowHomeworks() => SelectedTabIndex = 6;

        /// <summary>
        /// открывает окно «О программе»
        /// </summary>
        [RelayCommand]
        private void OpenAbout()
        {
            LogService.Info("Открыто окно «О программе»");
            ShowDialog(new AboutWindow());
        }

        /// <summary>
        /// открывает окно справки с описанием вкладок
        /// </summary>
        [RelayCommand]
        private void OpenHelp()
        {
            LogService.Info("Открыто окно справки");
            ShowDialog(new HelpWindow());
        }

        /// <summary>
        /// показывает модальное окно с владельцем — главным окном
        /// </summary>
        private static void ShowDialog(Window window)
        {
            if (Application.Current?.MainWindow is Window owner && owner.IsLoaded)
                window.Owner = owner;

            window.ShowDialog();
        }
        [RelayCommand]
        private void Exit()
        {
            LogService.Info("Выход через меню");
            Application.Current?.Shutdown();
        }
    }
}
