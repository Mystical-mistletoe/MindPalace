using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// День недели для выпадающего списка: 
    /// значение и русское название
    /// </summary>
    public class DayChoice
    {
        public DayOfWeek Value { get; set; }
        public string Text { get; set; } = string.Empty;
    }
    /// <summary>
    /// День недели или "Все дни" для звонков
    /// </summary>
    public class DayOption
    {
        public DayOfWeek? Value { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}
