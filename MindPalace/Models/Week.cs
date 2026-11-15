using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    public class Week
    {
        public int Id { get; set; }
        /// <summary>
        /// номер недели в семестре
        /// </summary>
        public int Number { get; set; }
        /// <summary>
        /// дата понедельника
        /// </summary>
        public DateTime StartDate { get; set; }
        /// <summary>
        /// пары этой недели
        /// </summary>
        public List<ScheduleItem> Items { get; set; } 
        /// <summary>
        /// подпись недели для списков
        /// </summary>
        public string DisplayName => 
            $"Неделя {Number}: {StartDate:dd.MM}-{StartDate.AddDays(6):dd.MM}";
        /// <summary>
        /// вычисление даты дня внутри недели
        /// </summary>
        public DateTime GetDate(DayOfWeek day)
        {
            //пн - 0, вс - 6
            var offset = ((int)day + 6) % 7;
            return StartDate.Date.AddDays(offset);
        }
        //проверка на заполнение
        public bool IsValid()
        {
            return Number > 0 && StartDate != default;
        }
    }
}
