using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// базовый класс для всех моделей окон.
    /// уведомляет интерфейс об изменении
    /// </summary>
    public abstract class BaseViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// присваивает новое значение, уведомляет интерфейс
        /// </summary>
        /// <typeparam name="T">тип св-ва</typeparam>
        /// <param name="oldValue">ссылка на поле с значением</param>
        /// <param name="newValue">новое значение</param>
        /// <param name="prop"></param>
        /// <returns></returns>
        protected bool SetProperty<T>(ref T oldValue, T newValue, [CallerMemberName] string? prop = null)
        {
            if (EqualityComparer<T>.Default.Equals(oldValue, newValue))
            {
                return false;
            }
            oldValue = newValue;
            OnPropertyChanged(prop);
            return true;
        }

        /// <summary>
        /// сообщает интерфейсу об изменении поля
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
