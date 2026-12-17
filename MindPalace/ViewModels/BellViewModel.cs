using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    public partial class BellViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        public ObservableCollection<BellSchedule> Bells { get; } = new();

        /// <summary>
        /// варианты дня: все дни или конкретный день недели
        /// </summary>
        public List<DayOption> Days { get; } = new()
        {
            new DayOption { Value = null, Text = "Все дни" },
            new DayOption { Value = DayOfWeek.Monday, Text = "Понедельник" },
            new DayOption { Value = DayOfWeek.Tuesday, Text = "Вторник" },
            new DayOption { Value = DayOfWeek.Wednesday, Text = "Среда" },
            new DayOption { Value = DayOfWeek.Thursday, Text = "Четверг" },
            new DayOption { Value = DayOfWeek.Friday, Text = "Пятница" },
            new DayOption { Value = DayOfWeek.Saturday, Text = "Суббота" },
            new DayOption { Value = DayOfWeek.Sunday, Text = "Воскресенье" }
        };

        [ObservableProperty]
        private BellSchedule? _selectedBell;
        [ObservableProperty]
        private string _pairNumberText = string.Empty;
        [ObservableProperty]
        private string _startTimeText = string.Empty;

        [ObservableProperty]
        private string _endTimeText = string.Empty;
        /// <summary>
        /// выбранный день недели
        /// </summary>
        [ObservableProperty]
        private DayOption? _selectedDay;
        [ObservableProperty]
        private string _message = string.Empty;

        public event Action? Changed;

        public BellViewModel() : this(DatabaseService.CreateInitialized())
        {
        }

        public BellViewModel(DatabaseService database)
        {
            _database = database;
            SelectedDay = Days[0];
            LoadBells();
        }

        /// <summary>
        /// загружает звонки из бд
        /// </summary>
        private void LoadBells()
        {
            Bells.Clear();

            foreach (var bell in _database.GetBells())
                Bells.Add(bell);
            Changed?.Invoke();
        }

        partial void OnSelectedBellChanged(BellSchedule? value)
        {
            if (value is null)
                return;
            //для отображения 3.5 а не 3.50
            PairNumberText = value.PairNumber.ToString("0.##", CultureInfo.CurrentCulture);
            StartTimeText = value.StartText;
            EndTimeText = value.EndText;
            SelectedDay = Days.FirstOrDefault(day => day.Value == value.DayOfWeek) ?? Days[0];
            Message = string.Empty;
        }

        [RelayCommand]
        private void Add()
        {
            if (!CheckFields(out decimal pairNumber, out TimeSpan start, out TimeSpan end))
                return;
            _database.AddBell(pairNumber, start, end, SelectedDay?.Value);
            LoadBells();
            Clear();
            Message = "Звонок добавлен";
        }

        [RelayCommand]
        private void Save()
        {
            if (SelectedBell == null)
            {
                Message = "Выберите звонок в таблице";
                return;
            }
            if (!CheckFields(out decimal pairNumber, out TimeSpan start, out TimeSpan end))
                return;

            int id = SelectedBell.Id;

            _database.UpdateBell(id, pairNumber, start, end, SelectedDay?.Value);
            LoadBells();

            SelectedBell = Bells.FirstOrDefault(bell => bell.Id == id);
            Message = "Изменения сохранены";
        }

        [RelayCommand]
        private void Delete()
        {
            if (SelectedBell is null)
            {
                Message = "Выберите звонок в таблице";
                return;
            }

            _database.DeleteBell(SelectedBell.Id);
            LoadBells();
            Clear();
            Message = "Звонок удален";
        }

        [RelayCommand]
        private void Clear()
        {
            SelectedBell = null;
            PairNumberText = string.Empty;
            StartTimeText = string.Empty;
            EndTimeText = string.Empty;
            Message = string.Empty;
        }

        private bool CheckFields(out decimal pairNumber, out TimeSpan start, out TimeSpan end)
        {
            pairNumber = 0;
            start = TimeSpan.Zero;
            end = TimeSpan.Zero;

            string pairText = (PairNumberText ?? string.Empty).Replace(',', '.').Trim();
            if (!decimal.TryParse(pairText, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out pairNumber) || pairNumber <= 0)
            {
                Message = "Введите номер пары, например 4 или 3,5";
                return false;
            }

            if (!TimeSpan.TryParse(StartTimeText, out start))
            {
                Message = "Время начала введите в формате 08:30";
                return false;
            }

            if (!TimeSpan.TryParse(EndTimeText, out end))
            {
                Message = "Время конца введите в формате 10:00";
                return false;
            }

            if (end <= start)
            {
                Message = "Конец пары должен быть позже начала";
                return false;
            }

            return true;
        }
    }
}
