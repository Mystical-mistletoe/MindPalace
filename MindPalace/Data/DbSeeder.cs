using MindPalace.Models;

namespace MindPalace.Data
{
    public static class DbSeeder
    {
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
            var rov = AddSubject(db, "РОВ", "-", ExamType.None);
            db.SaveChanges();

            AddBells(db);
            var week = new Week
            {
                Number = 1,
                StartDate = GetMonday(DateTime.Today)
            };
            db.Weeks.Add(week);
            db.SaveChanges();

            AddItems(db, week, programming, os, mobile, english, economy, sport, system, rov);
            AddHomeworks(db, programming, os, economy);
            AddTasks(db, programming);
            AddNotes(db);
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
            AddBell(db, 1, 8, 30, 10, 0);
            AddBell(db, 2, 10, 10, 11, 40);
            AddBell(db, 3, 12, 0, 13, 30);

            // понедельник: РОВ между 3 и 4 парой и свои 4-5 пары
            AddBell(db, 3.5m, 13, 45, 14, 15, DayOfWeek.Monday);
            AddBell(db, 4, 14, 25, 15, 55, DayOfWeek.Monday);
            AddBell(db, 5, 16, 5, 17, 35, DayOfWeek.Monday);

            // вторник-суббота: 4-6 пары
            var days = new[]
            {
                DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday
            };
            foreach (var day in days)
            {
                AddBell(db, 4, 14, 0, 15, 30, day);
                AddBell(db, 5, 15, 40, 17, 10, day);
                AddBell(db, 6, 17, 15, 18, 45, day);
            }
        }

        private static void AddBell(AppDbContext db, decimal pairNumber,
            int startHour, int startMinute, int endHour, int endMinute,
            DayOfWeek? day = null)
        {
            db.BellSchedules.Add(new BellSchedule
            {
                PairNumber = pairNumber,
                StartTime = new TimeSpan(startHour, startMinute, 0),
                EndTime = new TimeSpan(endHour, endMinute, 0),
                DayOfWeek = day
            });
        }

        private static void AddItems(AppDbContext db, Week week,
            Subject programming, Subject os, Subject mobile, Subject english,
            Subject economy, Subject sport, Subject system, Subject rov)
        {
            // понедельник
            AddItem(db, week, programming, DayOfWeek.Monday, 2, "ПК-34");
            AddItem(db, week, os, DayOfWeek.Monday, 3, "ОК-402");
            AddItem(db, week, rov, DayOfWeek.Monday, 0, "ОК-207");
            AddItem(db, week, mobile, DayOfWeek.Monday, 4, "ОК-410");

            // вторник
            AddItem(db, week, english, DayOfWeek.Tuesday, 2, "ОК-311");
            AddItem(db, week, programming, DayOfWeek.Tuesday, 3, "ОК-409");
            AddItem(db, week, economy, DayOfWeek.Tuesday, 4, "ОК-302");

            // среда
            AddItem(db, week, programming, DayOfWeek.Wednesday, 4, "ОК-409");
            AddItem(db, week, os, DayOfWeek.Wednesday, 5, "ОК-402");

            // четверг
            AddItem(db, week, economy, DayOfWeek.Thursday, 4, "ОК-302");
            AddItem(db, week, programming, DayOfWeek.Thursday, 5, "ПК-34");
            AddItem(db, week, programming, DayOfWeek.Thursday, 6, "ПК-34");

            // пятница
            AddItem(db, week, sport, DayOfWeek.Friday, 3, "Спортзал");
            AddItem(db, week, economy, DayOfWeek.Friday, 4, "ОК-302");
            AddItem(db, week, os, DayOfWeek.Friday, 5, "ОК-402");
            AddItem(db, week, programming, DayOfWeek.Friday, 6, "ОК-409");

            // суббота
            AddItem(db, week, programming, DayOfWeek.Saturday, 3, "ОК-409");
            AddItem(db, week, programming, DayOfWeek.Saturday, 4, "ОК-409");
            AddItem(db, week, system, DayOfWeek.Saturday, 5, "ОК-207");
        }

        private static void AddItem(AppDbContext db, Week week, Subject subject,
            DayOfWeek day, decimal pairNumber, string room)
        {
            db.ScheduleItems.Add(new ScheduleItem
            {
                WeekId = week.Id,
                SubjectId = subject.Id,
                DayOfWeek = day,
                PairNumber = pairNumber,
                Room = room
            });
        }

        private static void AddHomeworks(AppDbContext db, Subject programming, Subject os, Subject economy)
        {
            db.Homeworks.Add(new Homework
            {
                Title = "Курсовая работа: пояснительная записка",
                SubjectId = programming.Id,
                StartDate = DateTime.Today.AddDays(-7),
                PutDate = DateTime.Today.AddDays(7)
            });
            db.Homeworks.Add(new Homework
            {
                Title = "Оформление отчета",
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
            db.TaskComponents.Add(new Subtask { Title = "Решить практику", ParentId = exam.Id });
            db.TaskComponents.Add(new Subtask { Title = "Разобрать вопросы", ParentId = exam.Id });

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

        private static void AddNotes(AppDbContext db)
        {
            db.Notes.Add(new Note
            {
                Title = "Расписание звонков",
                Content = "Пн: 1) 08:30–10:00, 2) 10:10–11:40, 3) 12:00–13:30, " +
                          "РОВ 13:45–14:15, 4) 14:25–15:55, 5) 16:05–17:35. " +
                          "Вт–Сб: 4) 14:00–15:30, 5) 15:40–17:10, 6) 17:15–18:45."
            });
            db.Notes.Add(new Note
            {
                Title = "Вопросы к экзамену",
                Content = "Повторить темы 1–31, разобрать практические задания, подготовить ответы на вопросы."
            });
        }

    }
}