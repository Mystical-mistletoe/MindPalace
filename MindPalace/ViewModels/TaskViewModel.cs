using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Задачи»: дерево задач и подзадач, добавление,
    /// переключение выполнения и удаление
    /// </summary>
    public partial class TaskViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;
        [ObservableProperty]
        private string _newTaskTitle = string.Empty;
        [ObservableProperty]
        private DateTime _newTaskDeadline = DateTime.Today.AddDays(7);
       [ObservableProperty]
        private Subject? _newTaskSubject;

        /// <summary>
        /// выбранная задача или подзадача в дереве
        /// </summary>
        [ObservableProperty]
        private TaskComponent? _selectedTask;

        /// <summary>
        /// создает модель задач и загружает данные из базы
        /// </summary>
        public TaskViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));

            LoadSubjects();
            LoadTasks();
        }

        /// <summary>
        /// корневые задачи с вложенными подзадачами
        /// </summary>
        public ObservableCollection<TaskComponent> Tasks { get; } = new();

        /// <summary>
        /// предметы для новой задачи
        /// </summary>
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// событие: задачи изменились
        /// </summary>
        public event Action? Changed;

        /// <summary>
        /// перезагружает список предметов для формы
        /// </summary>
        public void LoadSubjects()
        {
            ReplaceItems(Subjects, _database.GetSubjects());
        }

        /// <summary>
        /// перезагружает дерево задач
        /// </summary>
        public void LoadTasks()
        {
            ReplaceItems(Tasks, _database.GetTaskTree());
            SelectedTask = null;
        }

        /// <summary>
        /// добавляет корневую задачу
        /// </summary>
        [RelayCommand]
        private void Add() => Run(() =>
        {
            var task = _database.AddTask(NewTaskTitle, NewTaskSubject?.Id, NewTaskDeadline);
            NewTaskTitle = string.Empty;
            LoadTasks();
            Changed?.Invoke();
            SetStatus($"Задача «{task.Title}» добавлена");
        });

        /// <summary>
        /// добавляет подзадачу к выбранной задаче
        /// </summary>
        [RelayCommand]
        private void AddSubtask() => Run(() =>
        {
            if (SelectedTask is null)
            {
                SetStatus("Выберите задачу в дереве");
                return;
            }

            _database.AddSubtask(SelectedTask.Id, NewTaskTitle);
            NewTaskTitle = string.Empty;
            LoadTasks();
            Changed?.Invoke();
            SetStatus("Подзадача добавлена");
        });

        /// <summary>
        /// меняет признак выполнения задачи и всех вложенных подзадач
        /// </summary>
        [RelayCommand]
        private void Toggle(TaskComponent? task) => Run(() =>
        {
            if (task is null)
            {
                return;
            }

            _database.ToggleTask(task.Id);
            LoadTasks();
            Changed?.Invoke();
        });

        /// <summary>
        /// удаляет выбранную задачу вместе с подзадачами
        /// </summary>
        [RelayCommand]
        private void Delete() => Run(() =>
        {
            if (SelectedTask is null)
            {

                SetStatus("Выберите задачу в дереве");
                return;
            }

            _database.DeleteTask(SelectedTask.Id);
            LoadTasks();
            Changed?.Invoke();
            SetStatus("Задача удалена");
        });
    }
}
