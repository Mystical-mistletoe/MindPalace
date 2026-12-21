using System.Windows;
using System.Windows.Controls;
using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Views
{
    /// <summary>
    /// вкладка дерева задач и подзадач
    /// </summary>
    public partial class TasksView : UserControl
    {
        public TasksView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// передает выбранный в дереве элемент во ViewModel, чтобы работали
        /// кнопки Добавить подзадачу и Удалить
        /// </summary>
        private void TasksTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is TaskViewModel viewModel)
            {
                viewModel.SelectedTask = e.NewValue as TaskComponent;
            }
        }
    }
}
