using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет разбор и форматирование значений форм: дробных номеров пар и времени.
    /// </summary>
    public class ValueParsingTests
    {
        [Theory]
        [InlineData("4", 4)]
        [InlineData("3,5", 3.5)]
        [InlineData("3.5", 3.5)]
        [InlineData(" 0,5 ", 0.5)]
        [InlineData("12", 12)]
        public void ParsePairNumber_AcceptsIntegerAndDecimalNumbers(string text, double expected)
        {
            var result = ValueParsing.ParsePairNumber(text);

            Assert.Equal((decimal)expected, result);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("13")]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("3,5,1")]
        public void ParsePairNumber_RejectsInvalidNumbers(string text)
        {
            Assert.Throws<ArgumentException>(() => ValueParsing.ParsePairNumber(text));
        }

        [Theory]
        [InlineData("4", "4")]
        [InlineData("3,5", "3.5")]
        [InlineData("0,5", "0.5")]
        public void FormatPairNumber_RemovesTrailingZeros(string text, string expected)
        {
            var value = ValueParsing.ParsePairNumber(text);

            Assert.Equal(expected, ValueParsing.FormatPairNumber(value));
        }

        [Theory]
        [InlineData("09:00", 9, 0)]
        [InlineData("13:45", 13, 45)]
        [InlineData("23:59", 23, 59)]
        public void ParseTime_AcceptsTimeOfDay(string text, int hours, int minutes)
        {
            var result = ValueParsing.ParseTime(text, "начала");

            Assert.Equal(new TimeSpan(hours, minutes, 0), result);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("-01:00")]
        [InlineData("25:00")]
        public void ParseTime_RejectsInvalidTime(string text)
        {
            Assert.Throws<ArgumentException>(() => ValueParsing.ParseTime(text, "начала"));
        }
    }
}
