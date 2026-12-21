namespace MindPalace.ViewModels
{
    /// <summary>
    /// вариант выбора дня недели в выпадающем списке
    /// </summary>
    public class DayOption
    {
        //значение дня
        public DayOfWeek? Value { get; init; }
        public string Name { get; init; } = string.Empty;
    }
}
