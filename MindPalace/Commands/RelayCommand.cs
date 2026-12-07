using System;
using System.Windows.Input;

namespace MindPalace.Commands
{
    
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;
        public event EventHandler? CanExecuteChanged;
        
        /// <summary>
        /// создание команды
        /// </summary>
        /// <param name="execute">метод</param>
        /// <param name="canExecute">проверка доступности</param>
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        //проверка, можно ли выполнить команду
        public bool CanExecute(object? parameter)
        {
            throw new NotImplementedException();
        }
        
        //выполнение команды
        public void Execute(object? parameter)
        {
            throw new NotImplementedException();
        }
        /// <summary>
        /// сообщение интерфейсу, что изменилась доступность у команды
        /// </summary>
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    }
}
