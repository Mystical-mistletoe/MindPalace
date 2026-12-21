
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
