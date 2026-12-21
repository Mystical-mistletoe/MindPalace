using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Предметы»: список предметов, количество проведенных
    /// и оставшихся пар, тип итогового испытания и общее количество часов
    /// </summary>
    public partial class SubjectViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;

        [ObservableProperty]
        private string _newSubjectName = string.Empty;

        [ObservableProperty]
        private SubjectStatRow? _selectedSubjectStat;

        /// <summary>
        /// тип испытания для выбранного предмета
        /// </summary>
        [ObservableProperty]
        private ExamTypeOption? _selectedExamType;

        [ObservableProperty]
        private string _totalHoursText = string.Empty;

        /// <summary>
        /// создает модель предметов и загружает данные из базы
        /// </summary>
        public SubjectViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));

            ExamTypes = Enum.GetValues<ExamType>()
                .Select(value => new ExamTypeOption { Value = value, Name = ExamTypeNames.Get(value) })
                .ToList();

            LoadSubjects();
            ReloadStats();
        }

        /// <summary>
        /// предметы для выпадающих списков и таблиц
        /// </summary>
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// строки таблицы предметов с количеством пар
        /// </summary>
        public ObservableCollection<SubjectStatRow> SubjectStats { get; } = new();

        /// <summary>
        /// типы итогового испытания
        /// </summary>
        public List<ExamTypeOption> ExamTypes { get; }

        /// <summary>
        /// событие: список предметов изменился
        /// </summary>
        public event Action? SubjectsChanged;

        /// <summary>
        /// подставляет в форму тип испытания и часы выбранного предмета
        /// </summary>
        partial void OnSelectedSubjectStatChanged(SubjectStatRow? value)
        {
            if (value is null)
                return;

            SelectedExamType = ExamTypes.FirstOrDefault(option => option.Value == value.Subject.ExamType);
            TotalHoursText = value.Subject.TotalHours > 0
                ? value.Subject.TotalHours.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
        }
        public void LoadSubjects()
        {
            ReplaceItems(Subjects, _database.GetSubjects());
        }
        public void ReloadStats()
        {
            var items = _database.GetAllScheduleItems();
            var today = DateTime.Today;

            SubjectStats.Clear();
            foreach (var subject in Subjects)
            {
                var subjectItems = items
                    .Where(item => item.SubjectId == subject.Id)
                    .ToList();

                var held = subjectItems.Count(item => item.GetDate().Date <= today);

                SubjectStats.Add(new SubjectStatRow
                {
                    Subject = subject,
                    TotalPairs = subjectItems.Count,
                    HeldPairs = held
                });
            }

            SelectedSubjectStat = null;
        }

        /// <summary>
        /// добавляет предмет по названию из поля ввода
        /// </summary>
        [RelayCommand]
        private void Add() => Run(() =>
        {
            var subject = _database.AddSubject(NewSubjectName);
            NewSubjectName = string.Empty;
            LoadSubjects();
            ReloadStats();
            SubjectsChanged?.Invoke();
            SetStatus($"Предмет «{subject.Name}» добавлен");
        });

        /// <summary>
        /// сохраняет тип испытания и общее количество часов выбранного предмета
        /// </summary>
        [RelayCommand]
        private void Save() => Run(() =>
        {
            if (SelectedSubjectStat is null || SelectedExamType is null)
            {
                SetStatus("Выберите предмет в таблице");
                return;
            }

            var subjectId = SelectedSubjectStat.Subject.Id;
            _database.UpdateSubject(subjectId, SelectedExamType.Value, ParseTotalHours(TotalHoursText));
            LoadSubjects();
            ReloadStats();
            SubjectsChanged?.Invoke();
            SetStatus("Данные предмета сохранены");
        });

        /// <summary>
        /// разбирает общее количество часов из поля ввода
        /// пустая строка означает 0
        /// </summary>
        private static int ParseTotalHours(string? text)
        {
            var hoursText = (text ?? string.Empty).Trim();
            if (hoursText.Length == 0)
            {
                return 0;
            }

            if (!int.TryParse(hoursText, out var hours) || hours < 0 || hours > 10000)
                throw new ArgumentException("Количество часов должно быть целым числом от 0 до 10000");
            return hours;
        }
    }
}
