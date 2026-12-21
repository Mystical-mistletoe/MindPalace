using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// вариант выбора типа итогового испытания
    /// </summary>
    public class ExamTypeOption
    {
        public ExamType Value { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    /// <summary>
    /// строка таблицы предметов: количество пар и тип испытания
    /// </summary>
    public class SubjectStatRow
    {
        public Subject Subject { get; init; } = new();
        public string Name => Subject.Name;

        public string Teacher => Subject.Teacher;

        public string ExamTypeText => Subject.ExamTypeText;

        /// <summary>
        /// общее количество часов по предмету: число или —, если не задано
        /// </summary>
        public string TotalHoursText => Subject.TotalHours > 0
            ? Subject.TotalHours.ToString()
            : "—";

        /// <summary>
        /// всего пар по предмету в расписании
        /// </summary>
        public int TotalPairs { get; init; }

        /// <summary>
        /// сколько пар уже прошло (дата пары не позже сегодняшней)
        /// </summary>
        public int HeldPairs { get; init; }

        /// <summary>
        /// сколько пар осталось (дата пары позже сегодняшней)
        /// </summary>
        public int RemainingPairs => TotalPairs - HeldPairs;
    }
}
