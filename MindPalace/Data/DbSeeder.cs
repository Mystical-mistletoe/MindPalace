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
            var programming = new Subject
            {
                Name = "Программирование",
                Teacher = "Егурнова Е.Н.",
                ExamType = ExamType.Exam
            };
            var databases = new Subject
            {
                Name = "Базы данных",
                Teacher = "Егурнова Е.Н.",
                ExamType = ExamType.DiffZachet
            };
            var mobile = new Subject
            {
                Name = "Мобильные приложения",
                Teacher = "Лукьяненко О.В.",
                ExamType = ExamType.Zachet
            };
            db.Subjects.Add(programming);
            db.Subjects.Add(databases);
            db.Subjects.Add(mobile);
            var today = DateTime.Today;
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            db.Weeks.Add(new Week
            {
                Number = 1,
                StartDate = monday
            });
            db.BellSchedules.Add(new BellSchedule { PairNumber = 1, StartTime = new TimeSpan(8, 30, 0), EndTime = new TimeSpan(10, 0, 0) });
            db.BellSchedules.Add(new BellSchedule { PairNumber = 2, StartTime = new TimeSpan(10, 10, 0), EndTime = new TimeSpan(11, 40, 0) });
            db.BellSchedules.Add(new BellSchedule { PairNumber = 3, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(13, 30, 0) });

            db.SaveChanges();
        }
    }
}