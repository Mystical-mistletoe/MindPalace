using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки звонки: общие звонки и звонки для отдельных дней,
    /// добавление, изменение и удаление
    /// </summary>
    public partial class BellViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;

        [ObservableProperty]
        private DayOfWeek? _bellDay;

        [ObservableProperty]
        private string _bellPairNumber = "1";

        /// <summary>
        /// время начала звонка
        /// </summary>
        [ObservableProperty]
        private string _bellStart = "09:00";

        /// <summary>
        /// время окончания звонка
        /// </summary>
        [ObservableProperty]
        private string _bellEnd = "10:30";

        /// <summary>
        /// выбранный звонок в таблице звонков
        /// </summary>
        [ObservableProperty]
        private BellSchedule? _selectedBell;

        /// <summary>
        /// создает модель звонков и загружает данные из базы
        /// </summary>
        public BellViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));

            BellDays = new List<DayOption> { new() { Value = null, Name = "Все дни" } };
            BellDays.AddRange(DayNames.All
                .Select(day => new DayOption { Value = day, Name = DayNames.Get(day) }));

            LoadBells();
        }

        /// <summary>
        /// звонки: общие и для отдельных дней
        /// </summary>
        public ObservableCollection<BellSchedule> Bells { get; } = new();

        /// <summary>
        /// дни недели для звонков, включая вариант «Все дни»
        /// </summary>
        public List<DayOption> BellDays { get; }

        public event Action? Changed;
        /// <summary>заполняет форму данными выбранного звонка</summary>
        partial void OnSelectedBellChanged(BellSchedule? value)
        {
            if (value is null)
                return;
            BellDay = value.DayOfWeek;
            BellPairNumber = ValueParsing.FormatPairNumber(value.PairNumber);
            BellStart = value.StartTime.ToString(@"hh\:mm");
            BellEnd = value.EndTime.ToString(@"hh\:mm");
        }

        /// <summary>
        /// перезагружает звонки из базы и сбрасывает выбор строки
        /// </summary>
        public void LoadBells()
        {
            ReplaceItems(Bells, _database.GetBells());
            SelectedBell = null;
        }

        /// <summary>
        /// добавляет звонок из формы
        /// </summary>
        [RelayCommand]
        private void Add() => Run(() =>
        {
            var pairNumber = ValueParsing.ParsePairNumber(BellPairNumber);
            var start = ValueParsing.ParseTime(BellStart, "начала");
            var end = ValueParsing.ParseTime(BellEnd, "окончания");

            _database.AddBell(BellDay, pairNumber, start, end);
            LoadBells();
            Changed?.Invoke();
            SetStatus("Звонок добавлен");
        });

        /// <summary>
        /// сохраняет изменения выбранного звонка
        /// </summary>
        [RelayCommand]
        private void Save() => Run(() =>
        {
            if (SelectedBell is null)
            {
                SetStatus("Выберите звонок в таблице");
                return;
            }

            var pairNumber = ValueParsing.ParsePairNumber(BellPairNumber);
            var start = ValueParsing.ParseTime(BellStart, "начала");
            var end = ValueParsing.ParseTime(BellEnd, "окончания");

            _database.UpdateBell(SelectedBell.Id, BellDay, pairNumber, start, end);
            LoadBells();
            Changed?.Invoke();
            SetStatus("Звонок изменен");
        });

        /// <summary>
        /// удаляет выбранный звонок после подтверждения
        /// </summary>
        [RelayCommand]
        private void Delete() => Run(() =>
        {
            if (SelectedBell is null)
            {
                SetStatus("Выберите звонок в таблице");
                return;
            }
            var answer = MessageBox.Show(
                $"Удалить звонок для пары {SelectedBell.PairText} ({SelectedBell.DayText})?",
                "Удаление звонка",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            _database.DeleteBell(SelectedBell.Id);
            LoadBells();
            Changed?.Invoke();
            SetStatus("Звонок удален");
        });
    }
}
