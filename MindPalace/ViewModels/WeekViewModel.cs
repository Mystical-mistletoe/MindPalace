using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using MindPalace.Services;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Заполнить неделю»: сетка «пары * дни»,
    /// выбор дня и пары, сохранение предмета прямо в ячейке
    /// </summary>
    public partial class WeekViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;
        private readonly ScheduleViewModel _schedule;

        /// <summary>
        /// создает модель сетки недели
        /// </summary>
        public WeekViewModel(DatabaseService database, ScheduleViewModel schedule)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));

            _schedule.WeekChanged += ReloadGrid;
            _schedule.DayChanged += UpdateDaySelection;
            LoadSubjects();
        }

        /// <summary>
        /// модель расписания, с которой работает вкладка
        /// </summary>
        public ScheduleViewModel Schedule => _schedule;

        /// <summary>
        /// заголовки колонок быстрой сетки недели
        /// </summary>
        public ObservableCollection<WeekGridDayHeader> WeekGridDays { get; } = new();

        /// <summary>
        /// строки быстрой сетки недели: номера пар, включая дробные
        /// </summary>
        public ObservableCollection<WeekGridRow> WeekGrid { get; } = new();

        /// <summary>
        /// варианты предметов для ячеек, включая нет пары
        /// </summary>
        public ObservableCollection<SubjectChoice> SubjectChoices { get; } = new();

        /// <summary>
        /// событие: пары изменились через сетку недели
        /// </summary>
        public event Action? PairsChanged;

        /// <summary>
        /// перезагружает варианты предметов для ячеек и строит сетку заново
        /// </summary>
        public void LoadSubjects()
        {
            SubjectChoices.Clear();
            SubjectChoices.Add(new SubjectChoice { Id = null, Name = "(нет пары)" });
            foreach (var subject in _database.GetSubjects())
                SubjectChoices.Add(new SubjectChoice { Id = subject.Id, Name = subject.Name });
            ReloadGrid();
        }

        /// <summary>
        /// строит быструю сетку «пары * дни» для выбранной недели
        /// в строки попадают номера 1–8 и все дробные номера из пар и звонков
        /// </summary>
        public void ReloadGrid()
        {
            WeekGrid.Clear();
            WeekGridDays.Clear();
            if (_schedule.SelectedWeek is null)
                return;
            var week = _schedule.SelectedWeek;
            var items = _database.GetScheduleItems(week.Id);
            var byKey = items.ToDictionary(item => (item.DayOfWeek, item.PairNumber));
            var bells = _database.GetBells();
            foreach (var day in DayNames.All)
            {
                WeekGridDays.Add(new WeekGridDayHeader
                {
                    Day = day,
                    Date = week.GetDate(day),
                    IsSelected = _schedule.SelectedDay == day
                });
            }

            var numbers = new SortedSet<decimal>();
            for (var number = 1m; number <= 8m; number++)
            {
                numbers.Add(number);
            }
            foreach (var item in items.Where(item => item.PairNumber > 0))
            {
                numbers.Add(item.PairNumber);
            }
            foreach (var bell in bells.Where(bell => bell.PairNumber > 0))
            {
                numbers.Add(bell.PairNumber);
            }
            foreach (var number in numbers)
            {
                var row = new WeekGridRow { PairNumber = number };
                foreach (var day in DayNames.All)
                {
                    byKey.TryGetValue((day, number), out var item);
                    var cell = new WeekGridCell
                    {
                        Day = day,
                        PairNumber = number,
                        DayName = DayNames.Get(day),
                        TimeText = BellResolver.ResolveTimeText(bells, day, number),
                        RoomText = item?.Room ?? string.Empty,
                        Changed = SaveCell
                    };

                    cell.SetSilently(SubjectChoices
                        .FirstOrDefault(choice => choice.Id == item?.SubjectId)
                        ?? SubjectChoices.FirstOrDefault());

                    row.Cells.Add(cell);
                }

                WeekGrid.Add(row);
            }
        }

        /// <summary>
        /// подсвечивает выбранный день в заголовках колонок
        /// </summary>
        private void UpdateDaySelection()
        {
            foreach (var header in WeekGridDays)
            {
                header.IsSelected = header.Day == _schedule.SelectedDay;
            }
        }

        /// <summary>
        /// выбирает день нажатием на заголовок колонки в сетке недели
        /// </summary>
        [RelayCommand]
        private void SelectWeekDay(WeekGridDayHeader? header)
        {
            if (header is null)
                return;
            _schedule.SelectDay(header.Day);
            SetStatus($"Выбран день: {header.Header}");
        }

        /// <summary>
        /// выбирает строку пары в сетке недели: если пара есть — заполняет форму
        /// для редактирования, если нет — готовит форму для добавления новой пары
        /// </summary>
        [RelayCommand]
        private void SelectWeekPair(WeekGridRow? row)
        {
            if (row is null || _schedule.SelectedWeek is null)
                return;

            var day = _schedule.SelectedDay ?? DayOfWeek.Monday;
            _schedule.SelectDay(day);

            var pair = _schedule.ScheduleDays
                .FirstOrDefault(group => group.Day == day)?.Pairs
                .FirstOrDefault(item => item.PairNumber == row.PairNumber);

            if (pair is not null)
            {
                _schedule.SelectPair(pair);
                return;
            }

            _schedule.PrepareNewPair(day, row.PairNumber);
            SetStatus($"Новая пара: {DayNames.Get(day)}, {row.PairText}. Выберите предмет и аудиторию, затем нажмите «Добавить пару»");
        }

        /// <summary>
        /// сохраняет предмет из ячейки быстрой сетки недели
        /// пустой вариант удаляет пару
        /// </summary>
        private void SaveCell(WeekGridCell cell) => Run(() =>
        {
            try
            {
                if (_schedule.SelectedWeek is null)
                    return;

                _database.SetPairSubject(
                    _schedule.SelectedWeek.Id,
                    cell.Day,
                    cell.PairNumber,
                    cell.SelectedChoice?.Id);

                _schedule.Reload();
                ReloadGrid();
                PairsChanged?.Invoke();

                SetStatus(cell.SelectedChoice?.Id is null
                    ? $"{DayNames.Get(cell.Day)}: пара {cell.PairText} убрана из расписания"
                    : $"{DayNames.Get(cell.Day)}: пара {cell.PairText} — {cell.SelectedChoice.Name}");
            }
            catch
            {
                ReloadGrid();
                throw;
            }
        });
    }
}
