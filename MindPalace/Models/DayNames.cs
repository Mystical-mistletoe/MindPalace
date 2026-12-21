
namespace MindPalace.Models
{
    /// <summary>
    /// названия дней недели для интерфейса
    /// </summary>
    public class DayNames
    {
        /// <summary>
        /// все дни недели от понедельника до воскресенья
        /// </summary>
        public static readonly DayOfWeek[] All =
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        };

        /// <summary>
        /// номер дня для сортировки: понедельник — 1, воскресенье — 7
        /// </summary>
        public static int Index(DayOfWeek day)
        {
            return day == DayOfWeek.Sunday ? 7 : (int)day;
        }

        public static string Get(DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Monday => "Понедельник",
                DayOfWeek.Tuesday => "Вторник",
                DayOfWeek.Wednesday => "Среда",
                DayOfWeek.Thursday => "Четверг",
                DayOfWeek.Friday => "Пятница",
                DayOfWeek.Saturday => "Суббота",
                _ => "Воскресенье"
            };
        }

        //для заголовков
        public static string Short(DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Monday => "Пн",
                DayOfWeek.Tuesday => "Вт",
                DayOfWeek.Wednesday => "Ср",
                DayOfWeek.Thursday => "Чт",
                DayOfWeek.Friday => "Пт",
                DayOfWeek.Saturday => "Сб",
                _ => "Вс"
            };
        }
    }
}
