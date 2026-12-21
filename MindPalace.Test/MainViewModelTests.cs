using Microsoft.Data.Sqlite;
using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет главную модель окна: связь отдельных моделей вкладок,
    /// обновление строки состояния и сохранение данных после перезапуска.
    /// </summary>
    public class MainViewModelTests
    {
        [Fact]
        public void Constructor_CreatesSectionViewModelsAndFillsStatusBar()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var vm = new MainViewModel(service);

            Assert.NotNull(vm.Schedule);
            Assert.NotNull(vm.Weeks);
            Assert.NotNull(vm.Notes);
            Assert.NotNull(vm.Tasks);
            Assert.NotNull(vm.Subjects);
            Assert.NotNull(vm.Bells);
            Assert.NotNull(vm.Homeworks);

            Assert.Equal("Готово", vm.StatusText);
            Assert.Equal(0, vm.SelectedTabIndex);
            Assert.Equal(
                $"Заметок: 5 * Задач: {service.CountTasks()} * Долгов: {service.CountDebts()}",
                vm.StatsText);
            Assert.Equal(5, vm.Notes.NoteItems.Count);
            Assert.Equal(service.CountTasks(), vm.Tasks.Tasks.Sum(RootCount));
        }

        [Fact]
        public void MenuCommands_SwitchTabs()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);

            vm.ShowWeeksCommand.Execute(null);
            Assert.Equal(1, vm.SelectedTabIndex);
            vm.ShowNotesCommand.Execute(null);
            Assert.Equal(2, vm.SelectedTabIndex);
            vm.ShowTasksCommand.Execute(null);
            Assert.Equal(3, vm.SelectedTabIndex);
            vm.ShowSubjectsCommand.Execute(null);
            Assert.Equal(4, vm.SelectedTabIndex);
            vm.ShowBellsCommand.Execute(null);
            Assert.Equal(5, vm.SelectedTabIndex);
            vm.ShowHomeworksCommand.Execute(null);
            Assert.Equal(6, vm.SelectedTabIndex);
            vm.ShowScheduleCommand.Execute(null);
            Assert.Equal(0, vm.SelectedTabIndex);
        }

        [Fact]
        public void StatusMessages_FromSectionViewModelsReachMainWindow()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);

            var wednesday = vm.Schedule.ScheduleDays.Single(day => day.Day == DayOfWeek.Wednesday);
            vm.Schedule.SelectDayCommand.Execute(wednesday);
            Assert.StartsWith("Выбран день: Среда", vm.StatusText);

            var thursday = vm.Weeks.WeekGridDays.Single(header => header.Day == DayOfWeek.Thursday);
            vm.Weeks.SelectWeekDayCommand.Execute(thursday);
            Assert.Equal($"Выбран день: {thursday.Header}.", vm.StatusText);
            Assert.Equal(DayOfWeek.Thursday, vm.Schedule.SelectedDay);
        }

        [Fact]
        public void WeekCellEdit_UpdatesScheduleCardsSubjectStatsAndNoteOptions()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            vm.Schedule.SelectDay(DayOfWeek.Monday);

            var cell = vm.Weeks.WeekGrid
                .Single(row => row.PairNumber == 1m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            cell.SelectedChoice = vm.Weeks.SubjectChoices.Single(choice => choice.Name == "Экономика отрасли");

            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Monday)
                .Pairs.Single(pair => pair.PairNumber == 1m);
            Assert.Equal("Экономика отрасли", card.SubjectName);
            Assert.Equal("08:30–10:00", card.TimeText);
            Assert.Equal(4, vm.Subjects.SubjectStats.Single(stat => stat.Name == "Экономика отрасли").TotalPairs);
            Assert.Equal(21, vm.Notes.NotePairOptions.Count);
            Assert.Equal("Понедельник: пара 1 — Экономика отрасли", vm.StatusText);

            var deleteCell = vm.Weeks.WeekGrid
                .Single(row => row.PairNumber == 1m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            deleteCell.SelectedChoice = vm.Weeks.SubjectChoices[0];

            Assert.DoesNotContain(
                vm.Schedule.ScheduleDays.Single(day => day.Day == DayOfWeek.Monday).Pairs,
                pair => pair.PairNumber == 1m);
            Assert.Equal(3, vm.Subjects.SubjectStats.Single(stat => stat.Name == "Экономика отрасли").TotalPairs);
            Assert.Equal(20, vm.Notes.NotePairOptions.Count);
        }

        [Fact]
        public void ScheduleFormCommand_AddsDecimalPairAndRefreshesOtherTabs()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);

            vm.Schedule.SelectDay(DayOfWeek.Sunday);
            vm.Schedule.PairNumberText = "3,5";
            vm.Schedule.SelectedSubject = vm.Schedule.Subjects.Single(subject => subject.Name == "РОВ");
            vm.Schedule.EditRoom = "ОК-207";
            vm.Schedule.AddItemCommand.Execute(null);

            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Sunday)
                .Pairs.Single();
            Assert.Equal(3.5m, card.PairNumber);
            Assert.Equal("3–4", card.PairText);
            Assert.Equal("ОК-207", card.Room);
            Assert.Contains("добавлена", vm.StatusText);

            var gridCell = vm.Weeks.WeekGrid
                .Single(row => row.PairNumber == 3.5m)
                .Cells.Single(item => item.Day == DayOfWeek.Sunday);
            Assert.Equal("РОВ", gridCell.SelectedChoice?.Name);
            Assert.Equal("ОК-207", gridCell.RoomText);
            Assert.Equal(2, vm.Subjects.SubjectStats.Single(stat => stat.Name == "РОВ").TotalPairs);
            Assert.Equal(21, vm.Notes.NotePairOptions.Count);
        }

        [Fact]
        public void AddingSubject_UpdatesAllSectionLists()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);

            vm.Subjects.NewSubjectName = "Алгебра";
            vm.Subjects.AddCommand.Execute(null);

            Assert.Contains(vm.Schedule.Subjects, subject => subject.Name == "Алгебра");
            Assert.Contains(vm.Weeks.SubjectChoices, choice => choice.Name == "Алгебра");
            Assert.Contains(vm.Notes.Subjects, subject => subject.Name == "Алгебра");
            Assert.Contains(vm.Tasks.Subjects, subject => subject.Name == "Алгебра");
            Assert.Contains(vm.Homeworks.Subjects, subject => subject.Name == "Алгебра");
            Assert.Equal("Предмет «Алгебра» добавлен", vm.StatusText);
        }

        [Fact]
        public void SavingSubjectSettings_RefreshesSubjectListsInOtherTabs()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);

            vm.Subjects.SelectedSubjectStat = vm.Subjects.SubjectStats.Single(stat => stat.Name == "РОВ");
            vm.Subjects.SelectedExamType = vm.Subjects.ExamTypes.Single(option => option.Value == ExamType.Exam);
            vm.Subjects.TotalHoursText = "72";
            vm.Subjects.SaveCommand.Execute(null);

            var subject = vm.Schedule.Subjects.Single(item => item.Name == "РОВ");
            Assert.Equal(ExamType.Exam, subject.ExamType);
            Assert.Equal(72, subject.TotalHours);
            Assert.Equal(72, vm.Tasks.Subjects.Single(item => item.Name == "РОВ").TotalHours);
            Assert.Equal("Данные предмета сохранены", vm.StatusText);
        }

        [Fact]
        public void AddingBell_UpdatesScheduleCardsAndWeekGridTimes()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            vm.Bells.BellDay = DayOfWeek.Sunday;
            vm.Bells.BellPairNumber = "3,5";
            vm.Bells.BellStart = "11:00";
            vm.Bells.BellEnd = "11:45";

            vm.Bells.AddCommand.Execute(null);

            Assert.Equal("Звонок добавлен.", vm.StatusText);
            var cell = vm.Weeks.WeekGrid
                .Single(row => row.PairNumber == 3.5m)
                .Cells.Single(item => item.Day == DayOfWeek.Sunday);
            Assert.Equal("11:00–11:45", cell.TimeText);

            vm.Schedule.SelectDay(DayOfWeek.Sunday);
            vm.Schedule.PairNumberText = "3,5";
            vm.Schedule.SelectedSubject = vm.Schedule.Subjects.Single(subject => subject.Name == "РОВ");
            vm.Schedule.AddItemCommand.Execute(null);

            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Sunday)
                .Pairs.Single();
            Assert.Equal("11:00–11:45", card.TimeText);
        }

        [Fact]
        public void ScheduleAddHomework_UpdatesHomeworksTabAndCards()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            var pair = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 3m);

            vm.Schedule.SelectPair(pair);
            vm.Schedule.NewHomeworkTitle = "Принести спортивную форму";
            vm.Schedule.AddHomeworkCommand.Execute(null);

            Assert.Contains(vm.Homeworks.Homeworks, homework => homework.Title == "Принести спортивную форму");
            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.Id == pair.Id);
            Assert.True(card.HasHomework);
            Assert.Contains("Принести спортивную форму", card.HomeworkText);
            Assert.Contains("добавлено", vm.StatusText);
            Assert.Contains($"Долгов: {db.Service.CountDebts()}", vm.StatsText);
        }

        [Fact]
        public void ScheduleAddNote_OpensNotesTabWithNewNote()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            var pair = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Wednesday)
                .Pairs.First(item => item.PairNumber == 4m);

            vm.Schedule.AddNoteToPairCommand.Execute(pair);

            Assert.Equal(2, vm.SelectedTabIndex);
            Assert.Equal(6, vm.Notes.NoteItems.Count);
            Assert.NotNull(vm.Notes.SelectedNote);
            Assert.Equal(pair.Id, vm.Notes.SelectedNote!.ScheduleItemId);
            Assert.Equal("Заметка к паре 4", vm.Notes.SelectedNote.Title);
            Assert.StartsWith("Заметок: 6", vm.StatsText);

            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Wednesday)
                .Pairs.Single(item => item.Id == pair.Id);
            Assert.Single(card.Notes);
            Assert.True(card.HasNotes);
        }

        [Fact]
        public void SavingNote_RefreshesScheduleCards()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            var pair = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 4m);

            vm.Notes.AddCommand.Execute(null);
            vm.Notes.SelectedNote!.Title = "Конспект по паре";
            vm.Notes.SelectedNotePairOption = vm.Notes.NotePairOptions.Single(option => option.Id == pair.Id);
            vm.Notes.SaveCommand.Execute(null);

            var card = vm.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.Id == pair.Id);
            var note = Assert.Single(card.Notes);
            Assert.Equal("Конспект по паре", note.Title);
            Assert.Equal("Заметка сохранена", vm.StatusText);
        }

        [Fact]
        public void BrowsingTrash_KeepsActiveNotesCounterInStatusBar()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            vm.Notes.SelectedNoteItem = vm.Notes.NoteItems.First();

            vm.Notes.DeleteCommand.Execute(null);

            Assert.StartsWith("Заметок: 4", vm.StatsText);
            Assert.Single(db.Service.GetDeletedNotes());

            vm.Notes.ShowDeleted = true;

            Assert.Single(vm.Notes.NoteItems);
            Assert.StartsWith("Заметок: 4", vm.StatsText);

            vm.Notes.RestoreNoteCommand.Execute(null);

            Assert.Equal(5, vm.Notes.NoteItems.Count);
            Assert.StartsWith("Заметок: 5", vm.StatsText);
        }

        [Fact]
        public void MarkingHomeworkSubmitted_UpdatesStatusBarCounts()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var vm = new MainViewModel(service);
            var debtsBefore = service.CountDebts();
            var overdue = vm.Homeworks.Homeworks.First(homework => homework.IsOverdue);

            vm.Homeworks.ToggleSubmittedCommand.Execute(overdue);

            Assert.Equal(debtsBefore - 1, service.CountDebts());
            Assert.Contains($"Долгов: {debtsBefore - 1}", vm.StatsText);
            Assert.Equal($"Задание «{overdue.Title}» отмечено сданным", vm.StatusText);
            Assert.DoesNotContain(vm.Homeworks.Homeworks, homework => homework.Id == overdue.Id && !homework.IsSub);
        }

        [Fact]
        public void AddWeek_ReloadsWeekGridAndNotePairOptions()
        {
            using var db = new TestDatabase();
            var vm = new MainViewModel(db.Service);
            vm.Notes.SelectedNoteItem = vm.Notes.NoteItems.First(item => item.GroupName == NoteListItem.NoPairGroup);

            vm.Schedule.AddNextWeekCommand.Execute(null);

            Assert.Equal(2, vm.Schedule.Weeks.Count);
            Assert.Equal(2, vm.Schedule.SelectedWeek!.Number);
            Assert.StartsWith("Неделя 2", vm.Schedule.SelectedWeekCaption);
            Assert.All(
                vm.Schedule.ScheduleDays,
                day => Assert.Empty(day.Pairs));
            Assert.All(
                vm.Weeks.WeekGrid.SelectMany(row => row.Cells),
                cell => Assert.Equal("(нет пары)", cell.SelectedChoice?.Name));
            var emptyWeekOption = Assert.Single(vm.Notes.NotePairOptions);
            Assert.Equal("(без пары)", emptyWeekOption.Name);

            vm.Schedule.PreviousWeekCommand.Execute(null);

            Assert.Equal(1, vm.Schedule.SelectedWeek!.Number);
            Assert.Equal(19, vm.Schedule.ScheduleDays.Sum(day => day.Pairs.Count));
            Assert.Equal(20, vm.Notes.NotePairOptions.Count);
            Assert.Equal(
                "РОВ",
                vm.Weeks.WeekGrid
                    .Single(row => row.PairNumber == 3.5m)
                    .Cells.Single(cell => cell.Day == DayOfWeek.Monday)
                    .SelectedChoice?.Name);
        }

        [Fact]
        public void Changes_AreRestoredAfterRestart()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var first = new MainViewModel(service);

            // Предмет и пара на воскресенье в первой неделе.
            first.Subjects.NewSubjectName = "Базы данных";
            first.Subjects.AddCommand.Execute(null);
            first.Schedule.SelectDay(DayOfWeek.Sunday);
            first.Schedule.PairNumberText = "4";
            first.Schedule.SelectedSubject = first.Schedule.Subjects.Single(subject => subject.Name == "Базы данных");
            first.Schedule.EditRoom = "ОК-500";
            first.Schedule.AddItemCommand.Execute(null);

            // Вторая неделя.
            first.Schedule.AddNextWeekCommand.Execute(null);

            // Звонок для воскресенья.
            first.Bells.BellDay = DayOfWeek.Sunday;
            first.Bells.BellPairNumber = "4";
            first.Bells.BellStart = "14:00";
            first.Bells.BellEnd = "15:30";
            first.Bells.AddCommand.Execute(null);

            // Задача и домашнее задание по новому предмету.
            first.Tasks.NewTaskTitle = "Подготовиться к зачёту";
            first.Tasks.NewTaskSubject = first.Tasks.Subjects.Single(subject => subject.Name == "Базы данных");
            first.Tasks.AddCommand.Execute(null);
            first.Homeworks.NewHomeworkSubject = first.Homeworks.Subjects.Single(subject => subject.Name == "Базы данных");
            first.Homeworks.NewHomeworkTitle = "Лабораторная работа";
            first.Homeworks.NewHomeworkDueDate = DateTime.Today.AddDays(4);
            first.Homeworks.AddCommand.Execute(null);

            // Заметка с текстом.
            first.Notes.AddCommand.Execute(null);
            first.Notes.SelectedNote!.Title = "Сохраненная заметка";
            first.Notes.SelectedNote.Content = "Текст после перезапуска";
            first.Notes.SaveCommand.Execute(null);

            // «Перезапуск»: новые модели читают ту же базу данных.
            SqliteConnection.ClearAllPools();
            var second = new MainViewModel(service);

            Assert.Equal(9, second.Subjects.Subjects.Count);
            Assert.Contains(second.Subjects.Subjects, subject => subject.Name == "Базы данных");
            Assert.Equal(2, second.Schedule.Weeks.Count);

            var sundayPair = second.Schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Sunday)
                .Pairs.Single();
            Assert.Equal("Базы данных", sundayPair.SubjectName);
            Assert.Equal("14:00–15:30", sundayPair.TimeText);
            Assert.Equal("ОК-500", sundayPair.Room);

            Assert.Equal(3, second.Tasks.Tasks.Count);
            Assert.Contains(second.Tasks.Tasks, task => task.Title == "Подготовиться к зачету");
            Assert.Contains(second.Homeworks.Homeworks, homework => homework.Title == "Лабораторная работа");
            Assert.Contains(second.Bells.Bells, bell => bell.DayOfWeek == DayOfWeek.Sunday && bell.PairNumber == 4m);

            Assert.Equal(6, second.Notes.NoteItems.Count);
            var savedNote = second.Notes.NoteItems.Single(item => item.Title == "Сохраненная заметка");
            Assert.Equal("Текст после перезапуска", savedNote.Note.Content);

            // Сетка недели тоже строится по сохраненным данным.
            var sundayCell = second.Weeks.WeekGrid
                .Single(row => row.PairNumber == 4m)
                .Cells.Single(cell => cell.Day == DayOfWeek.Sunday);
            Assert.Equal("Базы данных", sundayCell.SelectedChoice?.Name);
            Assert.Equal("14:00–15:30", sundayCell.TimeText);
            Assert.Equal("ОК-500", sundayCell.RoomText);
        }

        private static int RootCount(TaskComponent task)
        {
            return 1 + task.Children.Sum(RootCount);
        }
    }
}
