using MindPalace.Models;

namespace MindPalace.Data
{
    /// <summary>
    /// заполняет пустую базу демонстрационными данными:
    /// реальным расписанием, звонками, заметками, задачами и домашними заданиями
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>
        /// добавляет демонстрационные данные, если база еще пуста
        /// </summary>
        public static void Seed(AppDbContext db)
        {
            if (db.Subjects.Any())
            {
                return;
            }

            var programming = AddSubject(db, "МДК 01.01 Разработка программных модулей", "Егурнова Е.Н.", ExamType.Exam);
            var os = AddSubject(db, "Операционные системы и среды", "Терехов И.В.", ExamType.DiffZachet);
            var mobile = AddSubject(db, "МДК 01.03 Разработка мобильных приложений", "Лукьяненко О.В.", ExamType.DiffZachet);
            var english = AddSubject(db, "Иностранный язык в профессиональной деятельности", "Андрущенко Т.С.", ExamType.DiffZachet);
            var economy = AddSubject(db, "Экономика отрасли", "Беляев А.А.", ExamType.DiffZachet);
            var sport = AddSubject(db, "Физическая культура", "Сазонов А.Н.", ExamType.Zachet);
            var system = AddSubject(db, "МДК 01.04 Системное программирование", "Коноводов Н.С.", ExamType.Exam);
            var rov = AddSubject(db, "РОВ", "Бухарова Э.Э.", ExamType.None);
            db.SaveChanges();

            AddBells(db);

            var week = new Week
            {
                Number = 1,
                StartDate = GetMonday(DateTime.Today)
            };
            db.Weeks.Add(week);
            db.SaveChanges();

            // понедельник
            var monProgramming = AddItem(db, week, programming, DayOfWeek.Monday, 2m, "ПК-34");
            var monOs = AddItem(db, week, os, DayOfWeek.Monday, 3m, "ОК-402");
            var monRov = AddItem(db, week, rov, DayOfWeek.Monday, 3.5m, "ОК-207");
            AddItem(db, week, mobile, DayOfWeek.Monday, 4m, "ОК-410");

            // вторник
            AddItem(db, week, english, DayOfWeek.Tuesday, 2m, "ОК-311");
            var tueProgramming = AddItem(db, week, programming, DayOfWeek.Tuesday, 3m, "ОК-409");
            AddItem(db, week, economy, DayOfWeek.Tuesday, 4m, "ОК-302");

            // среда
            AddItem(db, week, programming, DayOfWeek.Wednesday, 4m, "ОК-409");
            AddItem(db, week, os, DayOfWeek.Wednesday, 5m, "ОК-402");

            // четверг
            AddItem(db, week, economy, DayOfWeek.Thursday, 4m, "ОК-302");
            var thuProgramming = AddItem(db, week, programming, DayOfWeek.Thursday, 5m, "ПК-34");
            AddItem(db, week, programming, DayOfWeek.Thursday, 6m, "ПК-34");

            // пятница
            AddItem(db, week, sport, DayOfWeek.Friday, 3m, "Спортзал");
            AddItem(db, week, economy, DayOfWeek.Friday, 4m, "ОК-302");
            var friOs = AddItem(db, week, os, DayOfWeek.Friday, 5m, "ОК-402");
            AddItem(db, week, programming, DayOfWeek.Friday, 6m, "ОК-409");

            // суббота
            AddItem(db, week, programming, DayOfWeek.Saturday, 3m, "ОК-409");
            AddItem(db, week, programming, DayOfWeek.Saturday, 4m, "ОК-409");
            AddItem(db, week, system, DayOfWeek.Saturday, 5m, "ОК-207");

            db.SaveChanges();

            AddNotes(db, monProgramming, tueProgramming, monRov);
            AddHomeworks(db, week, programming, os, economy, monProgramming, tueProgramming, thuProgramming, monOs, friOs);
            AddTasks(db, programming);
            db.SaveChanges();
        }

        private static Subject AddSubject(AppDbContext db, string name, string teacher, ExamType examType)
        {
            var subject = new Subject { Name = name, Teacher = teacher, ExamType = examType };
            db.Subjects.Add(subject);
            return subject;
        }

        private static DateTime GetMonday(DateTime date)
        {
            return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        }

        private static void AddBells(AppDbContext db)
        {
            // 1-3 пара одинаковая во все дни
            AddBell(db, 1m, 8, 30, 10, 0);
            AddBell(db, 2m, 10, 10, 11, 40);
            AddBell(db, 3m, 12, 0, 13, 30);

            // понедельник: РОВ между 3 и 4 парой и свои 4-5 пары
            AddBell(db, 3.5m, 13, 45, 14, 15, DayOfWeek.Monday);
            AddBell(db, 4m, 14, 25, 15, 55, DayOfWeek.Monday);
            AddBell(db, 5m, 16, 5, 17, 35, DayOfWeek.Monday);

            // вторник-суббота: 4-6 пары
            var days = new[]
            {
                DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday
            };
            foreach (var day in days)
            {
                AddBell(db, 4m, 14, 0, 15, 30, day);
                AddBell(db, 5m, 15, 40, 17, 10, day);
                AddBell(db, 6m, 17, 15, 18, 45, day);
            }

            db.SaveChanges();
        }

        private static void AddBell(AppDbContext db, decimal pairNumber,
            int startHour, int startMinute, int endHour, int endMinute,
            DayOfWeek? day = null)
        {
            db.Bells.Add(new BellSchedule
            {
                PairNumber = pairNumber,
                StartTime = new TimeSpan(startHour, startMinute, 0),
                EndTime = new TimeSpan(endHour, endMinute, 0),
                DayOfWeek = day
            });
        }

