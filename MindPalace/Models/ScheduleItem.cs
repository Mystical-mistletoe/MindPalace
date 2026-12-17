using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    public class ScheduleItem
    {
        public int Id { get; set; }
        public int WeekId { get; set; }
        public Week? Week { get; set; }
        /// <summary>
        /// предмет пары
        /// </summary>
        public int  SubjectId { get; set; }
        public Subject? Subject { get; set; }
        /// <summary>
        /// день недели пары
        /// </summary>
        public DayOfWeek DayOfWeek { get; set; }
        /// <summary>
        /// номер пары в дне; дробное значение задает положение между парами:
        /// 3,5 - между 3 и 4, 0,5 - перед 1, 4,5 - после 4
        /// </summary>
        public decimal PairNumber { get; set; }
        /// <summary>
        /// номер аудитории
        /// </summary>
        public string Room { get; set; } = string.Empty;
        /// <summary>
        /// подпись пары в таблице: "4" или "3–4"
        /// </summary>
        public string PairText => PairNumber == decimal.Truncate(PairNumber)
            ? ((int)PairNumber).ToString()
            : $"{Math.Floor(PairNumber)}–{Math.Ceiling(PairNumber)}";
        /// <summary>
        /// вычисляет календарную дату пары
        /// </summary>
        /// <returns>дата пары, если неделя загружена, иначе текущая дата</returns>
        public DateTime GetDate() 
        { 
            return Week is null ? DateTime.Today : Week.GetDate(DayOfWeek); 
        }
        /// <summary>
        /// название дня недели для таблицы
        /// </summary>
        public string DayText => DayNames.Get(DayOfWeek);

        /// <summary>
        /// название предмета для таблицы
        /// </summary>
        public string SubjectName => Subject?.Name ?? string.Empty;
    }
}
