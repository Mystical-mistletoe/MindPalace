using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// Звонок. Номер пары и время ее начала и окончания. 
    /// Для всех дней или для одного дня недели
    /// </summary>
    public class BellSchedule
    {
        public int Id { get; set; }
        public decimal PairNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DayOfWeek? DayOfWeek { get; set; }
        public string DayText => DayOfWeek is null ? "Все дни" : DayNames.Get(DayOfWeek.Value);
        public string PairText => PairNumber == decimal.Truncate(PairNumber)
            ? ((int)PairNumber).ToString()
            : $"{Math.Floor(PairNumber)}–{Math.Ceiling(PairNumber)}";
        public string StartText => StartTime.ToString(@"hh\:mm");
        public string EndText => EndTime.ToString(@"hh\:mm");

        public string GetTimeString()
        {
            return $"{StartText}–{EndText}";
        }
    }
}
