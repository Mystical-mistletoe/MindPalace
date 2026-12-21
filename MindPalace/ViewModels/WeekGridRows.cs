using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// вариант предмета всетке недели
    /// </summary>
    public class SubjectChoice
    {
        public int? Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// ячейка быстрой сетки недели: день, номер пары и выбранный предмет
    /// изменение предмета сразу сохраняется в базу
    /// </summary>
    public class WeekGridCell : ObservableObject
    {
        private SubjectChoice? _selectedChoice;
        private bool _suppressChange;

        public DayOfWeek Day { get; init; }

        public decimal PairNumber { get; init; }

        public string PairText => PairNumbers.Format(PairNumber);

        public string DayName { get; init; } = string.Empty;

        public string TimeText { get; init; } = string.Empty;

        public string RoomText { get; init; } = string.Empty;

        public Action<WeekGridCell>? Changed { get; init; }

        /// <summary>
        /// выбранный предмет; вариант «нет пары» означает удаление
        /// </summary>
        public SubjectChoice? SelectedChoice
        {
            get => _selectedChoice;
            set
            {
                if (!SetProperty(ref _selectedChoice, value) || _suppressChange)
                    return;
                Changed?.Invoke(this);
            }
        }

        /// <summary>
        /// подпись ячейки для подсказки: день, пара, время и аудитория
        /// </summary>
        public string ToolTip
        {
            get
            {
                var parts = new List<string> { DayName, $"пара {PairText}" };

                if (!string.IsNullOrWhiteSpace(TimeText))
                    parts.Add(TimeText);

                if (!string.IsNullOrWhiteSpace(RoomText))
                    parts.Add($"ауд. {RoomText}");
                return string.Join(" * ", parts);
            }
        }

        /// <summary>
        /// устанавливает вариант без сохранения в базу
        /// </summary>
        public void SetSilently(SubjectChoice? choice)
        {
            _suppressChange = true;
            SelectedChoice = choice;
            _suppressChange = false;
        }
    }

    /// <summary>
    /// строка быстрой сетки недели: номер пары и семь ячеек по дням
    /// </summary>
    public class WeekGridRow
    {
        public decimal PairNumber { get; init; }
        public string PairText => PairNumbers.Format(PairNumber);
        public ObservableCollection<WeekGridCell> Cells { get; } = new();
        public string Title => $"{PairText} пара";
    }

    /// <summary>
    /// заголовок колонки быстрой сетки: день недели и дата
    /// </summary>
    public class WeekGridDayHeader : ObservableObject
    {
        private bool _isSelected;

        public DayOfWeek Day { get; init; }

        /// <summary>
        /// календарная дата дня
        /// </summary>
        public DateTime Date { get; init; }

        /// <summary>
        /// подпись колонки: «Пн 09.11»
        /// </summary>
        public string Header => $"{DayNames.Short(Day)} {Date:dd.MM}";

        /// <summary>
        /// признак сегодня — заголовок выделяется цветом
        /// </summary>
        public bool IsToday => Date.Date == DateTime.Today;

        /// <summary>
        /// признак выбранного дня
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
