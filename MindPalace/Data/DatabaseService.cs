using System.Data;
using System.IO;
using Microsoft.EntityFrameworkCore;
using MindPalace.Models;

namespace MindPalace.Data
{
    /// <summary>
    /// единая точка доступа к данным — реализация паттерна «Фасад»
    /// модель представления работает только с этим классом и не знает про EF Core
    /// </summary>
    public class DatabaseService
    {
        private readonly DbContextOptions<AppDbContext> _options;

        /// <summary>
        /// путь к файлу базы данных
        /// </summary>
        public string DatabasePath { get; }

        /// <summary>
        /// создает сервис с базой данных в папке пользователя
        /// </summary>
        public DatabaseService()
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MindPalace");
            Directory.CreateDirectory(folder);
            DatabasePath = Path.Combine(folder, "mindpalace.db");
            _options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={DatabasePath}")
                .Options;
        }

        /// <summary>
        /// создает сервис с заданными параметрами подключения
        /// </summary>
        public DatabaseService(DbContextOptions<AppDbContext> options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            DatabasePath = string.Empty;
        }

        /// <summary>
        /// создает сервис и сразу готовит базу данных
        /// </summary>
        public static DatabaseService CreateInitialized()
        {
            var database = new DatabaseService();
            database.Init();
            return database;
        }

        /// <summary>
        /// создает базу данных при первом запуске и заполняет ее демо-данными
        /// </summary>
        public void Init()
        {
            using var db = CreateContext();
            db.Database.EnsureCreated();
            EnsureSubjectTotalHoursColumn(db);
            DbSeeder.Seed(db);
        }
        /// <summary>
        /// добавляет столбец TotalHours в таблицу Subjects для баз, созданных
        /// до появления общего количества часов у предмета
        /// </summary>
        private static void EnsureSubjectTotalHoursColumn(AppDbContext db)
        {
            var connection = db.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;

            if (shouldClose)
                connection.Open();

            try
            {
                var hasColumn = false;
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "PRAGMA table_info('Subjects');";
                    using var reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        if (string.Equals(reader.GetString(1), "TotalHours", StringComparison.OrdinalIgnoreCase))
                        {
                            hasColumn = true;
                            break;
                        }
                    }
                }

