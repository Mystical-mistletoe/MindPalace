
namespace MindPalace.Models
{
    /// <summary>
    /// заметка: заголовок, текст и признак удаления
    /// </summary>
    public class Note
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// дата и время создания
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsDeleted { get; set; }

        /// <summary>
        /// предмет
        /// </summary>
        public int? SubjectId { get; set; }
        public Subject? Subject { get; set; }

        /// <summary>
        /// пара расписания
        /// </summary>
        public int? ScheduleItemId { get; set; }
        public ScheduleItem? ScheduleItem { get; set; }

        /// <summary>
        /// файл, прикрепленный к заметке
        /// </summary>
        public List<FileAttachment> Attachments { get; set; } = new();

        /// <summary>
        /// помечает заметку удаленной
        /// заметку можно восстановить (остается в бд)
        /// </summary>
        public void SoftDelete()
        {
            IsDeleted = true;
        }

        /// <summary>
        /// возвращает заметку из корзины
        /// </summary>
        public void Restore()
        {
            IsDeleted = false;
        }

        /// <summary>
        /// проверяет, что заголовок заметки заполнен
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Title);
        }
    }
}