        private static ScheduleItem AddItem(AppDbContext db, Week week, Subject subject,
            DayOfWeek day, decimal pairNumber, string room)
        {
            var item = new ScheduleItem
            {
                WeekId = week.Id,
                SubjectId = subject.Id,
                DayOfWeek = day,
                PairNumber = pairNumber,
                Room = room
            };
            db.ScheduleItems.Add(item);
            return item;
        }

        private static void AddNotes(
            AppDbContext db,
            ScheduleItem monProgramming,
            ScheduleItem tueProgramming,
            ScheduleItem monRov)
        {
            db.Notes.Add(new Note
            {
                Title = "Расписание звонков",
                Content = "Пн: 1) 08:30–10:00, 2) 10:10–11:40, 3) 12:00–13:30, " +
                          "РОВ 13:45–14:15, 4) 14:25–15:55, 5) 16:05–17:35. " +
                          "Вт–Сб: 4) 14:00–15:30, 5) 15:40–17:10, 6) 17:15–18:45"
            });
            db.Notes.Add(new Note
            {
                Title = "Вопросы к экзамену",
                Content = "Повторить темы 1–31, разобрать практические задания, подготовить ответы на вопросы"
            });
            db.Notes.Add(new Note
            {
                Title = "Модули и пространства имён",
                Content = "Повторить разбиение программы на модули, подключение пространств имён и сборку проекта",
                SubjectId = monProgramming.SubjectId,
                ScheduleItemId = monProgramming.Id
            });
            db.Notes.Add(new Note
            {
                Title = "Практика: рефакторинг кода",
                Content = "Выделить методы, убрать дублирование, проверить обработку ошибок",
                SubjectId = tueProgramming.SubjectId,
                ScheduleItemId = tueProgramming.Id
            });
            db.Notes.Add(new Note
            {
                Title = "Тема занятия РОВ",
                Content = "Подготовить краткое сообщение о государственных символах и памятных датах",
                SubjectId = monRov.SubjectId,
                ScheduleItemId = monRov.Id
            });
        }

        private static void AddHomeworks(
            AppDbContext db,
            Week week,
            Subject programming,
            Subject os,
            Subject economy,
            ScheduleItem monProgramming,
            ScheduleItem tueProgramming,
            ScheduleItem thuProgramming,
            ScheduleItem monOs,
            ScheduleItem friOs)
        {
            db.Homeworks.Add(new Homework
            {
                Title = "Курсовая работа: пояснительная записка",
                SubjectId = programming.Id,
                StartDate = DateTime.Today.AddDays(-7),
                PutDate = DateTime.Today.AddDays(7),
                PutScheduleItemId = monProgramming.Id
            });
            db.Homeworks.Add(new Homework
            {
                Title = "Оформление отчета по лабораторной работе",
                SubjectId = os.Id,
                StartDate = DateTime.Today.AddDays(-9),
                PutDate = DateTime.Today.AddDays(-2)
            });
            db.Homeworks.Add(new Homework
            {
                Title = "Доклад по экономике отрасли",
                SubjectId = economy.Id,
                StartDate = DateTime.Today.AddDays(-16),
                PutDate = DateTime.Today.AddDays(-5),
                SubDate = DateTime.Today.AddDays(-7)
            });
            db.Homeworks.Add(new Homework
            {
                Title = "Практическая работа 2",
                SubjectId = programming.Id,
                StartDate = week.GetDate(DayOfWeek.Tuesday),
                PutDate = week.GetDate(DayOfWeek.Thursday),
                PutScheduleItemId = tueProgramming.Id,
                TakeScheduleItemId = thuProgramming.Id
            });
            db.Homeworks.Add(new Homework
            {
                Title = "Сообщение «Процессы операционной системы»",
                SubjectId = os.Id,
                StartDate = week.GetDate(DayOfWeek.Monday),
                PutDate = week.GetDate(DayOfWeek.Friday),
                PutScheduleItemId = monOs.Id,
                TakeScheduleItemId = friOs.Id
            });
        }

        private static void AddTasks(AppDbContext db, Subject programming)
        {
            var exam = new TaskItem
            {
                Title = "Подготовка к экзамену по МДК 01.01",
                Deadline = DateTime.Today.AddDays(10),
                SubjectId = programming.Id
            };
            db.TaskComponents.Add(exam);
            db.SaveChanges();

            db.TaskComponents.Add(new Subtask { Title = "Повторить теорию", ParentId = exam.Id, IsCompleted = true });
            db.TaskComponents.Add(new Subtask { Title = "Разобрать вопросы", ParentId = exam.Id });
            db.SaveChanges();

            var practice = new Subtask { Title = "Решить практику", ParentId = exam.Id };
            db.TaskComponents.Add(practice);
            db.SaveChanges();

            db.TaskComponents.Add(new Subtask { Title = "Задачи на массивы", ParentId = practice.Id, IsCompleted = true });
            db.TaskComponents.Add(new Subtask { Title = "Задачи на строки", ParentId = practice.Id });

            var course = new TaskItem
            {
                Title = "Курсовой проект",
                Deadline = DateTime.Today.AddDays(5),
                SubjectId = programming.Id
            };
            db.TaskComponents.Add(course);
            db.SaveChanges();

            db.TaskComponents.Add(new Subtask { Title = "Написать раздел 2", ParentId = course.Id });
            db.TaskComponents.Add(new Subtask { Title = "Оформить приложения", ParentId = course.Id });
        }
    }
}
