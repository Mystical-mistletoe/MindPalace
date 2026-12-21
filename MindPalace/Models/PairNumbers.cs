using System.Globalization;

namespace MindPalace.Models
{
    /// <summary>
    /// подпись номера пары для интерфейса
    /// </summary>
    public static class PairNumbers
    {
        /// <summary>
        /// возвращает «4» для целого номера и «3–4» для дробного
        /// </summary>
        public static string Format(decimal pairNumber)
        {
            return pairNumber == decimal.Truncate(pairNumber)
                ? ((int)pairNumber).ToString(CultureInfo.InvariantCulture)
                : $"{Math.Floor(pairNumber)}–{Math.Ceiling(pairNumber)}";
        }
    }
}
