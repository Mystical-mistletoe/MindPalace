using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Расписание»: недели, дни, дробные пары,
    /// форму пары и команды добавления, сохранения, заметок и домашних заданий.
    /// </summary>
    public class ScheduleViewModelTests
    {
        [Fact]
        public void Constructor_LoadsWeeksDaysAndDecimalPairs()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);

            Assert.Single(vm.Weeks);
            Assert.NotNull(vm.SelectedWeek);
            Assert.Equal(8, vm.Subjects.Count);
            Assert.Equal(7, vm.ScheduleDays.Count);
            Assert.Equal(Enum.GetValues<DayOfWeek>().Length, vm.ScheduleDays.Select(day => day.Day).Distinct().Count());

            // Демонстрационная неделя начинается с текущего понедельника,
            // поэтому выбран сегодняшний день недели.
            Assert.Equal(DateTime.Today.DayOfWeek, vm.SelectedDay);
            Assert.Contains(DayNames.Get(DateTime.Today.DayOfWeek), vm.SelectedDayHeader);
            Assert.StartsWith("Неделя 1", vm.SelectedWeekCaption);

            var monday = vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Monday);
            Assert.Equal(4, monday.Pairs.Count);
            Assert.Empty(vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Sunday).Pairs);

            var rov = monday.Pairs.Single(pair => pair.PairNumber == 3.5m);
            Assert.Equal("3–4", rov.PairText);
            Assert.Equal("13:45–14:15", rov.TimeText);
            Assert.Equal("РОВ", rov.SubjectName);
            Assert.Equal("ОК-207", rov.Room);
            Assert.Equal("Пара 3–4 · РОВ", rov.Title);
            Assert.Equal("13:45–14:15 · ауд. ОК-207", rov.TimeAndRoom);
        }

        [Fact]
        public void SelectDay_HighlightsOnlyOneDayAndUpdatesHeader()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);

            vm.SelectDay(DayOfWeek.Wednesday);

            Assert.Equal(DayOfWeek.Wednesday, vm.SelectedDay);
            Assert.StartsWith("Среда", vm.SelectedDayHeader);
            Assert.Single(vm.ScheduleDays, day => day.IsSelected);
            Assert.True(vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Wednesday).IsSelected);
        }

        [Fact]
        public void SelectDayCommand_WritesStatusMessage()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            string? status = null;
            vm.StatusChanged += message => status = message;
            var wednesday = vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Wednesday);

            vm.SelectDayCommand.Execute(wednesday);

            Assert.Equal(DayOfWeek.Wednesday, vm.SelectedDay);
            Assert.NotNull(status);
            Assert.StartsWith("Выбран день: Среда", status);
        }

        [Fact]
        public void SelectPair_FillsFormFromDecimalPair()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var pair = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Monday)
                .Pairs.Single(item => item.PairNumber == 3.5m);

            vm.SelectPair(pair);

            Assert.Same(pair, vm.SelectedPair);
            Assert.Equal("3.5", vm.PairNumberText);
            Assert.Equal("ОК-207", vm.EditRoom);
            Assert.Equal("РОВ", vm.SelectedSubject?.Name);
            Assert.Equal(DayOfWeek.Monday, vm.SelectedDay);
            Assert.Contains("пара № 3–4", vm.SelectedPairName);
            Assert.Contains("РОВ", vm.SelectedPairName);
        }

        [Fact]
        public void AddItemCommand_AddsDecimalPairFromForm()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            var pairsChanged = 0;
            vm.StatusChanged += statuses.Add;
            vm.PairsChanged += () => pairsChanged++;

            vm.SelectDay(DayOfWeek.Sunday);
            vm.PairNumberText = "0,5";
            vm.SelectedSubject = vm.Subjects.Single(subject => subject.Name == "РОВ");
            vm.EditRoom = "ОК-101";
            vm.AddItemCommand.Execute(null);

            var added = Assert.Single(vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Sunday).Pairs);
            Assert.Equal(0.5m, added.PairNumber);
            Assert.Equal("0–1", added.PairText);
            Assert.Equal("РОВ", added.SubjectName);
            Assert.Equal("ОК-101", added.Room);
            Assert.Equal(1, pairsChanged);
            Assert.Null(vm.SelectedPair);
            Assert.Equal("Пара добавлена.", statuses.Last());
            Assert.Equal(20, db.Service.GetScheduleItems(vm.SelectedWeek!.Id).Count);
        }

        [Fact]
        public void AddItemCommand_UsesCommonBellForWholeNumber()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);

            vm.SelectDay(DayOfWeek.Sunday);
            vm.PairNumberText = "1";
            vm.SelectedSubject = vm.Subjects.Single(subject => subject.Name == "Экономика отрасли");
            vm.AddItemCommand.Execute(null);

            var added = Assert.Single(vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Sunday).Pairs);
            Assert.Equal("1", added.PairText);
            Assert.Equal("08:30–10:00", added.TimeText);
            Assert.Equal(string.Empty, added.Room);
        }

        [Fact]
        public void SaveItemCommand_UpdatesSelectedPair()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            var pairsChanged = 0;
            vm.StatusChanged += statuses.Add;
            vm.PairsChanged += () => pairsChanged++;

            var pair = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 4m);
            vm.SelectPair(pair);
            vm.PairNumberText = "4.5";
            vm.SelectedSubject = vm.Subjects.Single(subject => subject.Name == "РОВ");
            vm.EditRoom = "ОК-777";

            vm.SaveItemCommand.Execute(null);

            var updated = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.Id == pair.Id);
            Assert.Equal(4.5m, updated.PairNumber);
            Assert.Equal("4–5", updated.PairText);
            Assert.Equal("РОВ", updated.SubjectName);
            Assert.Equal("ОК-777", updated.Room);
            Assert.Equal(1, pairsChanged);
            Assert.Null(vm.SelectedPair);
            Assert.Equal("Изменения сохранены", statuses.Last());
        }

        [Fact]
        public void SaveItemCommand_AddsNewPairWhenNothingSelected()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.SelectDay(DayOfWeek.Sunday);
            vm.PairNumberText = "1";
            vm.SelectedSubject = vm.Subjects.Single(subject => subject.Name == "Экономика отрасли");
            vm.EditRoom = "ОК-302";
            vm.SaveItemCommand.Execute(null);

            var added = Assert.Single(vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Sunday).Pairs);
            Assert.Equal("Экономика отрасли", added.SubjectName);
            Assert.Equal("ОК-302", added.Room);
            Assert.Equal("Пара добавлена", statuses.Last());
        }

        [Fact]
        public void AddNextWeekCommand_AddsNextWeekAndSwitchesToIt()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;
            var firstWeek = vm.SelectedWeek!;
            var weekChanged = 0;
            vm.WeekChanged += () => weekChanged++;

            vm.AddNextWeekCommand.Execute(null);

            Assert.Equal(2, vm.Weeks.Count);
            Assert.Equal(2, vm.SelectedWeek!.Number);
            Assert.Equal(firstWeek.StartDate.AddDays(7), vm.SelectedWeek.StartDate);
            Assert.Equal(1, weekChanged);
            Assert.Equal(DayOfWeek.Monday, vm.SelectedDay);
            Assert.All(vm.ScheduleDays, day => Assert.Empty(day.Pairs));
            Assert.Contains("Неделя 2", statuses.Last());
        }

        [Fact]
        public void WeekNavigation_MovesBetweenWeeksAndStopsAtEdges()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.PreviousWeekCommand.Execute(null);
            Assert.Equal(1, vm.SelectedWeek!.Number);
            Assert.Equal("Других недель в расписании нет", statuses.Last());

            vm.AddNextWeekCommand.Execute(null);
            vm.NextWeekCommand.Execute(null);
            Assert.Equal(2, vm.SelectedWeek!.Number);
            Assert.Equal("Других недель в расписании нет", statuses.Last());

            vm.PreviousWeekCommand.Execute(null);
            Assert.Equal(1, vm.SelectedWeek!.Number);
            Assert.Equal(4, vm.ScheduleDays.Single(day => day.Day == DayOfWeek.Monday).Pairs.Count);
        }

        [Fact]
        public void LoadSubjects_PicksUpNewSubject()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            db.Service.AddSubject("Алгебра");

            vm.LoadSubjects();

            Assert.Equal(9, vm.Subjects.Count);
            Assert.Contains(vm.Subjects, subject => subject.Name == "Алгебра");
        }

        [Fact]
        public void AddNoteToPairCommand_CreatesLinkedNoteAndRequestsOpen()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            int? openedNoteId = null;
            var notesChanged = 0;
            vm.StatusChanged += statuses.Add;
            vm.OpenNoteRequested += id => openedNoteId = id;
            vm.NotesChanged += () => notesChanged++;
            var pair = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Wednesday)
                .Pairs.First(item => item.PairNumber == 4m);

            vm.AddNoteToPairCommand.Execute(pair);

            Assert.NotNull(openedNoteId);
            var note = db.Service.GetNotes().Single(item => item.Id == openedNoteId);
            Assert.Equal("Заметка к паре № 4", note.Title);
            Assert.Equal(pair.Id, note.ScheduleItemId);
            Assert.Equal(pair.SubjectId, note.SubjectId);
            Assert.Equal(1, notesChanged);
            Assert.Equal(6, db.Service.GetNotes().Count);

            var refreshed = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Wednesday)
                .Pairs.Single(item => item.Id == pair.Id);
            Assert.Single(refreshed.Notes);
            Assert.True(refreshed.HasNotes);
            Assert.Contains("Заметка добавлена", statuses.Last());
        }

        [Fact]
        public void AddHomeworkCommand_CreatesHomeworkForSelectedPair()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            var homeworksChanged = 0;
            vm.StatusChanged += statuses.Add;
            vm.HomeworksChanged += () => homeworksChanged++;
            var pair = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 3m);

            vm.SelectPair(pair);
            vm.NewHomeworkTitle = "Принести спортивную форму";
            vm.AddHomeworkCommand.Execute(null);

            Assert.Equal(1, homeworksChanged);
            Assert.Equal(string.Empty, vm.NewHomeworkTitle);

            var homework = db.Service.GetHomeworks().Single(item => item.Title == "Принести спортивную форму");
            Assert.Equal(pair.Id, homework.PutScheduleItemId);
            Assert.Equal(pair.SubjectId, homework.SubjectId);
            Assert.Equal(6, db.Service.GetHomeworks().Count);

            var card = vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.Id == pair.Id);
            Assert.True(card.HasHomework);
            Assert.Contains("Принести спортивную форму", card.HomeworkText);
            Assert.Contains("добавлено", statuses.Last());
        }

        [Fact]
        public void AddHomeworkCommand_WithoutPairOrTitle_ReportsStatus()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.AddHomeworkCommand.Execute(null);
            Assert.Equal("Выберите пару в расписании", statuses.Last());

            vm.SelectPair(vm.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 3m));
            vm.NewHomeworkTitle = "   ";
            vm.AddHomeworkCommand.Execute(null);
            Assert.Equal("Введите название задания", statuses.Last());
            Assert.Equal(5, db.Service.GetHomeworks().Count);
        }

        [Fact]
        public void OpenNoteCommand_RaisesOpenNoteRequested()
        {
            using var db = new TestDatabase();
            var vm = new ScheduleViewModel(db.Service);
            int? requestedId = null;
            vm.OpenNoteRequested += id => requestedId = id;
            var note = db.Service.GetNotes().First();

            vm.OpenNoteCommand.Execute(note);

            Assert.Equal(note.Id, requestedId);
        }
    }
}
