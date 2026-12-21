using MindPalace.Models;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// вариант выбора пары в заметке
    /// </summary>
    public class PairOption
    {
        public int? Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>
    /// заметка в общем списке: сама заметка и группа, в которой она показывается
    /// заметки без пары собраны в группу «Без пары», остальные — по парам
    /// </summary>
    public class NoteListItem
    {
        //>название группы для заметок, не привязанных к паре
        public const string NoPairGroup = "Без пары";
        public Note Note { get; init; } = new();

        //заголовок заметки — показывается в списке
        public string Title => Note.Title;

        //название группы
        public string GroupName { get; init; } = NoPairGroup;

        //порядок группы: сначала «Без пары», затем пары по неделям и дням
        public int GroupOrder { get; init; }

        //дата создания заметки — для сортировки внутри группы
        public DateTime CreatedAt => Note.CreatedAt;
    }
}
