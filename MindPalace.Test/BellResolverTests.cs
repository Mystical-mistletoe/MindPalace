using MindPalace.Models;
using MindPalace.Services;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет выбор звонка: звонок дня важнее общего,
    /// а дробные номера пар получают собственное время.
    /// </summary>
    public class BellResolverTests
    {
        private static List<BellSchedule> CreateBells()
        {
            return new List<BellSchedule>
            {
                new()
                {
                    PairNumber = 1m,
                    StartTime = new TimeSpan(8, 30, 0),
                    EndTime = new TimeSpan(10, 0, 0)
                },
                new()
                {
                    PairNumber = 3.5m,
                    StartTime = new TimeSpan(13, 45, 0),
                    EndTime = new TimeSpan(14, 15, 0),
                    DayOfWeek = DayOfWeek.Monday
                },
                new()
                {
                    PairNumber = 4m,
                    StartTime = new TimeSpan(14, 0, 0),
                    EndTime = new TimeSpan(15, 30, 0)
                },
                new()
                {
                    PairNumber = 4m,
                    StartTime = new TimeSpan(14, 25, 0),
                    EndTime = new TimeSpan(15, 55, 0),
                    DayOfWeek = DayOfWeek.Monday
                }
            };
        }

        [Fact]
        public void Resolve_PrefersDayBellOverCommonBell()
        {
            var bells = CreateBells();

            var monday = BellResolver.Resolve(bells, DayOfWeek.Monday, 4m);
            var tuesday = BellResolver.Resolve(bells, DayOfWeek.Tuesday, 4m);

            Assert.NotNull(monday);
            Assert.Equal(DayOfWeek.Monday, monday!.DayOfWeek);
            Assert.Equal(new TimeSpan(14, 25, 0), monday.StartTime);

            Assert.NotNull(tuesday);
            Assert.Null(tuesday!.DayOfWeek);
            Assert.Equal(new TimeSpan(14, 0, 0), tuesday.StartTime);
        }

        [Fact]
        public void ResolveTimeText_ResolvesDecimalPairNumber()
        {
            var bells = CreateBells();

            var monday = BellResolver.ResolveTimeText(bells, DayOfWeek.Monday, 3.5m);
            var tuesday = BellResolver.ResolveTimeText(bells, DayOfWeek.Tuesday, 3.5m);

            Assert.Equal("13:45–14:15", monday);
            Assert.Equal(string.Empty, tuesday);
        }

        [Fact]
        public void ResolveTimeText_FormatsCommonBellTime()
        {
            var bells = CreateBells();

            var text = BellResolver.ResolveTimeText(bells, DayOfWeek.Friday, 1m);

            Assert.Equal("08:30–10:00", text);
        }

        [Fact]
        public void Resolve_ReturnsNullWhenBellIsMissing()
        {
            var bells = CreateBells();

            Assert.Null(BellResolver.Resolve(bells, DayOfWeek.Friday, 6m));
        }
    }
}
