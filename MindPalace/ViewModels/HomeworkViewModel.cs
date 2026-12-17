using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// вкладка с долги и дз
    /// </summary>
    public partial class HomeworkViewModel : ObservableObject
    {
        private readonly DatabaseService _database;

        /// <summary>
        /// список домашних заданий для таблицы
        /// </summary>
        public ObservableCollection<Homework> Homeworks { get; } = new();

        /// <summary>
        /// список предметов для выбора
        /// </summary>
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// выбранная работа в таблице
        /// </summary>
        [ObservableProperty]
        private Homework? _selectedHomework;

        /// <summary>
        /// название работы
        /// </summary>
        [ObservableProperty]
        private string _title = string.Empty;

        /// <summary>
        /// выбранный предмет
        /// </summary>
        [ObservableProperty]
        private Subject? _selectedSubject;

        /// <summary>
        /// дата выдачи
        /// </summary>
        [ObservableProperty]
        private DateTime? _startDate = DateTime.Today;

        /// <summary>
        /// срок сдачи
        /// </summary>
        [ObservableProperty]
        private DateTime? _putDate = DateTime.Today.AddDays(7);

        /// <summary>
        /// результат операции
        /// </summary>
        [ObservableProperty]
        private string _message = string.Empty;

        // <summary>
        /// событие: список работ изменился
        /// </summary>
        public event Action? Changed;

        public HomeworkViewModel() : this(DatabaseService.CreateInitialized())
        {
        }

        /// <summary>
        /// создает модель вкладки и загружает данные из бд
        /// </summary>
        public HomeworkViewModel(DatabaseService database)
        {
            _database = database;
            LoadSubjects();
            SelectedSubject = Subjects.FirstOrDefault();
            LoadHomeworks();
        }

        /// <summary>
        /// загружает предметы из бд
        /// </summary>
        private void LoadSubjects()
        {
            Subjects.Clear();
            foreach (var subject in _database.GetSubjects())
                Subjects.Add(subject);
        }

        /// <summary>
        /// загружает дз из бд
        /// </summary>
        private void LoadHomeworks()
        {
            SelectedHomework = null;
            Homeworks.Clear();
            foreach (var homework in _database.GetHomeworks())
                Homeworks.Add(homework);

            Changed?.Invoke();
        }

        /// <summary>
        /// заполняет поля при выборе работы в таблице
        /// </summary>
        partial void OnSelectedHomeworkChanged(Homework? value)
        {
            if (value == null)
                return;
            Title = value.Title;
            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == value.SubjectId);
            StartDate = value.StartDate;
            PutDate = value.PutDate;
            Message = string.Empty;
        }


        /// <summary>
        /// проверяет поля формы
        /// </summary>
        private bool CheckFields(out int subjectId, out DateTime startDate, out DateTime putDate)
        {
            subjectId = 0;
            startDate = DateTime.Today;
            putDate = DateTime.Today;
            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите название работы";
                return false;
            }
            if (SelectedSubject == null)
            {
                Message = "Выберите предмет";
                return false;
            }
            if (StartDate == null)
            {
                Message = "Укажите дату выдачи";
                return false;
            }
            if (PutDate == null)
            {
                Message = "Укажите срок сдачи";
                return false;
            }
            if (PutDate.Value.Date < StartDate.Value.Date)
            {
                Message = "Срок сдачи не может быть раньше даты выдачи";
                return false;
            }
            subjectId = SelectedSubject.Id;
            startDate = StartDate.Value.Date;
            putDate = PutDate.Value.Date;
            return true;
        }
        private void SelectById(int id)
        {
            SelectedHomework = Homeworks.FirstOrDefault(item => item.Id == id);
        }

        /// <summary>
        /// добавляет новую работу
        /// </summary>
        [RelayCommand]
        private void Add()
        {
            if (!CheckFields(out int subjectId, out DateTime startDate, out DateTime putDate))
                return;
            int id = _database.AddHomework(Title.Trim(), subjectId, startDate, putDate);
            LoadHomeworks();
            SelectById(id);
            Message = "Работа добавлена";
        }

        /// <summary>
        /// сохраняет изменения выбранной работы
        /// </summary>
        [RelayCommand]
        private void Save()
        {
            if (SelectedHomework == null)
            {
                Message = "Выберите работу в таблице";
                return;
            }
            if (!CheckFields(out int subjectId, out DateTime startDate, out DateTime putDate))
                return;
            int id = SelectedHomework.Id;
            _database.UpdateHomework(id, Title.Trim(), subjectId, startDate, putDate);
            LoadHomeworks();
            SelectById(id);
            Message = "Изменения сохранены";
        }


        /// <summary>
        /// ставит или снимает отметку о сдаче
        /// </summary>
        [RelayCommand]
        private void ToggleSubmitted()
        {
            if (SelectedHomework == null)
            {
                Message = "Выберите работу в таблице";
                return;
            }
            int id = SelectedHomework.Id;
            _database.ToggleHomeworkSubmitted(id);
            LoadHomeworks();
            SelectById(id);
            Message = "Отметка изменена";
        }

        /// <summary>
        /// удаляет выбранную работу
        /// </summary>
        [RelayCommand]
        private void Delete()
        {
            if (SelectedHomework == null)
            {
                Message = "Выберите работу в таблице";
                return;
            }
            _database.DeleteHomework(SelectedHomework.Id);
            LoadHomeworks();
            Clear();
            Message = "Работа удалена";
        }

        [RelayCommand]
        private void Clear()
        {
            SelectedHomework = null;
            Title = string.Empty;
            SelectedSubject = Subjects.FirstOrDefault();
            StartDate = DateTime.Today;
            PutDate = DateTime.Today.AddDays(7);
            Message = string.Empty;
        }
    }
}
