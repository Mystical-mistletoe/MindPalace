using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// строка тыблицы "расписание":
    /// одна пара с датой, временем и предметом
    /// </summary>
    public class ScheduleRow
    {
        /// <summary>
        /// День недели и дата пары
        /// </summary>
        public string DayText { get; }
        /// <summary>
        /// подпись пары: номер или "3–4"
        /// </summary>
        public string PairText { get; }
        /// <summary>
        /// Время пары по звонкам
        /// </summary>
        public string TimeText { get; }
        /// <summary>
        /// название предмета
        /// </summary>
        public string SubjectName { get; }
        /// <summary>
        /// преподаватель
        /// </summary>
        public string Teacher { get; }
        /// <summary>
        /// аудитория</summary>
        public string Room { get; }
        /// <summary>
        /// создание строки расписания
        /// </summary>
        private ScheduleRow(string dayText, string pairText, string timeText,
            string subjectName, string teacher, string room)
        {
            DayText = dayText;
            PairText = pairText;
            TimeText = timeText;
            SubjectName = subjectName;
            Teacher = teacher;
            Room = room;
        }

        /// <summary>
        /// строка из пары
        /// </summary>
        public static ScheduleRow Create(ScheduleItem item, Week week, List<BellSchedule> bells)
        {
            string date = week.GetDate(item.DayOfWeek).ToString("dd.MM.yyyy");
            string dayText = $"{DayNames.Get(item.DayOfWeek)}, {date}";
            BellSchedule? bell = bells.FirstOrDefault(b =>
                b.PairNumber == item.PairNumber && b.DayOfWeek == item.DayOfWeek);
            if (bell == null)
                bell = bells.FirstOrDefault(b =>
                    b.PairNumber == item.PairNumber && b.DayOfWeek == null);
            string timeText = bell == null ? "-" : bell.GetTimeString();
            string teacher = item.Subject?.Teacher ?? string.Empty;
            return new ScheduleRow(dayText, item.PairText, timeText,
                item.SubjectName, teacher, item.Room);
        }
    }
}
