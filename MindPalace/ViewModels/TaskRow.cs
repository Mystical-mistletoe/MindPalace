using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    public class TaskRow
    {
        public TaskComponent Task { get; }
        public string DisplayTitle { get; }
        public string Info { get; }
        /// <summary>
        /// создает строку таблицы
        /// </summary>
        /// <param name="task"></param>
        /// <param name="displayTitle"></param>
        /// <param name="info"></param>
        public TaskRow(TaskComponent task, string displayTitle, string info)
        {
            Task = task;
            DisplayTitle = displayTitle;
            Info = info;
        }
    }
}
