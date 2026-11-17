using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    /// <summary>
    /// Тип итогового экзамена по предмету.
    /// </summary>
    public enum ExamType
    {
        None,
        Zachet,
        DiffZachet,
        Exam
    }
    public static class ExamTypeNames
    {
        public static string Get(ExamType examType)
        {
            return examType switch
            {
                ExamType.Zachet => "Зачёт",
                ExamType.DiffZachet => "Дифференцированный зачёт",
                ExamType.Exam => "Экзамен",
                _ => "Не указан"
            };
        }
    }
}
