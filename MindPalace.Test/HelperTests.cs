using MindPalace.Models;
using MindPalace.Services;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет общие вспомогательные методы: подписи номеров пар,
    /// порядок дней недели и открытие файла.
    /// </summary>
    public class HelperTests
    {
        [Theory]
        [InlineData(1, "1")]
        [InlineData(4, "4")]
        [InlineData(12, "12")]
        public void PairNumbers_Format_IntegerNumber(int number, string expected)
        {
            Assert.Equal(expected, PairNumbers.Format(number));
        }

        [Theory]
        [InlineData(0.5, "0–1")]
        [InlineData(3.5, "3–4")]
        [InlineData(4.25, "4–5")]
        public void PairNumbers_Format_DecimalNumber(double number, string expected)
        {
            Assert.Equal(expected, PairNumbers.Format((decimal)number));
        }

        [Fact]
        public void DayNames_All_StartsMondayAndEndsSunday()
        {
            Assert.Equal(7, DayNames.All.Length);
            Assert.Equal(DayOfWeek.Monday, DayNames.All[0]);
            Assert.Equal(DayOfWeek.Sunday, DayNames.All[^1]);
        }

        [Theory]
        [InlineData(DayOfWeek.Monday, 1)]
        [InlineData(DayOfWeek.Tuesday, 2)]
        [InlineData(DayOfWeek.Wednesday, 3)]
        [InlineData(DayOfWeek.Thursday, 4)]
        [InlineData(DayOfWeek.Friday, 5)]
        [InlineData(DayOfWeek.Saturday, 6)]
        [InlineData(DayOfWeek.Sunday, 7)]
        public void DayNames_Index_ReturnsOrderFromMondayToSunday(DayOfWeek day, int expected)
        {
            Assert.Equal(expected, DayNames.Index(day));
        }

        [Fact]
        public void FileOpener_Open_MissingFile_ThrowsFileNotFoundException()
        {
            var path = Path.Combine(Path.GetTempPath(), $"mindpalace_missing_{Guid.NewGuid():N}.txt");
            var attachment = new FileAttachment
            {
                FileName = "нет.txt",
                FilePath = path
            };

            var error = Assert.Throws<FileNotFoundException>(() => FileOpener.Open(attachment));

            Assert.Contains("нет.txt", error.Message);
        }
    }
}
