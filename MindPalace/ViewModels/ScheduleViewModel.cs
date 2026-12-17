using CommunityToolkit.Mvvm.ComponentModel;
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
    }
}
