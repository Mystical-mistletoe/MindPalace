using System.Globalization;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// разбор значений, которые пользователь вводит в формах
    /// </summary>
    internal static class ValueParsing
    {
        /// <summary>
        /// разбирает номер пары из строки и проверяет диапазон
        /// </summary>

        public static decimal ParsePairNumber(string? text)
        {
            var normalized = (text ?? string.Empty).Trim().Replace(',', '.');

            if (!decimal.TryParse(
                    normalized,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var number))
                throw new ArgumentException("Номер пары должен быть числом, например 4 или 3,5");

            if (number <= 0 || number > 12)
                throw new ArgumentException("Номер пары должен быть больше 0 и не больше 12");

            return number;
        }

        /// <summary>
        /// форматирует номер пары для поля ввода
        /// </summary>
        public static string FormatPairNumber(decimal pairNumber)
        {
            return pairNumber == decimal.Truncate(pairNumber)
                ? ((int)pairNumber).ToString(CultureInfo.InvariantCulture)
                : pairNumber.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// разбирает время из строки вида «09:00»
        /// </summary>
        /// <param name="text">текст из поля ввода</param>
        /// <param name="name">название поля для сообщения об ошибке</param>
        /// <returns>время в пределах суток</returns>
        public static TimeSpan ParseTime(string? text, string name)
        {
            var trimmed = (text ?? string.Empty).Trim();

            var parsed = TimeSpan.TryParse(trimmed, CultureInfo.CurrentCulture, out var time)
                || TimeSpan.TryParse(trimmed, CultureInfo.InvariantCulture, out time);

            if (!parsed)
                throw new ArgumentException(
                    $"Не удалось разобрать время {name} «{trimmed}». Введите, например, 09:00");

            if (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
                throw new ArgumentException($"Время {name} должно быть в пределах суток");

            return time;
        }
    }
}
