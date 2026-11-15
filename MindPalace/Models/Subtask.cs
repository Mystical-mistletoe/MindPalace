using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// подзадача внутри задачи/другой подзадачи
    /// может содержать свои задачи
    /// </summary>
    public class Subtask : TaskComponent
    {
        /// <summary>
        /// вычисляет процент выполнения подзадачи
        /// подзадача свложенными - среднее, без вложенных - 100 или 0
        /// </summary>
        public override double GetCompletionPercentage()
        {
            if (IsCompleted)
                return 100;
            if (Children.Count == 0)
                return 0;
            return Math.Round(Children.Average(child => child.GetCompletionPercentage()), 1);
        }
    }
}
