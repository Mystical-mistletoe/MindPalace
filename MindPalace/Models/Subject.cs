
namespace MindPalace.Models
{
    /// <summary>
    /// Учебный предмет
    /// </summary>
    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Teacher { get; set; } = string.Empty;
        public ExamType ExamType { get; set; } = ExamType.None;
        public string ExamTypeText => ExamTypeNames.Get(ExamType);

        /// <summary>
        /// общее количество часов по предмету
        /// 0 — не задано
        /// </summary>
        public int TotalHours { get; set; }

        public List<ScheduleItem> ScheduleItems { get; set; } = new();
        public List<Note> Notes { get; set; } = new();
        public List<TaskItem> Tasks { get; set; } = new();
        public List<Homework> Homeworks { get; set; } = new();

        /// <summary>
        /// проверка заполненности названия предмета
        /// </summary>
        /// <returns>true - название содержит хотя бы один символ (не пробел)</returns>
        public bool IsValid() => !string.IsNullOrWhiteSpace(Name);
        public override string ToString()
        {
            return Name;
        }
    }
}
