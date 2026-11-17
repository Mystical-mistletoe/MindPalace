using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// домашние задания
    /// </summary>
    public class Homework
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
        public int? PutScheduleItemId { get; set; }
        public ScheduleItem? PutScheduleItem { get; set; }
        public int? TakeScheduleItemId { get; set; }
        public ScheduleItem? TakeScheduleItem { get; set; }
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime PutDate { get; set; } = DateTime.Today.AddDays(7);
        public DateTime? SubDate { get; set; }
        public bool IsSub => SubDate.HasValue;
        public bool IsOverdue => !IsSub && PutDate.Date < DateTime.Today;
        public int DaysLeft => (PutDate.Date - DateTime.Today).Days;

        public string StatusText
        {
            get
            {
                if (IsSub)
                {
                    return "Сдано";
                }

                if (IsOverdue)
                {
                    return $"Долг: {-DaysLeft} дн.";
                }

                return DaysLeft == 0 ? "Сдать сегодня" : $"Осталось {DaysLeft} дн.";
            }
        }

        public void MarkSub()
        {
            if (!IsSub)
            {
                SubDate = DateTime.Today;
            }
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Title)
                && SubjectId > 0
                && PutDate.Date >= StartDate.Date;
        }
    }
}
