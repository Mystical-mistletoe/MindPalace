using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Заполнить неделю»: быструю сетку «пары × дни»,
    /// выбор дня и пары, сохранение предмета прямо в ячейке.
    /// </summary>
    public class WeekViewModelTests
    {
        [Fact]
        public void Constructor_BuildsGridWithDecimalRowsAndSubjectChoices()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);

            Assert.Equal(7, week.WeekGridDays.Count);
            Assert.Equal(
                $"Пн {schedule.SelectedWeek!.GetDate(DayOfWeek.Monday):dd.MM}",
                week.WeekGridDays[0].Header);
            Assert.Single(week.WeekGridDays, header => header.IsSelected);
            Assert.Equal(schedule.SelectedDay, week.WeekGridDays.Single(header => header.IsSelected).Day);

            var numbers = week.WeekGrid.Select(row => row.PairNumber).ToList();
            Assert.Equal(new[] { 1m, 2m, 3m, 3.5m, 4m, 5m, 6m, 7m, 8m }, numbers);
            Assert.All(week.WeekGrid, row => Assert.Equal(7, row.Cells.Count));

            var rovRow = week.WeekGrid.Single(row => row.PairNumber == 3.5m);
            Assert.Equal("3–4", rovRow.PairText);
            Assert.Equal("3–4 пара", rovRow.Title);

            var cell = rovRow.Cells.Single(item => item.Day == DayOfWeek.Monday);
            Assert.Equal("РОВ", cell.SelectedChoice?.Name);
            Assert.Equal("13:45–14:15", cell.TimeText);
            Assert.Equal("ОК-207", cell.RoomText);
            Assert.Contains("13:45–14:15", cell.ToolTip);
            Assert.Contains("ауд. ОК-207", cell.ToolTip);

            Assert.Equal("(нет пары)", week.SubjectChoices[0].Name);
            Assert.Equal(9, week.SubjectChoices.Count);

            var emptyCell = week.WeekGrid
                .Single(row => row.PairNumber == 1m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            Assert.Equal("(нет пары)", emptyCell.SelectedChoice?.Name);
            Assert.Equal("08:30–10:00", emptyCell.TimeText);
        }

        [Fact]
        public void SelectWeekDayCommand_ChangesSharedSelectedDay()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);
            string? status = null;
            week.StatusChanged += message => status = message;

            var header = week.WeekGridDays.Single(item => item.Day == DayOfWeek.Wednesday);
            week.SelectWeekDayCommand.Execute(header);

            Assert.Equal(DayOfWeek.Wednesday, schedule.SelectedDay);
            Assert.True(week.WeekGridDays.Single(item => item.Day == DayOfWeek.Wednesday).IsSelected);
            Assert.Single(week.WeekGridDays, item => item.IsSelected);
            Assert.Equal($"Выбран день: {header.Header}.", status);
        }

        [Fact]
        public void SelectWeekPairCommand_LoadsExistingPairIntoForm()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);
            schedule.SelectDay(DayOfWeek.Friday);

            var row = week.WeekGrid.Single(item => item.PairNumber == 4m);
            week.SelectWeekPairCommand.Execute(row);

            var pair = schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Friday)
                .Pairs.Single(item => item.PairNumber == 4m);
            Assert.NotNull(schedule.SelectedPair);
            Assert.Equal(pair.Id, schedule.SelectedPair!.Id);
            Assert.Equal("4", schedule.PairNumberText);
            Assert.Equal("Экономика отрасли", schedule.SelectedSubject?.Name);
            Assert.Equal("ОК-302", schedule.EditRoom);
        }

        [Fact]
        public void SelectWeekPairCommand_PreparesNewPairForEmptyCell()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);
            var statuses = new List<string>();
            week.StatusChanged += statuses.Add;
            schedule.SelectDay(DayOfWeek.Sunday);

            var row = week.WeekGrid.Single(item => item.PairNumber == 2m);
            week.SelectWeekPairCommand.Execute(row);

            Assert.Null(schedule.SelectedPair);
            Assert.Equal("2", schedule.PairNumberText);
            Assert.Null(schedule.SelectedSubject);
            Assert.Equal(string.Empty, schedule.EditRoom);
            Assert.Equal(DayOfWeek.Sunday, schedule.SelectedDay);
            Assert.Contains("Новая пара", statuses.Last());
            Assert.Contains("№ 2", statuses.Last());
        }

        [Fact]
        public void SaveCell_AddsChangesAndDeletesPairInSchedule()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);
            var statuses = new List<string>();
            var changes = 0;
            week.StatusChanged += statuses.Add;
            week.PairsChanged += () => changes++;
            schedule.SelectDay(DayOfWeek.Monday);

            // Новая пара в пустой ячейке.
            var cell = week.WeekGrid
                .Single(row => row.PairNumber == 1m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            cell.SelectedChoice = week.SubjectChoices.Single(choice => choice.Name == "Экономика отрасли");

            Assert.Equal(1, changes);
            var added = schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Monday)
                .Pairs.Single(pair => pair.PairNumber == 1m);
            Assert.Equal("Экономика отрасли", added.SubjectName);
            Assert.Equal("08:30–10:00", added.TimeText);
            Assert.Contains("Экономика отрасли", statuses.Last());
            Assert.Equal(
                "Экономика отрасли",
                week.WeekGrid
                    .Single(row => row.PairNumber == 1m)
                    .Cells.Single(item => item.Day == DayOfWeek.Monday)
                    .SelectedChoice?.Name);

            // Смена предмета у существующей дробной пары.
            var rovCell = week.WeekGrid
                .Single(row => row.PairNumber == 3.5m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            rovCell.SelectedChoice = week.SubjectChoices.Single(choice => choice.Name == "Физическая культура");

            Assert.Equal(2, changes);
            var changed = schedule.ScheduleDays
                .Single(day => day.Day == DayOfWeek.Monday)
                .Pairs.Single(pair => pair.PairNumber == 3.5m);
            Assert.Equal("Физическая культура", changed.SubjectName);
            Assert.Equal("3–4", changed.PairText);
            Assert.Equal("13:45–14:15", changed.TimeText);

            // Пустой вариант удаляет пару.
            var pairCell = week.WeekGrid
                .Single(row => row.PairNumber == 1m)
                .Cells.Single(item => item.Day == DayOfWeek.Monday);
            pairCell.SelectedChoice = week.SubjectChoices[0];

            Assert.Equal(3, changes);
            Assert.DoesNotContain(
                schedule.ScheduleDays.Single(day => day.Day == DayOfWeek.Monday).Pairs,
                pair => pair.PairNumber == 1m);
            Assert.Contains("убрана", statuses.Last());
        }

        [Fact]
        public void LoadSubjects_UpdatesSubjectChoices()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);
            db.Service.AddSubject("Алгебра");

            week.LoadSubjects();

            Assert.Contains(week.SubjectChoices, choice => choice.Name == "Алгебра");
            Assert.Equal("(нет пары)", week.SubjectChoices[0].Name);
            Assert.Equal(10, week.SubjectChoices.Count);
        }

        [Fact]
        public void ScheduleWeekSwitch_ReloadsGridAndDaySelection()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var week = new WeekViewModel(db.Service, schedule);

            schedule.AddNextWeekCommand.Execute(null);

            Assert.Equal(DayOfWeek.Monday, schedule.SelectedDay);
            Assert.True(week.WeekGridDays.Single(header => header.Day == DayOfWeek.Monday).IsSelected);
            Assert.All(
                week.WeekGrid.SelectMany(row => row.Cells),
                cell => Assert.Equal("(нет пары)", cell.SelectedChoice?.Name));

            schedule.PreviousWeekCommand.Execute(null);
            var rovCell = week.WeekGrid
                .Single(row => row.PairNumber == 3.5m)
                .Cells.Single(cell => cell.Day == DayOfWeek.Monday);
            Assert.Equal("РОВ", rovCell.SelectedChoice?.Name);

            schedule.SelectDay(DayOfWeek.Tuesday);

            Assert.True(week.WeekGridDays.Single(header => header.Day == DayOfWeek.Tuesday).IsSelected);
            Assert.Single(week.WeekGridDays, header => header.IsSelected);
        }
    }
}
