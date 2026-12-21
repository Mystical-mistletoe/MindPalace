using MindPalace.Models;

namespace MindPalace.Services
{
    /// <summary>
    /// определяет звонок для конкретного дня и номера пары
    /// сначала ищется звонок, заданный для этого дня, затем общий звонок
    /// </summary>
    public static class BellResolver
    {
        /// <summary>
        /// находит подходящий звонок: сначала для указанного дня, потом общий
        /// </summary>
        /// <param name="bells">все известные звонки</param>
        /// <param name="day">день недели пары</param>
        /// <param name="pairNumber">номер пары, в том числе дробный</param>
        /// <returns>найденный звонок или <c>null</c>, если время не задано</returns>
        public static BellSchedule? Resolve(
            IEnumerable<BellSchedule> bells,
            DayOfWeek day,
            decimal pairNumber)
        {
            var forPair = bells
                .Where(bell => bell.PairNumber == pairNumber)
                .ToList();
            return forPair.FirstOrDefault(bell => bell.DayOfWeek == day)
                ?? forPair.FirstOrDefault(bell => bell.DayOfWeek is null);
        }

        /// <summary>
        /// возвращает время пары в виде «09:00–10:30» или пустую строку,
        /// если звонок для пары не задан
        /// </summary>
        /// <param name="bells">все известные звонки</param>
        /// <param name="day">день недели пары</param>
        /// <param name="pairNumber">номер пары</param>
        /// <returns>время пары или пустая строка</returns>
        public static string ResolveTimeText(
            IEnumerable<BellSchedule> bells,
            DayOfWeek day,
            decimal pairNumber)
        {
            var bell = Resolve(bells, day, pairNumber);
            return bell is null ? string.Empty : bell.GetTimeString();
        }
    }
}
