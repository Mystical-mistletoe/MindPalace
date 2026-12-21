using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// пара в блоке дня: номер, время, предмет, аудитория, домашнее задание,
    /// заметки и файлы этой пары
    /// </summary>
    public class PairRow
    {
        /// <summary>идентификатор пары расписания</summary>
        public int Id { get; init; }

        /// <summary>идентификатор недели пары</summary>
        public int WeekId { get; init; }

        /// <summary>идентификатор предмета</summary>
        public int SubjectId { get; init; }

        /// <summary>день недели пары</summary>
        public DayOfWeek DayOfWeek { get; init; }

        /// <summary>номер пары, в том числе дробный</summary>
        public decimal PairNumber { get; init; }

        /// <summary>подпись номера пары: «4» или «3–4»</summary>
        public string PairText => PairNumbers.Format(PairNumber);

        /// <summary>время пары в виде «09:00–10:30»</summary>
        public string TimeText { get; init; } = string.Empty;

        /// <summary>название предмета</summary>
        public string SubjectName { get; init; } = string.Empty;

        /// <summary>номер аудитории</summary>
        public string Room { get; init; } = string.Empty;

        /// <summary>домашние задания, заданные на этой паре</summary>
        public string HomeworkText { get; init; } = string.Empty;

        /// <summary>признак долга по паре: задание просрочено и не сдано</summary>
        public bool IsDebt { get; init; }

        /// <summary>заметки, привязанные к этой паре</summary>
        public IReadOnlyList<Note> Notes { get; init; } = Array.Empty<Note>();

        /// <summary>файлы, прикрепленные к заметкам этой пары</summary>
        public IReadOnlyList<FileAttachment> Files { get; init; } = Array.Empty<FileAttachment>();

        /// <summary>заголовок пары крупным шрифтом: «Пара 1 · Базы данных»</summary>
        public string Title => $"Пара {PairText} · {SubjectName}";

        /// <summary>время и аудитория мелким шрифтом: «09:00–10:30 · ауд. 214»</summary>
        public string TimeAndRoom
        {
            get
            {
                var parts = new List<string>();

                if (!string.IsNullOrWhiteSpace(TimeText))
                {
                    parts.Add(TimeText);
                }

                if (!string.IsNullOrWhiteSpace(Room))
                {
                    parts.Add($"ауд. {Room}");
                }

                return string.Join(" · ", parts);
            }
        }

        /// <summary>признак того, что к паре привязана хотя бы одна заметка</summary>
        public bool HasNotes => Notes.Count > 0;

        /// <summary>признак того, что к паре прикреплен хотя бы один файл</summary>
        public bool HasFiles => Files.Count > 0;

        /// <summary>признак того, что на паре задано домашнее задание</summary>
        public bool HasHomework => HomeworkText.Length > 0;

        /// <summary>подпись счетчика заметок: «Заметки: 2»</summary>
        public string NotesHeader => $"Заметки: {Notes.Count}";

        /// <summary>подпись счетчика файлов: «Файлы: 1»</summary>
        public string FilesHeader => $"Файлы: {Files.Count}";
    }

    /// <summary>
    /// блок одного дня недели в сетке расписания
    /// </summary>
    public class ScheduleDayGroup : ObservableObject
    {
        private bool _isSelected;

        public DayOfWeek Day { get; init; }

        public DateTime Date { get; init; }

        public string DayName { get; init; } = string.Empty;

        /// <summary>
        /// заголовок карточки
        /// </summary>
        public string Header => $"{DayName}, {Date:dd.MM.yyyy}";

        /// <summary>
        /// признак сегодня — карточка выделяется цветом
        /// </summary>
        public bool IsToday => Date.Date == DateTime.Today;

        /// <summary>
        /// признак выбранного дня: в этот день добавляются новые пары
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        /// <summary>
        /// пары этого дня
        /// </summary>
        public ObservableCollection<PairRow> Pairs { get; } = new();

        /// <summary>
        /// признак того, что в этот день есть хотя бы одна пара
        /// </summary>
        public bool HasPairs => Pairs.Count > 0;
    }
}
