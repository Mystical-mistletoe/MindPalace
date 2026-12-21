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
    public partial class TaskViewModel : ObservableObject
    {
        private readonly DatabaseService _database;

        public ObservableCollection<TaskRow> Tasks { get; } = new();
        public ObservableCollection<Subject> Subjects { get; } = new();
        [ObservableProperty]
        private TaskRow? _selectedTask;
        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private DateTime? _deadline = DateTime.Today.AddDays(7);

        [ObservableProperty]
        private Subject? _selectedSubject;
        [ObservableProperty]
        private string _message = string.Empty;
        public event Action? Changed;
        public TaskViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        public TaskViewModel(DatabaseService database)
        {
            _database = database;
            LoadSubjects();
            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == 0);
            LoadTasks();
        }

        /// <summary>
        /// щагружает списко предметов
        /// </summary>
        private void LoadSubjects()
        {
            Subjects.Clear();
            Subjects.Add(new Subject { Id = 0, Name = "Без предмета" });
            foreach (var subject in _database.GetSubjects())
                Subjects.Add(subject);
        }

        /// <summary>
        /// загружает дерево задач из базы
        /// </summary>
        private void LoadTasks()
        {
            SelectedTask = null;
            Tasks.Clear();
            foreach (var root in _database.GetTaskTree())
                AddRows(root, 0);
            Changed?.Invoke();
        }
        /// <summary>
        /// эдемент и его потомки 
        /// </summary>
        /// <param name="task"></param>
        /// <param name="level"></param>
        private void AddRows(TaskComponent task, int level)
        {
            string indent = new string(' ', level * 4);
            Tasks.Add(new TaskRow(task, indent + task.Title, BuildInfo(task)));
            foreach (var child in task.Children)
                AddRows(child, level + 1);
        }

        /// <summary>
        /// текст о сроке, предмете и проценте выполнения
        /// </summary>

        private string BuildInfo(TaskComponent task)
        {
            int percent = (int)Math.Round(task.CompletionPercentage);
            if (task is TaskItem item)
            {
                int subjectId = item.SubjectId ?? 0;
                string subjectName = Subjects.FirstOrDefault(subject => subject.Id == subjectId)?.Name ?? "Без предмета";
                return $"Срок: {item.Deadline:dd.MM.yyyy}, {subjectName}, выполнено: {percent}%";
            }
            return $"Подзадача, выполнено: {percent}%";
        }

        /// <summary>
        /// заполняет поля ввода при выборе строки в таблице
        /// </summary>
        /// <param name="value">Выбранная строка.</param>
        partial void OnSelectedTaskChanged(TaskRow? value)
        {
            if (value == null)
                return;
            Title = value.Task.Title;
            Message = string.Empty;
            if (value.Task is TaskItem item)
            {
                Deadline = item.Deadline;
                int subjectId = item.SubjectId ?? 0;
                SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == subjectId);
            }
            else
            {
                Deadline = null;
                SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == 0);
            }
        }

        private void SelectById(int id)
        {
            SelectedTask = Tasks.FirstOrDefault(row => row.Task.Id == id);
        }

        /// <summary>
        /// добавление новой корневой задачи
        /// </summary>
        [RelayCommand]
        private void Add()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите название задачи";
                return;
            }

            if (Deadline is null)
            {
                Message = "Выберите срок выполнения";
                return;
            }

            int? subjectId = null;

            if (SelectedSubject != null && SelectedSubject.Id > 0)
                subjectId = SelectedSubject.Id;
            int id = _database.AddTask(Title, Deadline.Value, subjectId);
            LoadTasks();
            SelectById(id);
            Message = "Задача добавлена";
        }

        /// <summary>
        /// Добавление подзадачи
        /// </summary>
        [RelayCommand]
        private void AddSubtask()
        {
            if (SelectedTask == null)
            {
                Message = "Выберите задачу, к которой добавить подзадачу";
                return;
            }

            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите название подзадачи";
                return;
            }
            int parentId = SelectedTask.Task.Id;
            int id = _database.AddSubtask(parentId, Title.Trim());

            LoadTasks();
            SelectById(id);
            Message = "Подзадача добавлена";
        }

        [RelayCommand]
        private void Save()
        {
            if (SelectedTask is null)
            {
                Message = "Выберите задачу в таблице";
                return;
            }

            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите название задачи";
                return;
            }

            if (SelectedTask.Task is TaskItem && Deadline is null)
            {
                Message = "Выберите срок выполнения";
                return;
            }
            int id = SelectedTask.Task.Id;
            DateTime deadline = Deadline ?? DateTime.Today;
            _database.UpdateTask(id, Title.Trim(), deadline);
            LoadTasks();
            SelectById(id);
            Message = "Изменения сохранены";
        }

        /// <summary>
        /// переключает отметку выполнено у выбранного эдемента
        /// </summary>
        [RelayCommand]
        private void Toggle()
        {
            if (SelectedTask is null)
            {
                Message = "Выберите задачу в таблице";
                return;
            }
            int id = SelectedTask.Task.Id;

            _database.ToggleTask(id);
            LoadTasks();
            SelectById(id);
            Message = "Отметка изменена";
        }

        /// <summary>
        /// удаляет выбранную задачу вместе с подзадачами
        /// </summary>
        [RelayCommand]
        private void Delete()
        {
            if (SelectedTask is null)
            {
                SetStatus("Выберите задачу в дереве.");
                return;
            }

            _database.DeleteTask(SelectedTask.Task.Id);
            LoadTasks();
            Clear();
            Message = "Задача удалена";
        }

        [RelayCommand]
        private void Clear()
        {
            SelectedTask = null;
            Title = string.Empty;
            Deadline = DateTime.Today.AddDays(7);
            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == 0);
            Message = string.Empty;
        }
    }
}
