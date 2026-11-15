using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// обычная задача, может содержать подзадачи
    /// </summary>
    public class TaskItem: TaskComponent
    {
        /// <summary>
        /// срок выполнения
        /// </summary>
        public DateTime Deadline { get; set; } = DateTime.Today.AddDays(7); // по умолчанию
        public TaskState Status { get; set; } = TaskState.New;

        public int? SubjectId { get; set; }
        public Subject? Subject { get; set; }
        public bool IsOverdue => !IsCompleted && Deadline.Date < DateTime.Today;
        /// <summary>
        /// вычисление процента выполнения задачи
        /// </summary>
        public override double GetCompletionPercentage()
        {
            if (IsCompleted)
                return 100;
            if (Children.Count == 0)
                return 0;
            return Math.Round(Children.Average(x => x.GetCompletionPercentage()), 1);
        }

    }
}
