using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MindPalace.Data;
using MindPalace.Models;
using MindPalace.Services;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Расписание»: недели, выбранная неделя и день,
    /// блоки дней с парами, выбранная пара, домашнее задание к паре,
    /// заметки и файлы пары
    /// </summary>
    public partial class ScheduleViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;

        /// <summary>
        /// выбранная неделя. Одна на все окно: расписание, заметки и заполнение недели
        /// </summary>
        [ObservableProperty]
        private Week? _selectedWeek;

        /// <summary>
        /// выбранный день недели: в него добавляются новые пары
        /// </summary>
        [ObservableProperty]
        private DayOfWeek? _selectedDay;

        [ObservableProperty]
        private PairRow? _selectedPair;

        [ObservableProperty]
        private Subject? _selectedSubject;

        /// <summary>
        /// аудитория выбранной пары или новой пары в форме
        /// </summary>
        [ObservableProperty]
        private string _editRoom = string.Empty;

        [ObservableProperty]
        private string _pairNumberText = "1";

        [ObservableProperty]
        private string _newHomeworkTitle = string.Empty;

        /// <summary>
        /// создает модель расписания и загружает данные из базы
        /// </summary>
        public ScheduleViewModel(DatabaseService database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            LoadSubjects();
            LoadWeeks();
        }
        public ScheduleViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
        public ObservableCollection<Week> Weeks { get; } = new();

        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// семь блоков расписания — по одному на каждый день недели
        /// </summary>
        public ObservableCollection<ScheduleDayGroup> ScheduleDays { get; } = new();

        /// <summary>
        /// событие: выбранная неделя изменилась, расписание перезагружено
        /// </summary>
        public event Action? WeekChanged;

        /// <summary>событие: выбранный день изменился</summary>
        public event Action? DayChanged;

        public event Action? PairsChanged;

        /// <summary>
        /// событие: заметки или файлы пары изменились
        /// </summary>
        public event Action? NotesChanged;

        public event Action<int>? OpenNoteRequested;

        /// <summary>
        /// событие: домашние задания изменились
        /// </summary>
        public event Action? HomeworksChanged;

        /// <summary>
        /// обновляет подписи, день, расписание и сетку после смены недели
        /// </summary>
        partial void OnSelectedWeekChanged(Week? value)
        {
            OnPropertyChanged(nameof(SelectedWeekCaption));
            UpdateSelectedDayForWeek();
            OnPropertyChanged(nameof(SelectedDayHeader));
            LoadSchedule();
            WeekChanged?.Invoke();
        }

        /// <summary>
        /// обновляет подпись дня и сообщает зависимым разделам о смене дня
        /// </summary>
        partial void OnSelectedDayChanged(DayOfWeek? value)
        {
            OnPropertyChanged(nameof(SelectedDayHeader));
            DayChanged?.Invoke();
        }

        /// <summary>
        /// обновляет подпись пары и подставляет ее аудиторию в форму
        /// </summary>
        partial void OnSelectedPairChanged(PairRow? value)
        {
            OnPropertyChanged(nameof(SelectedPairName));
            EditRoom = value is null ? string.Empty : value.Room;
        }

        /// <summary>
        /// подпись выбранной недели: «Неделя 12: 09.11–15.11»
        /// </summary>
        public string SelectedWeekCaption => SelectedWeek?.DisplayName ?? "неделя не выбрана";

        /// <summary>подпись выбранного дня: «Вторник, 15.12.2026»</summary>
        public string SelectedDayHeader => SelectedDay is null || SelectedWeek is null
            ? "день не выбран"
            : $"{DayNames.Get(SelectedDay.Value)}, {SelectedWeek.GetDate(SelectedDay.Value):dd.MM.yyyy}";

        /// <summary>переключает выбранную неделю на соседнюю</summary>
        [RelayCommand]
        private void PreviousWeek() => MoveWeek(-1);

        /// <summary>переключает выбранную неделю на следующую</summary>
        [RelayCommand]
        private void NextWeek() => MoveWeek(1);

        /// <summary>переключает выбранную неделю на соседнюю</summary>
        /// <param name="offset">сдвиг: −1 — предыдущая неделя, 1 — следующая</param>
        private void MoveWeek(int offset)
        {
            if (SelectedWeek is null)
            {
                return;
            }

            var index = Weeks.IndexOf(SelectedWeek) + offset;
            if (index < 0 || index >= Weeks.Count)
            {
                SetStatus("Других недель в расписании нет");
                return;
            }

            SelectedWeek = Weeks[index];
        }

        /// <summary>
        /// добавляет следующую неделю после последней и переключается на нее
        /// номер берется на единицу больше, дата начала — через семь дней
        /// </summary>
        [RelayCommand]
        private void AddNextWeek() => Run(() =>
        {
            var last = Weeks.LastOrDefault();
            var number = (last?.Number ?? 0) + 1;
            var start = last is null ? GetMonday(DateTime.Today) : last.StartDate.Date.AddDays(7);

            var week = _database.AddWeek(number, start);
            Weeks.Add(week);
            SelectedWeek = week;
            SetStatus($"Неделя {week.Number} ({week.StartDate:dd.MM}–{week.StartDate.AddDays(6):dd.MM}) добавлена");
        });

        /// <summary>
        /// возвращает понедельник недели, в которую попадает дата
        /// </summary>
        private static DateTime GetMonday(DateTime date)
        {
            return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        }

        /// <summary>
        /// загружает недели и сохраняет выбранную неделю
        /// если неделя еще не выбрана, берется текущая неделя
        /// </summary>
        private void LoadWeeks()
        {
            var selectedId = SelectedWeek?.Id;
            ReplaceItems(Weeks, _database.GetWeeks());

            var today = DateTime.Today;
            SelectedWeek = Weeks.FirstOrDefault(week => week.Id == selectedId)
                ?? Weeks.FirstOrDefault(week =>
                    today >= week.StartDate.Date && today < week.StartDate.Date.AddDays(7))
                ?? Weeks.FirstOrDefault();
        }

        /// <summary>
        /// при выборе новой недели ставит день: сегодняшний, если он в этой неделе,
        /// иначе понедельник
        /// </summary>
        private void UpdateSelectedDayForWeek()
        {
            if (SelectedWeek is null)
            {
                SelectedDay = null;
                return;
            }

            var today = DateTime.Today;
            var end = SelectedWeek.StartDate.Date.AddDays(7);

            SelectedDay = today >= SelectedWeek.StartDate.Date && today < end
                ? today.DayOfWeek
                : DayOfWeek.Monday;
        }

        /// <summary>
        /// выбирает день: подсвечивает карточку дня
        /// </summary>
        public void SelectDay(DayOfWeek day)
        {
            if (SelectedDay != day)
            {
                SelectedPair = null;
                SelectedSubject = null;
            }

            SelectedDay = day;

            foreach (var scheduleDay in ScheduleDays)
            {
                scheduleDay.IsSelected = scheduleDay.Day == day;
            }
        }

        /// <summary>выбирает день нажатием на карточку дня в расписании</summary>
        [RelayCommand]
        private void SelectDay(ScheduleDayGroup? group)
        {
            if (group is null)
                return;

            SelectDay(group.Day);
            SetStatus($"Выбран день: {group.Header}. Пары добавляются в сетке «Заполнить неделю»");
        }

        /// <summary>
        /// подпись выбранной пары для блока домашнего задания
        /// </summary>
        public string SelectedPairName => SelectedPair is null
            ? "Пара не выбрана"
            : $"{DayNames.Get(SelectedPair.DayOfWeek)}, пара {SelectedPair.PairText} — {SelectedPair.SubjectName}";

        /// <summary>выбирает пару для редактирования в форме и раскрывает ее данные</summary>
        /// <param name="pair">выбранная пара</param>
        [RelayCommand]
        public void SelectPair(PairRow? pair)
        {
            if (pair is null)
                return;
            SelectDay(pair.DayOfWeek);
            PairNumberText = ValueParsing.FormatPairNumber(pair.PairNumber);
            SelectedSubject = Subjects.FirstOrDefault(subject => subject.Id == pair.SubjectId);
            EditRoom = pair.Room;
            SelectedPair = pair;
            SetStatus($"Выбрана пара: {pair.SubjectName}, {DayNames.Get(pair.DayOfWeek).ToLower()}, {pair.PairText}");
        }

        /// <summary>
        /// готовит форму для новой пары с указанным днем и номером
        /// </summary>
        public void PrepareNewPair(DayOfWeek day, decimal pairNumber)
        {
            SelectDay(day);
            SelectedPair = null;
            PairNumberText = ValueParsing.FormatPairNumber(pairNumber);
            SelectedSubject = null;
            EditRoom = string.Empty;
        }

        /// <summary>
        /// читает форму пары: неделю, день, номер и предмет
        /// при ошибке пишет сообщение в строку состояния и возвращает null
        /// </summary>
        private (int WeekId, DayOfWeek Day, decimal Number, Subject Subject)? ReadPairForm()
        {
            if (SelectedWeek is null)
            {
                SetStatus("Сначала выберите неделю");
                return null;
            }

            var number = ValueParsing.ParsePairNumber(PairNumberText);

            if (SelectedSubject is null)
            {
                SetStatus("Выберите предмет для пары");
                return null;
            }

            return (SelectedWeek.Id, SelectedDay ?? DayOfWeek.Monday, number, SelectedSubject);
        }

        /// <summary>
        /// добавляет новую пару из формы: день берется из выбранного дня,
        /// номер, предмет и аудитория — из полей формы
        /// </summary>
        [RelayCommand]
        private void AddItem() => Run(() =>
        {
            var form = ReadPairForm();
            if (form is null)
                return;

            _database.AddScheduleItem(
                form.Value.WeekId,
                form.Value.Subject.Id,
                form.Value.Day,
                form.Value.Number,
                EditRoom);

            ReloadAfterPairChange();
            SetStatus("Пара добавлена");
        });

        /// <summary>
        /// сохраняет пару из формы: обновляет выбранную пару
        /// или создает новую, если пара еще не выбрана
        /// </summary>
        [RelayCommand]
        private void SaveItem() => Run(() =>
        {
            var form = ReadPairForm();
            if (form is null)
                return;

            if (SelectedPair is null)
            {
                _database.AddScheduleItem(
                    form.Value.WeekId,
                    form.Value.Subject.Id,
                    form.Value.Day,
                    form.Value.Number,
                    EditRoom);
                ReloadAfterPairChange();
                SetStatus("Пара добавлена");
                return;
            }

            _database.UpdateScheduleItem(
                SelectedPair.Id,
                form.Value.Subject.Id,
                form.Value.Day,
                form.Value.Number,
                EditRoom);
            ReloadAfterPairChange();
            SetStatus("Изменения сохранены");
        });

        /// <summary>
        /// удаляет выбранную пару после подтверждения
        /// </summary>
        [RelayCommand]
        private void DeleteItem() => Run(() =>
        {
            if (SelectedPair is null)
            {
                SetStatus("Выберите пару в расписании или в сетке недели");
                return;
            }
            var answer = MessageBox.Show(
                $"Удалить пару {SelectedPair.PairText} ({SelectedPair.SubjectName})?",
                "Удаление пары",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            _database.DeleteScheduleItem(SelectedPair.Id);
            ReloadAfterPairChange();
            SetStatus("Пара удалена");
        });

        /// <summary>
        /// перезагружает данные после изменения пары
        /// </summary>
        private void ReloadAfterPairChange()
        {
            SelectedPair = null;
            LoadSchedule();
            PairsChanged?.Invoke();
        }

        public void LoadSubjects()
        {
            ReplaceItems(Subjects, _database.GetSubjects());
        }

        /// <summary>
        /// перезагружает карточки расписания выбранной недели
        /// </summary>
        public void Reload() => LoadSchedule();

        /// <summary>
        /// собирает семь блоков дней с парами, временем, домашними заданиями
        /// и заметками каждой пары
        /// </summary>
        private void LoadSchedule()
        {
            SelectedPair = null;
            ScheduleDays.Clear();

            if (SelectedWeek is null)
                return;
            var items = _database.GetScheduleItems(SelectedWeek.Id);
            var homeworks = _database.GetHomeworks();
            var notes = _database.GetNotes();
            var bells = _database.GetBells();

            var notesByPair = notes
                .Where(note => note.ScheduleItemId is not null)
                .ToLookup(note => note.ScheduleItemId!.Value);

            foreach (var day in DayNames.All)
            {
                var group = new ScheduleDayGroup
                {
                    Day = day,
                    Date = SelectedWeek.GetDate(day),
                    DayName = DayNames.Get(day),
                    IsSelected = SelectedDay == day
                };
                foreach (var item in items
                             .Where(pair => pair.DayOfWeek == day)
                             .OrderBy(pair => pair.PairNumber))
                {
                    group.Pairs.Add(CreatePairRow(item, homeworks, notesByPair, bells));
                }

                ScheduleDays.Add(group);
            }
        }

        /// <summary>
        /// создает строку пары с временем, заданиями, заметками и файлами
        /// </summary>
        private static PairRow CreatePairRow(
            ScheduleItem item,
            List<Homework> homeworks,
            ILookup<int, Note> notesByPair,
            List<BellSchedule> bells)
        {
            var related = homeworks
                .Where(homework => homework.PutScheduleItemId == item.Id)
                .ToList();

            var pairNotes = notesByPair[item.Id]
                .OrderByDescending(note => note.CreatedAt)
                .ToList();

            var pairFiles = pairNotes
                .SelectMany(note => note.Attachments)
                .OrderBy(file => file.FileName)
                .ToList();

            return new PairRow
            {
                Id = item.Id,
                WeekId = item.WeekId,
                SubjectId = item.SubjectId,
                DayOfWeek = item.DayOfWeek,
                PairNumber = item.PairNumber,
                TimeText = BellResolver.ResolveTimeText(bells, item.DayOfWeek, item.PairNumber),
                SubjectName = item.Subject?.Name ?? "—",
                Room = item.Room,
                HomeworkText = related.Count == 0
                    ? string.Empty
                    : string.Join("; ", related.Select(homework =>
                        $"{homework.Title} — {homework.StatusText}")),
                IsDebt = related.Any(homework => homework.IsOverdue),
                Notes = pairNotes,
                Files = pairFiles
            };
        }


        /// <summary>
        /// создает заметку, привязанную к паре, и открывает ее в разделе «Заметки»
        /// </summary>
        [RelayCommand]
        private void AddNoteToPair(PairRow? pair) => Run(() =>
        {
            if (pair is null)
                return;
 

            var note = _database.AddNote(
                $"Заметка к паре {pair.PairText}",
                string.Empty,
                pair.SubjectId,
                pair.Id);

            LoadSchedule();
            NotesChanged?.Invoke();
            OpenNoteRequested?.Invoke(note.Id);
            SetStatus($"Заметка добавлена к паре «{pair.SubjectName}». Введите текст и нажмите «Сохранить»");
        });

        /// <summary>
        /// открывает заметку в разделе «Заметки»
        /// </summary>
        [RelayCommand]
        private void OpenNote(Note? note)
        {
            if (note is null)
                return;
            OpenNoteRequested?.Invoke(note.Id);
        }
        /// <summary>
        /// прикрепляет файл к паре. Если у пары еще нет заметки,
        /// создается заметка «Файлы пары», к ней и добавляется файл
        /// </summary>
        [RelayCommand]
        private void AttachFileToPair(PairRow? pair) => Run(() =>
        {
            if (pair is null)
                return;

            var dialog = new OpenFileDialog
            {
                Title = $"Файл к паре {pair.PairText} ({pair.SubjectName})",
                CheckFileExists = true
            };
            if (dialog.ShowDialog() != true)
                return;
            var note = _database.GetNotes()
                .FirstOrDefault(item => item.ScheduleItemId == pair.Id);

            note ??= _database.AddNote(
                $"Файлы: {pair.SubjectName}, пара {pair.PairText}",
                string.Empty,
                pair.SubjectId,
                pair.Id);

            _database.AddAttachment(note.Id, dialog.FileName);
            LoadSchedule();
            NotesChanged?.Invoke();
            SetStatus($"Файл «{Path.GetFileName(dialog.FileName)}» прикреплен к паре");
        });

        /// <summary>
        /// открывает прикрепленный файл
        /// </summary>
        [RelayCommand]
        private void OpenFile(FileAttachment? attachment) => Run(() =>
        {
            if (attachment is null)
                return;
            FileOpener.Open(attachment);
        });

        /// <summary>
        /// добавляет домашнее задание к выбранной паре
        /// </summary>
        [RelayCommand]
        private void AddHomework() => Run(() =>
        {
            if (SelectedPair is null)
            {
                SetStatus("Выберите пару в расписании");
                return;
            }

            if (string.IsNullOrWhiteSpace(NewHomeworkTitle))
            {
                SetStatus("Введите название задания");
                return;
            }

            var homework = _database.AddHomeworkForPair(NewHomeworkTitle, SelectedPair.Id);
            NewHomeworkTitle = string.Empty;
            LoadSchedule();
            HomeworksChanged?.Invoke();
            SetStatus($"Задание «{homework.Title}» добавлено. Сдать: {homework.PutDate:dd.MM.yyyy}");
        });
    }
}
