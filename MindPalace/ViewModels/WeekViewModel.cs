using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    public partial class WeekViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        /// <summary>
        /// cписок недель для выбора
        /// </summary>
        public ObservableCollection<Week> Weeks { get; } = new();

        /// <summary>
        /// cписок предметов для выбора
        /// </summary>
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// пары выбранной недели для таблицы
        /// </summary>
        public ObservableCollection<ScheduleItem> Items { get; } = new();

        /// <summary>
        /// дни недели для выпадающего списка
        /// </summary>
        public List<DayChoice> Days { get; } = new()
        {
            new DayChoice { Value = DayOfWeek.Monday, Text = "Понедельник" },
            new DayChoice { Value = DayOfWeek.Tuesday, Text = "Вторник" },
            new DayChoice { Value = DayOfWeek.Wednesday, Text = "Среда" },
            new DayChoice { Value = DayOfWeek.Thursday, Text = "Четверг" },
            new DayChoice { Value = DayOfWeek.Friday, Text = "Пятница" },
            new DayChoice { Value = DayOfWeek.Saturday, Text = "Суббота" },
            new DayChoice { Value = DayOfWeek.Sunday, Text = "Воскресенье" }
        };


        /// <summary>
        /// выбранная неделя
        /// </summary>
        [ObservableProperty]
        private Week? _selectedWeek;

        /// <summary>
        /// номер новой недели 
        /// </summary>
        [ObservableProperty]
        private string _weekNumberText = string.Empty;

        /// <summary>
        /// дата начала новой недели в поле ввода
        /// </summary>
        [ObservableProperty]
        private DateTime? _weekStartDate;

        /// <summary>
        /// выбранная в таблице пара
        /// </summary>
        [ObservableProperty]
        private ScheduleItem? _selectedItem;

        /// <summary>
        /// выбранный день недели для пары
        /// </summary>
        [ObservableProperty]
        private DayChoice? _selectedDay;

        /// <summary>
        /// номер пары
        /// </summary>
        [ObservableProperty]
        private string _pairNumberText = string.Empty;

        /// <summary>
        /// выбранный предмет для пары
        /// </summary>
        [ObservableProperty]
        private Subject? _selectedSubject;

        /// <summary>
        /// аудитория
        /// </summary>
        [ObservableProperty]
        private string _room = string.Empty;

        /// <summary>
        /// результат операции
        /// </summary>
        [ObservableProperty]
        private string _message = string.Empty;

        /// <summary>
        /// событие о том, что расписание изменилось
        /// </summary>
        public event Action? Changed;
        public WeekViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        /// <summary>
        /// создает модель складки и загружает недели и предметы из бд
        /// </summary>
        /// <param name="database"></param>
        public WeekViewModel(DatabaseService database)
        {
            _database = database;
            SelectedDay = Days[0];
            WeekStartDate = GetMonday(DateTime.Today);
            LoadSubjects();
            SelectedSubject = Subjects.FirstOrDefault();
            LoadWeeks();
        }
        /// <summary>
        /// возвращает понедельник недели, в которую попадает дата
        /// </summary>
        /// <param name="date"></param>
        /// <returns></returns>
        private static DateTime GetMonday(DateTime date)
        {
            return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        }
        /// <summary>
        /// загружает список предметов из бд
        /// </summary>
        private void LoadSubjects()
        {
            Subjects.Clear();

            foreach (var subject in _database.GetSubjects())
                Subjects.Add(subject);
        }
        /// <summary>
        /// загружает недели из бд и выбирает нужную
        /// </summary>
        /// <param name="selectId"></param>
        private void LoadWeeks(int? selectId = null)
        {
            SelectedWeek = null;
            Weeks.Clear();
            foreach (var week in _database.GetWeeks())
                Weeks.Add(week);
            Week? weekToSelect = Weeks.FirstOrDefault(week => week.Id == selectId);
            if (weekToSelect == null)
                weekToSelect = Weeks.FirstOrDefault();
            if (weekToSelect == null)
            {
                LoadItems();
                return;
            }
            SelectedWeek = weekToSelect;
        }

        // <summary>
        /// перечитывает список недель из бд
        /// если передан id, выбирает эту неделю
        /// </summary>
        public void RefreshWeeks(int? selectId = null)
        {
            LoadWeeks(selectId ?? SelectedWeek?.Id);
        }

        /// <summary>
        /// загружает пары выбранной недели из бд
        /// </summary>
        private void LoadItems()
        {
            SelectedItem = null;
            Items.Clear();
            if (SelectedWeek != null)
                foreach (var item in _database.GetScheduleItems(SelectedWeek.Id))
                    Items.Add(item);
            Changed?.Invoke();

        }
        /// <summary>
        /// загружает пары при смене выбранной недедли
        /// </summary>
        /// <param name="value"></param>
        partial void OnSelectedWeekChanged(Week? value)
        {
            LoadItems();
            Message = string.Empty;
        }
        /// <summary>
        /// заполняет поля ввода при выборе пары в таблице
        /// </summary>
        /// <param name="value"></param>
        partial void OnSelectedItemChanged(ScheduleItem? value)
        {
            if (value == null)
                return;
            SelectedDay = Days.FirstOrDefault(day => day.Value == value.DayOfWeek);
            PairNumberText = value.PairNumber.ToString("0.##", CultureInfo.CurrentCulture);
            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == value.SubjectId);
            Room = value.Room;
            Message = string.Empty;
        }
        /// <summary>
        /// выбирает в таблице пару
        /// </summary>
        /// <param name="id"></param>
        private void SelectItemById(int id)
        {
            SelectedItem = Items.FirstOrDefault(item => item.Id == id);
        }

        private bool CheckPairFields(out DayOfWeek day, out decimal pairNumber, out int subjectId, out string room)
        {
            day = DayOfWeek.Monday;
            pairNumber = 0;
            subjectId = 0;
            room = Room.Trim();
            if (SelectedDay == null)
            {
                Message = "Выберите день недели";
                return false;
            }
            day = SelectedDay.Value;

            string pairText = (PairNumberText ?? string.Empty).Replace(',', '.').Trim();
            if (!decimal.TryParse(pairText, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out pairNumber) || pairNumber <= 0)
            {
                Message = "Введите номер пары, например 4 или 3,5";
                return false;
            }


            if (SelectedSubject == null)
            {
                Message = "Выберите предмет";
                return false;
            }

            subjectId = SelectedSubject.Id;
            return true;
        }



        /// <summary>
        /// добавляет новую неделю
        /// </summary>
        [RelayCommand]
        private void AddWeek()
        {
            if (!int.TryParse(WeekNumberText, out int number) || number <= 0)
            {
                Message = "Номер недели должен быть числом и больше нуля";
                return;
            }

            if (WeekStartDate == null)
            {
                Message = "Укажите дату начала недели";
                return;
            }

            if (WeekStartDate.Value.DayOfWeek != DayOfWeek.Monday)
            {
                Message = "Дата начала недели должна быть понедельником";
                return;
            }

            if (Weeks.Any(week => week.Number == number))
            {
                Message = "Неделя с таким номером уже есть";
                return;
            }

            int id = _database.AddWeek(number, WeekStartDate.Value);

            LoadWeeks(id);
            WeekNumberText = string.Empty;
            WeekStartDate = GetMonday(DateTime.Today);
            Message = "Неделя добавлена";
        }

        /// <summary>
        /// удаляет выбранную неделю вместе с ее парами
        /// </summary>
        [RelayCommand]
        private void DeleteWeek()
        {
            if (SelectedWeek == null)
            {
                Message = "Выберите неделю в списке";
                return;
            }
            _database.DeleteWeek(SelectedWeek.Id);
            LoadWeeks();
            Message = "Неделя удалена";
        }
        /// <summary>
        /// добавляет пару в выбранную неделю
        /// </summary>
        [RelayCommand]
        private void AddItem()
        {
            if (SelectedWeek == null)
            {
                Message = "Сначала выберите или добавьте неделю";
                return;
            }
            if (!CheckPairFields(out DayOfWeek day, out decimal pairNumber, out int subjectId, out string room))
                return;

            if (Items.Any(item => item.DayOfWeek == day && item.PairNumber == pairNumber))
            {
                Message = "В этот день уже есть пара с таким номером";
                return;
            }
            int weekId = SelectedWeek.Id;
            int id = _database.AddScheduleItem(weekId, subjectId, day, pairNumber, room);
            LoadItems();
            SelectItemById(id);
            Message = "Пара добавлена";
        }
        /// <summary>
        /// сохраняет изменения выбранной пары
        /// </summary>
        [RelayCommand]
        private void SaveItem()
        {
            if (SelectedWeek == null)
            {
                Message = "Сначала выберите или добавьте неделю";
                return;
            }
            if (SelectedItem == null)
            {
                Message = "Выберите пару в таблице";
                return;
            }
            if (!CheckPairFields(out DayOfWeek day, out decimal pairNumber, out int subjectId, out string room))
                return;
            int id = SelectedItem.Id;
            if (Items.Any(item => item.Id != id && item.DayOfWeek == day && item.PairNumber == pairNumber))
            {
                Message = "В этот день уже есть пара с таким номером";
                return;
            }
            _database.UpdateScheduleItem(id, subjectId, day, pairNumber, room);
            LoadItems();
            SelectItemById(id);
            Message = "Изменения сохранены";
        }
        /// <summary>
        /// удаляет выбранную пару
        /// </summary>
        [RelayCommand]
        private void DeleteItem()
        {
            if (SelectedItem == null)
            {
                Message = "Выберите пару в таблице";
                return;
            }
            _database.DeleteScheduleItem(SelectedItem.Id);
            LoadItems();
            ClearItem();
            Message = "Пара удалена";
        }
        /// <summary>
        /// поля очищает
        /// </summary>
        [RelayCommand]
        private void ClearItem()
        {
            SelectedItem = null;
            SelectedDay = Days.FirstOrDefault();
            PairNumberText = string.Empty;
            SelectedSubject = Subjects.FirstOrDefault();
            Room = string.Empty;
            Message = string.Empty;
        }
    }
}
