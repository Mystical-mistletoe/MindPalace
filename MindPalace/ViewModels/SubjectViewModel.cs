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
using System.Xml.Linq;

namespace MindPalace.ViewModels
{
    public partial class SubjectViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        public ObservableCollection<Subject> Subjects { get; } = new();
        public List<ExamTypeChoice> ExamTypes { get; }

        [ObservableProperty]
        private Subject? _selectedSubject;
        [ObservableProperty]
        private string _name = string.Empty;
        [ObservableProperty]
        private string _teacher = string.Empty;
        [ObservableProperty]
        private ExamType _examType = ExamType.None;
        [ObservableProperty]
        private string _message = string.Empty;

        // событие список предметов изменился
        public event Action? Changed;
        /// <summary>
        /// Конструктор без параметров — нужен XAML и редактору для DataContext.
        /// </summary>
        public SubjectViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        /// <summary>
        /// создает модель вкладки и загружает предметы из бд
        /// </summary>
        /// <param name="database"></param>
        public SubjectViewModel(DatabaseService database)
        {
            _database = database;
            ExamTypes = Enum.GetValues<ExamType>()
                .Select(type => new ExamTypeChoice
                {
                    Value = type,
                    Text = ExamTypeNames.Get(type)
                })
                .ToList();
            LoadSubjects();
        }
        /// <summary>
        /// загружает предметы из бд в таблицу
        /// </summary>
        private void LoadSubjects()
        {
            Subjects.Clear();
            foreach (var subject in _database.GetSubjects())
                Subjects.Add(subject);
            Changed?.Invoke();
        }
        /// <summary>
        /// заполнение полей ввода при выборе предмета в таблице
        /// </summary>
        /// <param name="value"></param>
        partial void OnSelectedSubjectChanged(Subject? value)
        {
            if (value == null)
                return;
            Name = value.Name;
            Teacher = value.Teacher;
            ExamType = value.ExamType;
            Message = string.Empty;

        }
        /// <summary>
        /// новый предмет
        /// </summary>
        [RelayCommand]
        private void Add()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                Message = "Введите название предмета";
                return;
            }

            _database.AddSubject(Name, Teacher, ExamType);
            LoadSubjects();
            Clear();
            Message = "Предмет добавлен";
        }
        /// <summary>
        /// сохранение изменений предмета
        /// </summary>
        [RelayCommand]
        private void Save() 
        {
            if (SelectedSubject is null)
            {
                Message = "Выберите предмет в таблице";
                return;
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                Message = "Введите название предмета";
                return;
            }

            int id = SelectedSubject.Id;

            _database.UpdateSubject(id, Name, Teacher, ExamType);
            LoadSubjects();

            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == id);
            Message = "Изменения сохранены";
        }

        /// <summary>
        /// удаление предмета
        /// </summary>
        [RelayCommand]
        private void Delete()
        {
            if (SelectedSubject is null)
            {
                Message = "Выберите предмет в таблице";
                return;
            }

            _database.DeleteSubject(SelectedSubject.Id);
            LoadSubjects();
            Clear();
            Message = "Предмет удален";
        }
        /// <summary>
        /// очистка полей ввода
        /// </summary>
        [RelayCommand]
        private void Clear()
        {
            SelectedSubject = null;
            Name = string.Empty;
            Teacher = string.Empty;
            ExamType = ExamType.None;
            Message = string.Empty;
        }

        
    }

    /// <summary>
    /// для выбора типа экзамена
    /// </summary>
    public class ExamTypeChoice
    {
        public ExamType Value { get; set; } // что сохраняем в базу
        public string Text { get; set; } = string.Empty; // что видит пользователь
    }
}
