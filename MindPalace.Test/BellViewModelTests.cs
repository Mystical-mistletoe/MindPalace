using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Звонки»: общие звонки и звонки для отдельных дней,
    /// дробные номера пар и команды добавления, изменения, удаления.
    /// </summary>
    public class BellViewModelTests
    {
        [Fact]
        public void Constructor_LoadsBellsAndDayOptions()
        {
            using var db = new TestDatabase();
            var vm = new BellViewModel(db.Service);

            Assert.Equal(21, vm.Bells.Count);
            Assert.Equal(8, vm.BellDays.Count);
            Assert.Null(vm.BellDays[0].Value);
            Assert.Equal("Все дни", vm.BellDays[0].Name);
            Assert.Equal("Понедельник", vm.BellDays[1].Name);
            Assert.Equal("Воскресенье", vm.BellDays[7].Name);
            Assert.Null(vm.SelectedBell);
            Assert.Equal("1", vm.BellPairNumber);
            Assert.Equal("09:00", vm.BellStart);
            Assert.Equal("10:30", vm.BellEnd);
        }

        [Fact]
        public void SelectedBell_FillsFormWithDecimalNumber()
        {
            using var db = new TestDatabase();
            var vm = new BellViewModel(db.Service);
            var bell = vm.Bells.Single(item => item.DayOfWeek == DayOfWeek.Monday && item.PairNumber == 3.5m);

            vm.SelectedBell = bell;

            Assert.Equal(DayOfWeek.Monday, vm.BellDay);
            Assert.Equal("3.5", vm.BellPairNumber);
            Assert.Equal("13:45", vm.BellStart);
            Assert.Equal("14:15", vm.BellEnd);
        }

        [Fact]
        public void AddCommand_AddsDecimalBell()
        {
            using var db = new TestDatabase();
            var vm = new BellViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;

            vm.BellDay = DayOfWeek.Sunday;
            vm.BellPairNumber = "2,5";
            vm.BellStart = "11:00";
            vm.BellEnd = "11:45";
            vm.AddCommand.Execute(null);

            Assert.Equal(22, vm.Bells.Count);
            Assert.Equal(1, changed);
            var added = vm.Bells.Single(item => item.DayOfWeek == DayOfWeek.Sunday && item.PairNumber == 2.5m);
            Assert.Equal("2–3", added.PairText);
            Assert.Equal("11:00–11:45", added.GetTimeString());
            Assert.Equal("Звонок добавлен", statuses.Last());
        }

        [Fact]
        public void SaveCommand_UpdatesSelectedBellAndClearsSelection()
        {
            using var db = new TestDatabase();
            var vm = new BellViewModel(db.Service);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var bell = vm.Bells.Single(item => item.DayOfWeek is null && item.PairNumber == 1m);
            vm.SelectedBell = bell;

            vm.BellStart = "08:40";
            vm.BellEnd = "10:10";
            vm.SaveCommand.Execute(null);

            Assert.Equal(1, changed);
            var updated = vm.Bells.Single(item => item.Id == bell.Id);
            Assert.Equal("08:40–10:10", updated.GetTimeString());
            Assert.Null(updated.DayOfWeek);
            Assert.Null(vm.SelectedBell);
            Assert.Equal("Звонок изменен", statuses.Last());
        }

        [Fact]
        public void CommandsWithoutSelection_ReportStatusInsteadOfThrowing()
        {
            using var db = new TestDatabase();
            var vm = new BellViewModel(db.Service);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.SaveCommand.Execute(null);
            Assert.Equal("Выберите звонок в таблице", statuses.Last());

            vm.DeleteCommand.Execute(null);
            Assert.Equal("Выберите звонок в таблице", statuses.Last());
            Assert.Equal(21, vm.Bells.Count);
        }
    }
}
