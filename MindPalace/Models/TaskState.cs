using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// Состояние обычной задачи
    /// </summary>
    public enum TaskState
    {
        New, //только создана, еще не начата
        InProgress, // выполняется
        Done // выполнена
    }
}
