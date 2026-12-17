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
    public partial class ScheduleViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        public ObservableCollection<Week> Weeks { get; } = new();
        /// <summary>
        /// строки таблицы расписания выбранной недели
        /// </summary>
        public ObservableCollection<ScheduleRow> Rows { get; } = new();
        [ObservableProperty]
        private Week? _selectedWeek;

        /// <summary>
        /// событие: список недель изменился (неделя добавлена)
        /// </summary>
        public event Action? WeeksChanged;
        public ScheduleViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        public ScheduleViewModel(DatabaseService database)
        {
            _database = database;
            Reload();
        }

        /// <summary>
        /// загружает недели и расписание выбранной недели заново
        /// </summary>
        public void Reload()
        {
            Reload(SelectedWeek?.Id);
        }

        /// <summary>
        /// загружает недели и выбирает неделю с указанным id
        /// </summary>
        public void Reload(int? selectId)
        {
            int? selectedId = SelectedWeek?.Id;
            SelectedWeek = null;
            Weeks.Clear();
            foreach (var week in _database.GetWeeks())
                Weeks.Add(week);
            Week? weekToSelect = Weeks.FirstOrDefault(week => week.Id == selectedId);
            if (weekToSelect == null)
                weekToSelect = Weeks.FirstOrDefault();
            if (weekToSelect == null)
            {
                Rows.Clear();
                return;
            }
            SelectedWeek = weekToSelect;
        }

        /// <summary>
        /// загружает строки расписания при смене недели
        /// </summary>
        partial void OnSelectedWeekChanged(Week? value)
        {
            Rows.Clear();

            if (value == null)
                return;
            var bells = _database.GetBells();
            foreach (var item in _database.GetScheduleItems(value.Id))
                Rows.Add(ScheduleRow.Create(item, value, bells));
        }

        /// <summary>
        /// выбирает предыдущую неделю
        /// </summary>
        [RelayCommand]
        private void PreviousWeek()
        {
            if (SelectedWeek == null)
                return;
            int index = Weeks.IndexOf(SelectedWeek);
            if (index > 0)
                SelectedWeek = Weeks[index - 1];
        }

        /// <summary>
        /// выбирает следующую неделю
        /// </summary>
        [RelayCommand]
        private void NextWeek()
        {
            if (SelectedWeek == null)
                return;
            int index = Weeks.IndexOf(SelectedWeek);
            if (index >= 0 && index < Weeks.Count - 1)
                SelectedWeek = Weeks[index + 1];
        }

        /// <summary>
        /// добавляет следующую неделю после последней и выбирает ее
        /// </summary>
        [RelayCommand]
        private void AddNextWeek()
        {
            var weeks = _database.GetWeeks();
            int number = weeks.Count == 0 ? 1 : weeks.Max(week => week.Number) + 1;
            DateTime start = weeks.Count == 0
                ? GetMonday(DateTime.Today)
                : weeks.OrderBy(week => week.Number).Last().StartDate.AddDays(7);
            int id = _database.AddWeek(number, start);
            Reload(id);
            WeeksChanged?.Invoke();
        }

        /// <summary>
        /// возвращает понедельник недели, в которую попадает дата
        /// </summary>
        private static DateTime GetMonday(DateTime date)
        {
            return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        }
    }
}