                if (!hasColumn)
                {
                    using var alter = connection.CreateCommand();
                    alter.CommandText = "ALTER TABLE Subjects ADD COLUMN TotalHours INTEGER NOT NULL DEFAULT 0;";
                    alter.ExecuteNonQuery();
                }
            }
            finally
            {
                if (shouldClose)
                    connection.Close();
            }
        }

        /// <summary>
        /// создает новый контекст базы данных
        /// каждая операция получает свой контекст, поэтому данные не «залипают»
        /// </summary>
        private AppDbContext CreateContext()
        {
            return new AppDbContext(_options);
        }
        /// <summary>
        /// возвращает все предметы, отсортированные по названию
        /// </summary>
        public List<Subject> GetSubjects()
        {
            using var db = CreateContext();
            return db.Subjects.OrderBy(subject => subject.Name).ToList();
        }

        /// <summary>
        /// добавляет новый предмет
        /// </summary>
        public Subject AddSubject(string name, string teacher = "")
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Название предмета не может быть пустым", nameof(name));

            using var db = CreateContext();
            var normalized = name.Trim();

            if (db.Subjects.Any(subject => subject.Name == normalized))
                throw new InvalidOperationException($"Предмет «{normalized}» уже существует");
            var created = new Subject
            {
                Name = normalized,
                Teacher = (teacher ?? string.Empty).Trim()
            };

            db.Subjects.Add(created);
            db.SaveChanges();
            return created;
        }

        /// <summary>
        /// сохраняет тип итогового испытания и общее количество часов предмета
        /// </summary>
        public void UpdateSubject(int subjectId, ExamType examType, int totalHours)
        {
            if (totalHours < 0 || totalHours > 10000)
            {
                throw new ArgumentException(
                    "Количество часов должно быть целым числом от 0 до 10000",
                    nameof(totalHours));
            }

            using var db = CreateContext();
            var subject = db.Subjects.Find(subjectId)
                ?? throw new InvalidOperationException("Предмет не найден");

            subject.ExamType = examType;
            subject.TotalHours = totalHours;
            db.SaveChanges();
        }

        /// <summary>
        /// возвращает все учебные недели по возрастанию номера
        /// </summary>
        public List<Week> GetWeeks()
        {
            using var db = CreateContext();
            return db.Weeks.OrderBy(week => week.Number).ToList();
        }

        /// <summary>
        /// добавляет учебную неделю. Дата начала приводится к понедельнику
        /// </summary>
        public Week AddWeek(int number, DateTime startDate)
        {
            if (number <= 0)
                throw new ArgumentException("Номер недели должен быть больше нуля", nameof(number));

            if (startDate == default)
                throw new ArgumentException("Дата начала недели не задана", nameof(startDate));
            // понедельник той же недели: воскресенье — 0, понедельник — 1
            var monday = startDate.Date.AddDays(-(((int)startDate.DayOfWeek + 6) % 7));

            using var db = CreateContext();
            if (db.Weeks.Any(week => week.Number == number))
                throw new InvalidOperationException($"Неделя {number} уже есть в расписании");

            var created = new Week { Number = number, StartDate = monday };
            db.Weeks.Add(created);
            db.SaveChanges();
            return created;
        }

        /// <summary>
        /// возвращает пары выбранной недели с предметом и неделей
        /// </summary>
        public List<ScheduleItem> GetScheduleItems(int weekId)
        {
            using var db = CreateContext();
            var items = db.ScheduleItems
                .Include(item => item.Subject)
                .Include(item => item.Week)
                .Where(item => item.WeekId == weekId)
                .ToList();

            return items
                .OrderBy(item => DayNames.Index(item.DayOfWeek))
                .ThenBy(item => item.PairNumber)
                .ToList();
        }

        /// <summary>
        /// возвращает все пары расписания со сведениями о неделе и предмете
        /// </summary>
        public List<ScheduleItem> GetAllScheduleItems()
        {
            using var db = CreateContext();
            return db.ScheduleItems
                .Include(item => item.Subject)
                .Include(item => item.Week)
                .ToList();
        }

        /// <summary>
        /// добавляет пару в расписание выбранной недели и возвращает ее идентификатор
        /// </summary>
        public int AddScheduleItem(
            int weekId,
            int subjectId,
            DayOfWeek day,
            decimal pairNumber,
            string room)
        {
            ValidatePairNumber(pairNumber);

            using var db = CreateContext();
            EnsureWeekExists(db, weekId);
            EnsureSubjectExists(db, subjectId);
            EnsurePairSlotFree(db, weekId, day, pairNumber);

            var item = new ScheduleItem
            {
                WeekId = weekId,
                DayOfWeek = day,
                PairNumber = pairNumber,
                SubjectId = subjectId,
                Room = (room ?? string.Empty).Trim()
            };

            db.ScheduleItems.Add(item);
            db.SaveChanges();
            return item.Id;
        }

        /// <summary>
        /// изменяет существующую пару расписания
        /// </summary>
        public void UpdateScheduleItem(
            int id,
            int subjectId,
            DayOfWeek day,
            decimal pairNumber,
            string room)
        {
            ValidatePairNumber(pairNumber);

            using var db = CreateContext();
            var pair = db.ScheduleItems.Find(id)
                ?? throw new InvalidOperationException("Пара не найдена");
            EnsureSubjectExists(db, subjectId);
            EnsurePairSlotFree(db, pair.WeekId, day, pairNumber, id);
            pair.DayOfWeek = day;
            pair.PairNumber = pairNumber;
            pair.SubjectId = subjectId;
            pair.Room = (room ?? string.Empty).Trim();
            db.SaveChanges();
        }

        /// <summary>
        /// удаляет пару из расписания
        /// связанные домашние задания остаются, но теряют ссылку на пару
        /// </summary>
        public void DeleteScheduleItem(int id)
        {
            using var db = CreateContext();
            var pair = db.ScheduleItems.Find(id);
            if (pair is null)
                return;

            db.ScheduleItems.Remove(pair);
            db.SaveChanges();
        }

        /// <summary>
        /// ставит предмет в ячейку недели: создает пару, меняет предмет или удаляет пару
        /// </summary>
        public void SetPairSubject(int weekId, DayOfWeek day, decimal pairNumber, int? subjectId)
        {
            ValidatePairNumber(pairNumber);

            using var db = CreateContext();
            EnsureWeekExists(db, weekId);

            var pair = db.ScheduleItems.FirstOrDefault(item =>
                item.WeekId == weekId && item.DayOfWeek == day && item.PairNumber == pairNumber);

            if (subjectId is null)
            {
                if (pair is not null)
                {
                    db.ScheduleItems.Remove(pair);
                    db.SaveChanges();
                }

                return;
            }

            EnsureSubjectExists(db, subjectId.Value, "Предмет не найден");

            if (pair is null)
            {
                db.ScheduleItems.Add(new ScheduleItem
                {
                    WeekId = weekId,
                    DayOfWeek = day,
                    PairNumber = pairNumber,
                    SubjectId = subjectId.Value,
                    Room = string.Empty
                });
            }
            else
                pair.SubjectId = subjectId.Value;
            db.SaveChanges();
        }

        /// <summary>
        /// проверяет, что номер пары входит в допустимый диапазон
        /// </summary>
        private static void ValidatePairNumber(decimal pairNumber)
        {
            if (pairNumber <= 0 || pairNumber > 12)
                throw new ArgumentException(
                    "Номер пары должен быть больше 0 и не больше 12",
                    nameof(pairNumber));
        }

        /// <summary>
        /// проверяет, что неделя существует
        /// </summary>
        private static void EnsureWeekExists(AppDbContext db, int weekId)
        {
            if (!db.Weeks.Any(week => week.Id == weekId))
                throw new InvalidOperationException("Неделя не найдена");
        }

        /// <summary>
        /// проверяет, что предмет существует
        /// </summary>
        private static void EnsureSubjectExists(
            AppDbContext db,
            int subjectId,
            string message = "Сначала выберите предмет")
        {
            if (!db.Subjects.Any(subject => subject.Id == subjectId))
                throw new InvalidOperationException(message);
        }

        /// <summary>
        /// проверяет, что в этот день и номер пары еще нет другой пары
        /// </summary>
        private static void EnsurePairSlotFree(
            AppDbContext db,
            int weekId,
            DayOfWeek day,
            decimal pairNumber,
            int? exceptId = null)
        {
            if (db.ScheduleItems.Any(item =>
                    item.Id != exceptId
                    && item.WeekId == weekId
                    && item.DayOfWeek == day
                    && item.PairNumber == pairNumber))
            {
                throw new InvalidOperationException(
                    $"На {DayNames.Get(day).ToLower()} пара № {PairNumbers.Format(pairNumber)} уже стоит в расписании");
            }
        }

        /// <summary>
        /// возвращает все звонки: сначала по номеру пары, затем по дню недели
        /// </summary>
        public List<BellSchedule> GetBells()
        {
            using var db = CreateContext();
            return db.Bells
                .ToList()
                .OrderBy(bell => bell.PairNumber)
                .ThenBy(bell => bell.DayOfWeek)
                .ToList();
        }

        /// <summary>
        /// добавляет звонок для всех дней или для конкретного дня недели
        /// </summary>
        public BellSchedule AddBell(DayOfWeek? day, decimal pairNumber, TimeSpan start, TimeSpan end)
        {
            ValidateBell(pairNumber, start, end);
            using var db = CreateContext();
            EnsureBellSlotFree(db, day, pairNumber);

            var created = new BellSchedule
            {
                DayOfWeek = day,
                PairNumber = pairNumber,
                StartTime = start,
                EndTime = end
            };

            db.Bells.Add(created);
            db.SaveChanges();
            return created;
        }

        /// <summary>
        /// изменение уже существующего звонка
        /// </summary>
        public void UpdateBell(int bellId, DayOfWeek? day, decimal pairNumber, TimeSpan start, TimeSpan end)
        {
            ValidateBell(pairNumber, start, end);
            using var db = CreateContext();
            var bell = db.Bells.Find(bellId)
                ?? throw new InvalidOperationException("Звонок не найден");

            EnsureBellSlotFree(db, day, pairNumber, bellId);
            bell.DayOfWeek = day;
            bell.PairNumber = pairNumber;
            bell.StartTime = start;
            bell.EndTime = end;
            db.SaveChanges();
        }

        /// <summary>
        /// удаляет звонок
        /// </summary>
        public void DeleteBell(int bellId)
        {
            using var db = CreateContext();
            var bell = db.Bells.Find(bellId);
            if (bell is null)
                return;
            db.Bells.Remove(bell);
            db.SaveChanges();
        }

        /// <summary>проверяет, что звонок для этого дня и номера пары еще не задан</summary>
        private static void EnsureBellSlotFree(
            AppDbContext db,
            DayOfWeek? day,
            decimal pairNumber,
            int? exceptId = null)
        {
            if (db.Bells.Any(bell =>
                    bell.Id != exceptId && bell.DayOfWeek == day && bell.PairNumber == pairNumber))
                throw new InvalidOperationException(
                    $"Звонок для «{(day is null ? "все дни" : DayNames.Get(day.Value).ToLower())}» и пары {PairNumbers.Format(pairNumber)} уже задан");
        }

        /// <summary>
        /// проверяет номер пары и время звонка
        /// </summary>
        private static void ValidateBell(decimal pairNumber, TimeSpan start, TimeSpan end)
        {
            ValidatePairNumber(pairNumber);
            if (start >= end)
                throw new ArgumentException("Время начала должно быть раньше времени окончания");
        }

        /// <summary>
        /// возвращает заметки, которые не удалены, вместе с парой, предметом пары и файлами
        /// поиск выполняется без учета регистра, в том числе для русских букв
        /// </summary>
        public List<Note> GetNotes(string? search = null)
        {
            return GetNotesByState(search, deleted: false);
        }

        /// <summary>
        /// возвращает удаленные заметки из корзины вместе с парой, предметом пары и файлами
        /// поиск выполняется без учета регистра, в том числе для русских букв
        /// </summary>
        public List<Note> GetDeletedNotes(string? search = null)
        {
            return GetNotesByState(search, deleted: true);
        }

        /// <summary>
        /// загружает заметки с нужным признаком удаления и при необходимости фильтрует их по поиску
        /// </summary>
        private List<Note> GetNotesByState(string? search, bool deleted)
        {
            using var db = CreateContext();
            var notes = db.Notes
                .Include(note => note.Subject)
                .Include(note => note.ScheduleItem!)
                    .ThenInclude(item => item.Week)
                .Include(note => note.ScheduleItem!)
                    .ThenInclude(item => item.Subject)
                .Include(note => note.Attachments)
                .Where(note => note.IsDeleted == deleted)
                .OrderByDescending(note => note.CreatedAt)
                .ToList();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();
                notes = notes
                    .Where(note =>
                        note.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
                        || note.Content.Contains(text, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            return notes;
        }

        /// <summary>
        /// создает новую заметку
        /// </summary>
        public Note AddNote(string title, string content, int? subjectId, int? scheduleItemId)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Заголовок заметки не может быть пустым", nameof(title));
            using var db = CreateContext();
            var note = new Note
            {
                Title = title.Trim(),
                Content = content ?? string.Empty,
                SubjectId = subjectId,
                ScheduleItemId = scheduleItemId,
                CreatedAt = DateTime.Now
            };
            db.Notes.Add(note);
            db.SaveChanges();
            return note;
        }

        /// <summary>
        /// сохраняет изменения существующей заметки
        /// </summary>
        public void UpdateNote(
            int noteId,
            string title,
            string content,
            int? subjectId,
            int? scheduleItemId)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Заголовок заметки не может быть пустым", nameof(title));

            using var db = CreateContext();
            var note = db.Notes.Find(noteId)
                ?? throw new InvalidOperationException("Заметка не найдена");

            note.Title = title.Trim();
            note.Content = content ?? string.Empty;
            note.SubjectId = subjectId;
            note.ScheduleItemId = scheduleItemId;
            db.SaveChanges();
        }

        /// <summary>
        /// помечает заметку удаленной (мягкое удаление)
        /// </summary>
        public void DeleteNote(int noteId)
        {
            using var db = CreateContext();
            var note = db.Notes.Find(noteId);
            if (note is null)
                return;

            note.SoftDelete();
            db.SaveChanges();
        }

        /// <summary>
        /// возвращает удаленную заметку из корзины
        /// </summary>
        public void RestoreNote(int noteId)
        {
            using var db = CreateContext();
            var note = db.Notes.Find(noteId);
            if (note is null)
                return;
            note.Restore();
            db.SaveChanges();
        }

        /// <summary>
        /// удаляет заметку из корзины окончательно вместе с вложениями
        /// </summary>
        public void DeleteNotePermanently(int noteId)
        {
            using var db = CreateContext();
            var note = db.Notes
                .Include(item => item.Attachments)
                .FirstOrDefault(item => item.Id == noteId);

            if (note == null)
                return;

            db.Notes.Remove(note);
            db.SaveChanges();
        }

        /// <summary>
        /// возвращает файлы, прикрепленные к заметке
        /// </summary>
        public List<FileAttachment> GetAttachments(int noteId)
        {
            using var db = CreateContext();
            return db.Attachments
                .Where(file => file.NoteId == noteId)
                .OrderBy(file => file.FileName)
                .ToList();
        }

        /// <summary>
        /// прикрепляет файл к заметке
        /// </summary>
        public FileAttachment AddAttachment(int noteId, string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Путь к файлу не задан", nameof(filePath));
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл не найден на диске", filePath);
            var info = new FileInfo(filePath);
            using var db = CreateContext();
            var attachment = new FileAttachment
            {
                NoteId = noteId,
                FileName = info.Name,
                FilePath = info.FullName,
                SizeBytes = info.Length,
                AddedAt = DateTime.Now
            };
            db.Attachments.Add(attachment);
            db.SaveChanges();
            return attachment;
        }

        /// <summary>
        /// возвращает дерево задач: корневые задачи с вложенными подзадачами
        /// </summary>
        public List<TaskComponent> GetTaskTree()
        {
            using var db = CreateContext();
            var all = db.TaskComponents
                .AsNoTracking()
                .OrderBy(task => task.Title)
                .ToList();

            foreach (var task in all)
                task.Children.Clear();
            var byId = all.ToDictionary(task => task.Id);
            var roots = new List<TaskComponent>();

            foreach (var task in all)
            {
                if (task.ParentId is int parentId && byId.TryGetValue(parentId, out var parent))
                    parent.Children.Add(task);
                else
                    roots.Add(task);
            }
            return roots;
        }

        /// <summary>
        /// добавляет корневую задачу
        /// </summary>
        public TaskItem AddTask(string title, int? subjectId, DateTime deadline)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Название задачи не может быть пустым", nameof(title));
            }

            using var db = CreateContext();
            var task = new TaskItem
            {
                Title = title.Trim(),
                SubjectId = subjectId,
                Deadline = deadline.Date,
                Status = TaskState.New
            };

            db.TaskComponents.Add(task);
            db.SaveChanges();
            return task;
        }

        /// <summary>
        /// добавляет подзадачу к выбранному элементу дерева
        /// </summary>
        public Subtask AddSubtask(int parentId, string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Название подзадачи не может быть пустым", nameof(title));
            using var db = CreateContext();
            if (!db.TaskComponents.Any(task => task.Id == parentId))
                throw new InvalidOperationException("Родительская задача не найдена");
            var subtask = new Subtask
            {
                Title = title.Trim(),
                ParentId = parentId
            };
            db.TaskComponents.Add(subtask);
            db.SaveChanges();
            return subtask;
        }

        /// <summary>
        /// меняет признак выполнения задачи или подзадачи
        /// при отметке родителя все вложенные элементы тоже отмечаются выполненными
        /// </summary>
        public void ToggleTask(int taskId)
        {
            using var db = CreateContext();
            var all = db.TaskComponents.ToList();
            var task = all.FirstOrDefault(item => item.Id == taskId);
            if (task == null)
                return;

            var newValue = !task.IsCompleted;
            var subtree = new List<TaskComponent>();
            CollectTaskWithChildren(all, taskId, subtree);

            foreach (var item in subtree)
            {
                item.IsCompleted = newValue;
                if (item is TaskItem taskItem)
                    taskItem.Status = newValue ? TaskState.Done : TaskState.New;
            }

            db.SaveChanges();
        }

        /// <summary>
        /// удаляет задачу или подзадачу вместе со всеми вложенными элементами
        /// </summary>
        public void DeleteTask(int taskId)
        {
            using var db = CreateContext();
            var all = db.TaskComponents.ToList();
            var toDelete = new List<TaskComponent>();
            CollectTaskWithChildren(all, taskId, toDelete);

            if (toDelete.Count == 0)
                return;

            db.TaskComponents.RemoveRange(toDelete);
            db.SaveChanges();
        }

        /// <summary>
        /// собирает элемент и всех его потомков: сначала дети, потом сам элемент
        /// </summary>
        private static void CollectTaskWithChildren(List<TaskComponent> all, int id, List<TaskComponent> result)
        {
            foreach (var child in all.Where(item => item.ParentId == id))
                CollectTaskWithChildren(all, child.Id, result);

            var task = all.FirstOrDefault(item => item.Id == id);
            if (task != null)
                result.Add(task);
        }

        /// <summary>
        /// возвращает общее количество задач и подзадач
        /// </summary>
        public int CountTasks()
        {
            using var db = CreateContext();
            return db.TaskComponents.Count();
        }

        /// <summary>
        /// возвращает домашние задания по возрастанию срока сдачи
        /// </summary>
        public List<Homework> GetHomeworks(bool onlyDebts = false)
        {
            using var db = CreateContext();
            var today = DateTime.Today;

            var query = db.Homeworks
                .Include(homework => homework.Subject)
                .Include(homework => homework.PutScheduleItem)
                .Include(homework => homework.TakeScheduleItem)
                .AsQueryable();

            if (onlyDebts)
            {
                query = query.Where(homework =>
                    homework.SubDate == null && homework.PutDate < today);
            }
            return query.OrderBy(homework => homework.PutDate).ToList();
        }

        /// <summary>добавляет домашнее задание с явно заданными датами</summary>
        public Homework AddHomework(string title, int subjectId, DateTime startDate, DateTime putDate)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Название задания не может быть пустым.", nameof(title));
            using var db = CreateContext();
            if (!db.Subjects.Any(subject => subject.Id == subjectId))
                throw new InvalidOperationException("Сначала выберите предмет");

            return AddHomeworkCore(db, title, subjectId, startDate, putDate, null, null);
        }

        /// <summary>
        /// добавляет домашнее задание к выбранной паре
        /// дата сдачи определяется по следующей паре того же предмета
        /// </summary>
        public Homework AddHomeworkForPair(string title, int scheduleItemId)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Название задания не может быть пустым", nameof(title));
            using var db = CreateContext();
            var pair = db.ScheduleItems
                .Include(item => item.Week)
                .FirstOrDefault(item => item.Id == scheduleItemId)
                ?? throw new InvalidOperationException("Пара не найдена");

            var startDate = pair.GetDate();
            var nextPair = FindNextPair(db, pair.SubjectId, startDate);
            var putDate = nextPair?.GetDate() ?? startDate.AddDays(7);

            return AddHomeworkCore(
                db,
                title,
                pair.SubjectId,
                startDate,
                putDate,
                pair.Id,
                nextPair?.Id);
        }
        private static Homework AddHomeworkCore(AppDbContext db, string title, int subjectId,
            DateTime startDate,
            DateTime putDate,
            int? putItemId,
            int? takeItemId)
        {
            var homework = new Homework
            {
                Title = title.Trim(),
                SubjectId = subjectId,
                StartDate = startDate.Date,
                PutDate = putDate.Date,
                PutScheduleItemId = putItemId,
                TakeScheduleItemId = takeItemId
            };
            if (!homework.IsValid())
                throw new InvalidOperationException("Дата сдачи не может быть раньше даты выдачи");
            db.Homeworks.Add(homework);
            db.SaveChanges();
            return homework;
        }

        private static ScheduleItem? FindNextPair(AppDbContext db, int subjectId, DateTime after)
        {
            var items = db.ScheduleItems
                .Include(item => item.Week)
                .Where(item => item.SubjectId == subjectId)
                .ToList();
            return items
                .Where(item => item.GetDate().Date > after.Date)
                .OrderBy(item => item.GetDate())
                .ThenBy(item => item.PairNumber)
                .FirstOrDefault();
        }

        /// <summary>
        /// ставит или снимает отметку о сдаче домашнего задания
        /// </summary>
        public void ToggleHomeworkSubmitted(int homeworkId)
        {
            using var db = CreateContext();
            var homework = db.Homeworks.Find(homeworkId)
                ?? throw new InvalidOperationException("Домашнее задание не найдено");

            if (homework.IsSub)
                homework.SubDate = null;
            else

                homework.MarkSub();

            db.SaveChanges();
        }

        /// <summary>
        /// удаляет дз
        /// </summary>
        public void DeleteHomework(int id)
        {
            using var db = CreateContext();
            var homework = db.Homeworks.FirstOrDefault(item => item.Id == id);
            if (homework == null)
                return;
            db.Homeworks.Remove(homework);
            db.SaveChanges();
        }

        /// <summary>
        /// считает количество долгов: просроченные и несданные задания
        /// </summary>
        public int CountDebts()
        {
            using var db = CreateContext();
            var today = DateTime.Today;
            return db.Homeworks.Count(homework =>
                homework.SubDate == null && homework.PutDate < today);
        }

    }
}
