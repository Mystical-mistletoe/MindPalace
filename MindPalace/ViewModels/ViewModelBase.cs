using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using MindPalace.Services;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// общая основа моделей вкладок: сообщения для строки состояния
    /// и обработка ошибок без падения приложения
    /// </summary>
    public abstract class ViewModelBase : ObservableObject
    {
        /// <summary>
        /// событие с текстом, который нужно показать в строке состояния
        /// </summary>
        public event Action<string>? StatusChanged;

        /// <summary>
        /// передает сообщение в строку состояния главного окна
        /// </summary>
        /// <param name="message">текст сообщения</param>
        protected void SetStatus(string message)
        {
            StatusChanged?.Invoke(message);
        }

        /// <summary>
        /// заменяет содержимое коллекции новыми элементами
        /// </summary>
        /// <param name="target">коллекция, которую нужно обновить</param>
        /// <param name="items">новые элементы</param>
        protected static void ReplaceItems<T>(ObservableCollection<T> target, IEnumerable<T> items)
        {
            target.Clear();
            foreach (var item in items)
            {
                target.Add(item);
            }
        }

        /// <summary>
        /// выполняет действие и показывает сообщение об ошибке вместо падения
        /// </summary>
        /// <param name="action">действие, которое нужно выполнить</param>
        protected void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                LogService.Error("Ошибка при выполнении действия", ex);
                SetStatus(ex.Message);
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
