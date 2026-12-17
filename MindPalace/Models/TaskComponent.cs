using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// Общий родитель для задачи и подзадачи (реализация паттерна Компоновщик)
    /// Позволяет хранить задачи и подзадачи в одном дереве,
    /// вычислять процент выполнения
    /// </summary>
    public abstract class TaskComponent
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public int? ParentId { get; set; }
        /// <summary>
        /// родительский элемент дерева
        /// </summary>
        public TaskComponent? Parent { get; set; }
        /// <summary>
        /// дочерние элементы дерева. У подзадачи тоже могут быть дети
        /// </summary>
        public List<TaskComponent> Children { get; set; } = new();
        /// <summary>
        /// процент выполнения от 0 до 100
        /// </summary>
        public double CompletionPercentage => GetCompletionPercentage();
        /// <summary>
        /// вычисление процента выполнения элемента
        /// </summary>
        /// <returns></returns>
        public virtual double GetCompletionPercentage()
        {
            if (IsCompleted)
            {
                return 100;
            }

            if (Children.Count == 0)
            {
                return 0;
            }

            return Math.Round(Children.Average(child => child.GetCompletionPercentage()), 1);
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Title);
        }

        public void Toggle()
        {
            IsCompleted = !IsCompleted;
        }
    }
}
