using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Задачи»: дерево, добавление задач и подзадач,
    /// переключение выполнения и удаление ветки.
    /// </summary>
    public class TaskViewModelTests
    {
        [Fact]
        public void Constructor_LoadsTaskTree()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);

            Assert.Equal(2, vm.Tasks.Count);
            Assert.Equal(8, vm.Subjects.Count);
            Assert.Null(vm.SelectedTask);

            var exam = vm.Tasks.Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");
            Assert.Equal(3, exam.Children.Count);
            Assert.Equal(50, exam.CompletionPercentage);
            var course = vm.Tasks.Single(task => task.Title == "Курсовой проект");
            Assert.Equal(0, course.CompletionPercentage);
        }

        [Fact]
        public void AddCommand_AddsRootTaskWithSubjectAndDeadline()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var subject = vm.Subjects.Single(item => item.Name == "МДК 01.01 Разработка программных модулей");

            vm.NewTaskTitle = "Курсовая по базам данных";
            vm.NewTaskSubject = subject;
            vm.NewTaskDeadline = DateTime.Today.AddDays(5);
            vm.AddCommand.Execute(null);

            Assert.Equal(3, vm.Tasks.Count);
            Assert.Equal(1, changed);
            Assert.Equal(string.Empty, vm.NewTaskTitle);
            Assert.Null(vm.SelectedTask);

            var created = vm.Tasks.Single(task => task.Title == "Курсовая по базам данных");
            var taskItem = Assert.IsType<TaskItem>(created);
            Assert.Equal(DateTime.Today.AddDays(5), taskItem.Deadline);
            Assert.Equal(subject.Id, taskItem.SubjectId);
            Assert.Equal(TaskState.New, taskItem.Status);
            Assert.Equal("Задача «Курсовая по базам данных» добавлена", statuses.Last());
            Assert.Equal(10, db.Service.CountTasks());
        }

        [Fact]
        public void AddSubtaskCommand_AddsChildToSelectedTask()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var course = vm.Tasks.Single(task => task.Title == "Курсовой проект");
            vm.SelectedTask = course;
            vm.NewTaskTitle = "Защитить проект";

            vm.AddSubtaskCommand.Execute(null);

            Assert.Equal(1, changed);
            Assert.Equal(string.Empty, vm.NewTaskTitle);
            Assert.Null(vm.SelectedTask);

            var reloaded = vm.Tasks.Single(task => task.Id == course.Id);
            var child = reloaded.Children.Single(task => task.Title == "Защитить проект");
            Assert.Equal(course.Id, child.ParentId);
            Assert.Equal(3, reloaded.Children.Count);
            Assert.Equal(10, db.Service.CountTasks());
            Assert.Equal("Подзадача добавлена", statuses.Last());
        }

        [Fact]
        public void ToggleCommand_TogglesTaskTogetherWithChildren()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var course = vm.Tasks.Single(task => task.Title == "Курсовой проект");

            vm.ToggleCommand.Execute(course);

            var completed = vm.Tasks.Single(task => task.Id == course.Id);
            Assert.True(completed.IsCompleted);
            Assert.Equal(100, completed.CompletionPercentage);
            Assert.All(completed.Children, child => Assert.True(child.IsCompleted));
            Assert.Equal(TaskState.Done, ((TaskItem)completed).Status);
            Assert.Equal(1, changed);

            vm.ToggleCommand.Execute(completed);

            var reopened = vm.Tasks.Single(task => task.Id == course.Id);
            Assert.False(reopened.IsCompleted);
            Assert.Equal(0, reopened.CompletionPercentage);
            Assert.All(reopened.Children, child => Assert.False(child.IsCompleted));
            Assert.Equal(TaskState.New, ((TaskItem)reopened).Status);
            Assert.Equal(2, changed);
        }

        [Fact]
        public void ToggleCommand_OnLeafUpdatesParentPercentage()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var exam = vm.Tasks.Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");
            var leaf = exam.Children.Single(task => task.Title == "Разобрать вопросы");

            vm.ToggleCommand.Execute(leaf);

            var updated = vm.Tasks.Single(task => task.Id == exam.Id);
            Assert.False(updated.IsCompleted);
            Assert.Equal(83.3, updated.CompletionPercentage);
        }

        [Fact]
        public void DeleteCommand_RemovesSelectedBranch()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var course = vm.Tasks.Single(task => task.Title == "Курсовой проект");
            vm.SelectedTask = course;

            vm.DeleteCommand.Execute(null);

            Assert.Single(vm.Tasks);
            Assert.DoesNotContain(vm.Tasks, task => task.Title == "Курсовой проект");
            Assert.Null(vm.SelectedTask);
            Assert.Equal(1, changed);
            Assert.Equal(6, db.Service.CountTasks());
            Assert.Equal("Задача удалена", statuses.Last());
        }

        [Fact]
        public void DeleteCommand_WithoutSelection_ReportsStatus()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.DeleteCommand.Execute(null);

            Assert.Equal("Выберите задачу в дереве", statuses.Last());
            Assert.Equal(2, vm.Tasks.Count);

            vm.ToggleCommand.Execute(null);
            Assert.Equal(2, vm.Tasks.Count);
        }

        [Fact]
        public void LoadSubjects_PicksUpNewSubject()
        {
            using var db = new TestDatabase();
            var vm = new TaskViewModel(db.Service);
            db.Service.AddSubject("Информатика");

            vm.LoadSubjects();

            Assert.Equal(9, vm.Subjects.Count);
            Assert.Contains(vm.Subjects, subject => subject.Name == "Информатика");
        }
    }
}
