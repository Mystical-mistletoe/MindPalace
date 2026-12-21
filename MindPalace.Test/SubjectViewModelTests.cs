using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Предметы»: статистику пар и тип итогового испытания.
    /// </summary>
    public class SubjectViewModelTests
    {
        [Fact]
        public void Constructor_LoadsSubjectsStatsAndExamTypes()
        {
            using var db = new TestDatabase();
            var vm = new SubjectViewModel(db.Service);

            Assert.Equal(8, vm.Subjects.Count);
            Assert.Equal(8, vm.SubjectStats.Count);
            Assert.Equal(4, vm.ExamTypes.Count);

            var programming = vm.SubjectStats.Single(stat => stat.Name == "МДК 01.01 Разработка программных модулей");
            Assert.Equal(8, programming.TotalPairs);
            var expectedHeld = db.Service.GetAllScheduleItems()
                .Count(item => item.SubjectId == programming.Subject.Id && item.GetDate().Date <= DateTime.Today);
            Assert.Equal(expectedHeld, programming.HeldPairs);
            Assert.Equal(8 - expectedHeld, programming.RemainingPairs);
            Assert.Equal("Экзамен", programming.ExamTypeText);
            Assert.Equal("—", programming.TotalHoursText);

            var rov = vm.SubjectStats.Single(stat => stat.Name == "РОВ");
            Assert.Equal(1, rov.TotalPairs);
            Assert.Equal(1, rov.HeldPairs);
            Assert.Equal(0, rov.RemainingPairs);
            Assert.Equal("Не указан", rov.ExamTypeText);
            Assert.Null(vm.SelectedSubjectStat);
            Assert.Null(vm.SelectedExamType);
            Assert.Equal(string.Empty, vm.TotalHoursText);
        }

        [Fact]
        public void AddCommand_AddsSubjectAndRaisesEvent()
        {
            using var db = new TestDatabase();
            var vm = new SubjectViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.SubjectsChanged += () => changed++;

            vm.NewSubjectName = "Алгебра";
            vm.AddCommand.Execute(null);

            Assert.Equal(9, vm.Subjects.Count);
            Assert.Equal(9, vm.SubjectStats.Count);
            Assert.Equal(1, changed);
            Assert.Equal(string.Empty, vm.NewSubjectName);
            Assert.Contains(vm.Subjects, subject => subject.Name == "Алгебра");
            Assert.Equal(0, vm.SubjectStats.Single(stat => stat.Name == "Алгебра").TotalPairs);
            Assert.Null(vm.SelectedSubjectStat);
            Assert.Equal("Предмет «Алгебра» добавлен", statuses.Last());
        }

        [Fact]
        public void SelectingRow_LoadsSettingsAndSaveCommandUpdatesExamTypeAndHours()
        {
            using var db = new TestDatabase();
            var vm = new SubjectViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.SubjectsChanged += () => changed++;

            vm.SelectedSubjectStat = vm.SubjectStats.Single(stat => stat.Name == "РОВ");
            Assert.Equal(ExamType.None, vm.SelectedExamType?.Value);
            Assert.Equal(string.Empty, vm.TotalHoursText);

            vm.SelectedExamType = vm.ExamTypes.Single(option => option.Value == ExamType.Exam);
            vm.TotalHoursText = "72";
            vm.SaveCommand.Execute(null);

            var stored = db.Service.GetSubjects().Single(subject => subject.Name == "РОВ");
            Assert.Equal(ExamType.Exam, stored.ExamType);
            Assert.Equal(72, stored.TotalHours);
            var stat = vm.SubjectStats.Single(item => item.Name == "РОВ");
            Assert.Equal("Экзамен", stat.ExamTypeText);
            Assert.Equal("72", stat.TotalHoursText);
            Assert.Null(vm.SelectedSubjectStat);
            Assert.Equal("Данные предмета сохранены", statuses.Last());
            Assert.Equal(1, changed);
        }

        [Fact]
        public void SelectingRow_LoadsStoredTotalHoursAndEmptyFieldSavesZero()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var subject = service.GetSubjects().Single(item => item.Name == "РОВ");
            service.UpdateSubject(subject.Id, ExamType.Zachet, 54);
            var vm = new SubjectViewModel(service);

            vm.SelectedSubjectStat = vm.SubjectStats.Single(stat => stat.Name == "РОВ");
            Assert.Equal("54", vm.TotalHoursText);
            Assert.Equal("54", vm.SelectedSubjectStat!.TotalHoursText);
            Assert.Equal(ExamType.Zachet, vm.SelectedExamType?.Value);

            vm.TotalHoursText = "  ";
            vm.SaveCommand.Execute(null);

            Assert.Equal(0, service.GetSubjects().Single(item => item.Id == subject.Id).TotalHours);
            Assert.Equal("—", vm.SubjectStats.Single(item => item.Name == "РОВ").TotalHoursText);
        }

        [Fact]
        public void SaveCommand_WithoutSelection_ReportsStatus()
        {
            using var db = new TestDatabase();
            var vm = new SubjectViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.SaveCommand.Execute(null);

            Assert.Equal("Выберите предмет в таблице", statuses.Last());
        }

        [Fact]
        public void ReloadStats_RecalculatesTotalAndHeldPairs()
        {
            using var db = new TestDatabase();
            var vm = new SubjectViewModel(db.Service);
            var subject = db.Service.GetSubjects().Single(item => item.Name == "РОВ");
            var nextWeek = db.Service.AddWeek(2, db.Service.GetWeeks().Single().StartDate.AddDays(7));

            db.Service.AddScheduleItem(nextWeek.Id, subject.Id, DayOfWeek.Monday, 1m, "ОК-1");
            vm.ReloadStats();

            var stat = vm.SubjectStats.Single(item => item.Name == "РОВ");
            Assert.Equal(2, stat.TotalPairs);
            Assert.Equal(1, stat.HeldPairs);
            Assert.Equal(1, stat.RemainingPairs);
        }
    }
}
