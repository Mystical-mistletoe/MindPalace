using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System.Windows;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Долги и ДЗ»: список домашних заданий,
    /// фильтр «только долги», ручное добавление и отметка о сдаче
    /// </summary>
    public partial class HomeworkViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;

        /// <summary>
        /// название нового домашнего задания
        /// </summary>
        [ObservableProperty]
        private string _newHomeworkTitle = string.Empty;

        /// <summary>
        /// дата, когда выдано новое домашнее задание
        /// </summary>
        [ObservableProperty]
        private DateTime _newHomeworkAssignedDate = DateTime.Today;

        /// <summary>
        /// дата сдачи нового домашнего задания
        /// </summary>
        [ObservableProperty]
        private DateTime _newHomeworkDueDate = DateTime.Today.AddDays(7);

        /// <summary>
        /// предмет нового домашнего задания
        /// </summary>
        [ObservableProperty]
        private Subject? _newHomeworkSubject;

        /// <summary>
        /// признак фильтра «только долги» в списке домашних заданий
        /// </summary>
        [ObservableProperty]
        private bool _showOnlyDebts;

        /// <summary>
        /// создает модель домашних заданий и загружает данные из базы
        /// </summary>
        public HomeworkViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));

            LoadSubjects();
            LoadHomeworks();
        }

        public ObservableCollection<Homework> Homeworks { get; } = new();
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// домашние задания изменились
        /// </summary>
        public event Action? Changed;

        /// <summary>
        /// переносит срок сдачи, если он оказался раньше новой даты выдачи
        /// </summary>
        partial void OnNewHomeworkAssignedDateChanged(DateTime value)
        {
            if (_newHomeworkDueDate.Date < value.Date)
            {
                NewHomeworkDueDate = value.Date.AddDays(7);
            }
        }

        /// <summary>
        /// перезагружает список при включении или выключении фильтра долгов
        /// </summary>
        partial void OnShowOnlyDebtsChanged(bool value)
        {
            LoadHomeworks();
        }

        /// <summary>
        /// перезагружает список предметов для формы
        /// </summary>
        public void LoadSubjects()
        {
            ReplaceItems(Subjects, _database.GetSubjects());
        }

        /// <summary>
        /// перезагружает домашние задания с учетом фильтра
        /// </summary>
        public void LoadHomeworks()
        {
            ReplaceItems(Homeworks, _database.GetHomeworks(ShowOnlyDebts));
        }

        /// <summary>
        /// добавляет новую работу
        /// </summary>
        [RelayCommand]
        private void Add() => Run(() =>
        {
            if (NewHomeworkSubject is null)
            {
                SetStatus("Выберите предмет для задания");
                return;
            }

            if (string.IsNullOrWhiteSpace(NewHomeworkTitle))
            {
                SetStatus("Введите название задания");
                return;
            }

            var homework = _database.AddHomework(
                NewHomeworkTitle,
                NewHomeworkSubject.Id,
                NewHomeworkAssignedDate,
                NewHomeworkDueDate);

            NewHomeworkTitle = string.Empty;
            LoadHomeworks();
            Changed?.Invoke();
            SetStatus($"Задание «{homework.Title}» добавлено");
        });

        /// <summary>
        /// ставит или снимает отметку о сдаче
        /// </summary>
        [RelayCommand]
        private void ToggleSubmitted(Homework? homework) => Run(() =>
        {
            if (homework is null)
                return;

            var wasSubmitted = homework.IsSub;
            _database.ToggleHomeworkSubmitted(homework.Id);
            LoadHomeworks();
            Changed?.Invoke();
            SetStatus(wasSubmitted
                ? $"Задание «{homework.Title}» возвращено в долги"
                : $"Задание «{homework.Title}» отмечено сданным");
        });

        /// <summary>
        /// удаляет домашнее задание после подтверждения
        /// </summary>
        /// <param name="homework">домашнее задание</param>
        [RelayCommand]
        private void Delete(Homework? homework) => Run(() =>
        {
            if (homework is null)
                return;

            var answer = MessageBox.Show(
                $"Удалить работу «{homework.Title}»?",
                "Удаление работы",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                return;

            _database.DeleteHomework(homework.Id);
            LoadHomeworks();
            Changed?.Invoke();
            SetStatus("Задание удалено");
        });
    }
}
