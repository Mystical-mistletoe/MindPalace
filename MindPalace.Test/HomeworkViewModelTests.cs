using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Долги и ДЗ»: список, фильтр долгов,
    /// ручное добавление задания и отметку «Сдано».
    /// </summary>
    public class HomeworkViewModelTests
    {
        [Fact]
        public void Constructor_LoadsHomeworksAndSubjects()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);

            Assert.Equal(5, vm.Homeworks.Count);
            Assert.Equal(8, vm.Subjects.Count);
            Assert.False(vm.ShowOnlyDebts);
            Assert.Equal(DateTime.Today, vm.NewHomeworkAssignedDate);
            Assert.Equal(DateTime.Today.AddDays(7), vm.NewHomeworkDueDate);
            Assert.Contains(vm.Homeworks, homework => homework.IsOverdue);
        }

        [Fact]
        public void ShowOnlyDebts_FiltersList()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);

            vm.ShowOnlyDebts = true;

            Assert.NotEmpty(vm.Homeworks);
            Assert.All(vm.Homeworks, homework => Assert.True(homework.IsOverdue));
            Assert.Equal(db.Service.CountDebts(), vm.Homeworks.Count);

            vm.ShowOnlyDebts = false;

            Assert.Equal(5, vm.Homeworks.Count);
        }

        [Fact]
        public void NewHomeworkAssignedDate_MovesDueDateForwardOnly()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);

            vm.NewHomeworkDueDate = DateTime.Today.AddDays(2);
            vm.NewHomeworkAssignedDate = DateTime.Today.AddDays(5);

            Assert.Equal(DateTime.Today.AddDays(12), vm.NewHomeworkDueDate);

            vm.NewHomeworkAssignedDate = DateTime.Today.AddDays(1);

            Assert.Equal(DateTime.Today.AddDays(12), vm.NewHomeworkDueDate);
        }

        [Fact]
        public void AddCommand_AddsHomeworkWithDates()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;

            vm.NewHomeworkSubject = vm.Subjects.Single(subject => subject.Name == "Экономика отрасли");
            vm.NewHomeworkTitle = "Подготовить доклад";
            vm.NewHomeworkAssignedDate = DateTime.Today;
            vm.NewHomeworkDueDate = DateTime.Today.AddDays(3);
            vm.AddCommand.Execute(null);

            Assert.Equal(6, vm.Homeworks.Count);
            Assert.Equal(1, changed);
            Assert.Equal(string.Empty, vm.NewHomeworkTitle);

            var added = vm.Homeworks.Single(homework => homework.Title == "Подготовить доклад");
            Assert.Equal(DateTime.Today, added.StartDate);
            Assert.Equal(DateTime.Today.AddDays(3), added.PutDate);
            Assert.Equal("Экономика отрасли", added.Subject?.Name);
            Assert.Equal("Задание «Подготовить доклад» добавлено.", statuses.Last());
        }

        [Fact]
        public void AddCommand_WithoutSubjectOrTitle_ReportsStatus()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.AddCommand.Execute(null);
            Assert.Equal("Выберите предмет для задания", statuses.Last());

            vm.NewHomeworkSubject = vm.Subjects[0];
            vm.AddCommand.Execute(null);
            Assert.Equal("Введите название задания", statuses.Last());
            Assert.Equal(5, db.Service.GetHomeworks().Count);
        }

        [Fact]
        public void ToggleSubmittedCommand_MarksHomeworkAndRefreshesList()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var debtsBefore = db.Service.CountDebts();
            var overdue = vm.Homeworks.First(homework => homework.IsOverdue);

            vm.ToggleSubmittedCommand.Execute(overdue);

            Assert.Equal(1, changed);
            Assert.Equal(debtsBefore - 1, db.Service.CountDebts());
            Assert.DoesNotContain(vm.Homeworks, homework => homework.Id == overdue.Id && !homework.IsSub);
            Assert.Equal($"Задание «{overdue.Title}» отмечено сданным", statuses.Last());

            vm.ShowOnlyDebts = true;
            Assert.DoesNotContain(vm.Homeworks, homework => homework.Id == overdue.Id);
        }

        [Fact]
        public void ToggleSubmittedCommand_WithNullParameter_DoesNothing()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);
            var changed = 0;
            vm.Changed += () => changed++;

            vm.ToggleSubmittedCommand.Execute(null);

            Assert.Equal(0, changed);
            Assert.Equal(5, vm.Homeworks.Count);
        }

        [Fact]
        public void LoadSubjects_PicksUpNewSubject()
        {
            using var db = new TestDatabase();
            var vm = new HomeworkViewModel(db.Service);
            db.Service.AddSubject("Информатика");

            vm.LoadSubjects();

            Assert.Equal(9, vm.Subjects.Count);
            Assert.Contains(vm.Subjects, subject => subject.Name == "Информатика");
        }
    }
}
