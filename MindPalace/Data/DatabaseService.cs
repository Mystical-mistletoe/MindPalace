using Microsoft.EntityFrameworkCore;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Xaml;

namespace MindPalace.Data
{
    public class DatabaseService
    {
        public string DatabasePath { get; }

        private readonly DbContextOptions<AppDbContext> _options;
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

        public void Init()
        {
            using var db = new AppDbContext(_options);
            db.Database.EnsureCreated();
            DbSeeder.Seed(db);
        }

        /// <summary>
        ///добавляет предмет в базу
        /// </summary>
        public void AddSubject(string name, string teacher, ExamType examType)
        {
            using var db = new AppDbContext(_options);
            db.Subjects.Add(new Subject
            {
                Name = name,
                Teacher = teacher,
                ExamType = examType
            });
            db.SaveChanges();
        }
        public void UpdateSubject(int id, string name, string teacher, ExamType exam)
        {
            using var db = new AppDbContext(_options);
            var subject = db.Subjects.FirstOrDefault(item => item.Id == id);
            if (subject == null)
            {
                return;
            }
            subject.Name = name;
            subject.Teacher = teacher;
            subject.ExamType = exam;
            db.SaveChanges();
        }

        public void DeleteSubject(int id)
        {
            using var db = new AppDbContext(_options);

            var subject = db.Subjects.FirstOrDefault(item => item.Id == id);

            if (subject is null)
            {
                return;
            }

            db.Subjects.Remove(subject);
            db.SaveChanges();
        }

        /// <summary>
        /// возвращает все предметы отсортированные по названию
        /// </summary>
        public List<Subject> GetSubjects()
        {
            using var db = new AppDbContext(_options);

            return db.Subjects
                .OrderBy(subject => subject.Name)
                .ToList();
        }

        /// <summary>
        /// все звонки, отсортированные по номеру пары
        /// </summary>
        /// <returns></returns>
        public List<BellSchedule> GetBells()
        {
            using var db = new AppDbContext(_options);
            var bells = db.BellSchedules.ToList();
            return bells
                .OrderBy(bell => bell.DayOfWeek == null ? 0 : 1)
                .ThenBy(bell => bell.DayOfWeek)
                .ThenBy(bell => bell.PairNumber)
                .ToList();
        }
        /// <summary>
        /// добавление звонка в бд
        /// </summary>
        /// <param name="pairNumber"></param>
        public void AddBell(decimal pairNumber, TimeSpan start, TimeSpan end, DayOfWeek? day = null)
        {
            using var db = new AppDbContext(_options);
            db.BellSchedules.Add(new BellSchedule
            {
                PairNumber = pairNumber,
                StartTime = start,
                EndTime = end,
                DayOfWeek = day
            });
            db.SaveChanges();
        }
        /// <summary>
        /// изменение уже существующего звонка
        /// </summary>
        /// <param name="id"></param>
        /// <param name="pairNumber"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        public void UpdateBell(int id, decimal pairNumber, TimeSpan start, TimeSpan end, DayOfWeek? day = null)
        {
            using var db = new AppDbContext(_options);
            var bell = db.BellSchedules.FirstOrDefault(item => item.Id == id);

            if (bell == null)
                return;
            bell.PairNumber = pairNumber;
            bell.StartTime = start;
            bell.EndTime = end;
            bell.DayOfWeek = day;

            db.SaveChanges();
        }

        public void DeleteBell(int id)
        {
            using var db = new AppDbContext(_options);
            var bell = db.BellSchedules.FirstOrDefault(item => item.Id == id);
            if (bell is null)
                return;
            db.BellSchedules.Remove(bell);
            db.SaveChanges();
        }

        public List<Note> GetNotes()
        {
            using var db = new AppDbContext(_options);
            return db.Notes
                .Where(note => !note.IsDeleted)
                .OrderByDescending(note => note.CreatedAt)
                .ToList();
        }
        public void AddNote(string title, string content)
        {
            using var db = new AppDbContext(_options);
            db.Notes.Add(new Note
            {
                Title = title,
                Content = content
            });
            db.SaveChanges();
        }
        public void UpdateNote(int id, string title, string content)
        {
            using var db = new AppDbContext(_options);
            var note = db.Notes.FirstOrDefault(item => item.Id == id);
            if (note is null)
                return;

            note.Title = title;
            note.Content = content;
            db.SaveChanges();
        }
        public void DeleteNote(int id)
        {
            using var db = new AppDbContext(_options);
            var note = db.Notes.FirstOrDefault(item => item.Id == id);
            if (note is null)
                return;
            note.SoftDelete(); // помечается удаленной и остается в базе
            db.SaveChanges();
        }


        /// <summary>
        /// возвращает дерево задач
        /// </summary>
        /// <returns></returns>
        public List<TaskComponent> GetTaskTree()
        {
            using var db = new AppDbContext(_options);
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
        /// добавляет новую задачу
        /// </summary>
        /// <param name="title"></param>
        /// <param name="deadline"></param>
        /// <param name="subjectId"></param>
        /// <returns></returns>
        public int AddTask(string title, DateTime deadline, int? subjectId)
        {
            using var db = new AppDbContext(_options);
            var task = new TaskItem
            {
                Title = title,
                Deadline = deadline,
                SubjectId = subjectId
            };
            db.TaskComponents.Add(task);
            db.SaveChanges();
            return task.Id;
        }

        /// <summary>
        /// добавляет подзадачу
        /// </summary>
        /// <param name="parentId"></param>
        /// <param name="title"></param>
        /// <returns></returns>
        public int AddSubtask(int parentId, string title)
        {
            using var db = new AppDbContext(_options);
            var subtask = new Subtask
            {
                Title = title,
                ParentId = parentId
            };
            db.TaskComponents.Add(subtask);
            db.SaveChanges();
            return subtask.Id;
        }


        /// <summary>
        /// изменяет название задачи и ее срок (срок есть только у обычной задачи)
        /// </summary>
        public void UpdateTask(int id, string title, DateTime deadline)
        {
            using var db = new AppDbContext(_options);
            var task = db.TaskComponents.FirstOrDefault(item => item.Id == id);
            if (task == null)
                return;
            task.Title = title;
            if (task is TaskItem taskItem)
                taskItem.Deadline = deadline;
            db.SaveChanges();
        }



        /// <summary>
        /// переключает отметку выполнено у задачи или подзадачи
        /// </summary>
        public void ToggleTask(int id)
        {
            using var db = new AppDbContext(_options);
            var task = db.TaskComponents.FirstOrDefault(item => item.Id == id);
            if (task == null)
                return;
            task.Toggle();

            if (task is TaskItem taskItem)
                taskItem.Status = taskItem.IsCompleted ? 
                    TaskState.Done : TaskState.InProgress;
            db.SaveChanges();
        }

        /// <summary>
        /// удаляет задачу вместе со всеми вложенными подзадачами
        /// </summary>
        public void DeleteTask(int id)
        {
            using var db = new AppDbContext(_options);
            var all = db.TaskComponents.ToList();
            var toDelete = new List<TaskComponent>();
            CollectTaskWithChildren(all, id, toDelete);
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
        /// возвращает все учебные недели по порядку номеров
        /// </summary>
        public List<Week> GetWeeks()
        {
            using var db = new AppDbContext(_options);
            return db.Weeks
                .OrderBy(week => week.Number)
                .ToList();
        }

        /// <summary>
        /// возвращает пары выбранной недели: с понедельника, по номерам пар
        /// </summary>
        public List<ScheduleItem> GetScheduleItems(int weekId)
        {
            using var db = new AppDbContext(_options);
            var items = db.ScheduleItems
                .Include(item => item.Subject)
                .Where(item => item.WeekId == weekId)
                .ToList();
            return items
                .OrderBy(item => ((int)item.DayOfWeek + 6) % 7)
                .ThenBy(item => item.PairNumber)
                .ToList();
        }



        /// <summary>
        /// добавляет неделю
        /// </summary>
        public int AddWeek(int number, DateTime startDate)
        {
            using var db = new AppDbContext(_options);
            var week = new Week
            {
                Number = number,
                StartDate = startDate.Date
            };
            db.Weeks.Add(week);
            db.SaveChanges();
            return week.Id;
        }


        /// <summary>
        /// удаляет неделю вместе со всеми ее парами
        /// </summary>
        public void DeleteWeek(int id)
        {
            using var db = new AppDbContext(_options);
            var week = db.Weeks.FirstOrDefault(item => item.Id == id);

            if (week == null)
                return;
            db.Weeks.Remove(week);
            db.SaveChanges();
        }

        /// <summary>
        /// добавляет пару в расписание недели
        /// </summary>
        public int AddScheduleItem(int weekId, int subjectId, DayOfWeek day, decimal pairNumber, string room)
        {
            using var db = new AppDbContext(_options);
            var item = new ScheduleItem
            {
                WeekId = weekId,
                SubjectId = subjectId,
                DayOfWeek = day,
                PairNumber = pairNumber,
                Room = room
            };

            db.ScheduleItems.Add(item);
            db.SaveChanges();
            return item.Id;
        }

        /// <summary>
        /// изменяет пару в расписании
        /// </summary>
        public void UpdateScheduleItem(int id, int subjectId, DayOfWeek day, decimal pairNumber, string room)
        {
            using var db = new AppDbContext(_options);
            var item = db.ScheduleItems.FirstOrDefault(row => row.Id == id);
            if (item == null)
                return;
            item.SubjectId = subjectId;
            item.DayOfWeek = day;
            item.PairNumber = pairNumber;
            item.Room = room;

            db.SaveChanges();
        }

        /// <summary>
        /// удаляет пару из расписания
        /// </summary>
        public void DeleteScheduleItem(int id)
        {
            using var db = new AppDbContext(_options);

            var item = db.ScheduleItems.FirstOrDefault(row => row.Id == id);
            if (item == null)
                return;
            db.ScheduleItems.Remove(item);
            db.SaveChanges();
        }

        /// <summary>
        /// возвращает дз вместе с предметами:
        /// сначала несданные, 
        /// потом по сроку сдачи
        /// </summary>
        /// <returns></returns>
        public List<Homework> GetHomeworks()
        {
            using var db = new AppDbContext(_options);
            var list = db.Homeworks
                .Include(homework => homework.Subject)
                .ToList();

            return list
                .OrderBy(homework => homework.IsSub)
                .ThenBy(homework => homework.PutDate)
                .ToList();
        }
        /// <summary>
        /// добавляет домашнее задание
        /// </summary>
        /// <param name="title"></param>
        /// <param name="subjectId"></param>
        /// <param name="startDate"></param>
        /// <param name="putDate"></param>
        /// <returns></returns>
        public int AddHomework(string title, int subjectId, DateTime startDate, DateTime putDate)
        {
            using var db = new AppDbContext(_options);
            var homework = new Homework
            {
                Title = title,
                SubjectId = subjectId,
                StartDate = startDate.Date,
                PutDate = putDate.Date
            };
            db.Homeworks.Add(homework);
            db.SaveChanges();
            return homework.Id;
        }
        /// <summary>
        /// изменяет название, предмет и даты дз
        /// </summary>
        /// <param name="id"></param>
        /// <param name="title"></param>
        /// <param name="subjectId"></param>
        /// <param name="startDate"></param>
        /// <param name="putDate"></param>
        public void UpdateHomework(int id, string title, int subjectId,
            DateTime startDate, DateTime putDate)
        {
            using var db = new AppDbContext(_options);
            var homework = db.Homeworks.FirstOrDefault(item => item.Id == id);
            if (homework == null)
                return;
            homework.Title = title;
            homework.SubjectId = subjectId;
            homework.StartDate = startDate.Date;
            homework.PutDate = putDate.Date;
            db.SaveChanges();
        }
        /// <summary>
        /// удаляет дз
        /// </summary>
        /// <param name="id"></param>
        public void DeleteHomework(int id)
        {
            using var db = new AppDbContext(_options);
            var homework = db.Homeworks.FirstOrDefault(item => item.Id == id);
            if (homework == null)
                return;
            db.Homeworks.Remove(homework);
            db.SaveChanges();
        }
        /// <summary>
        /// поставить-снять отметку о сдаче работы
        /// </summary>
        /// <param name="id"></param>
        public void ToggleHomeworkSubmitted(int id)
        {
            using var db = new AppDbContext(_options);
            var homework = db.Homeworks.FirstOrDefault(item => item.Id == id);
            if (homework == null)
                return;
            if (homework.IsSub)
                homework.SubDate = null;
            else
                homework.MarkSub();
            db.SaveChanges();
        }






        public static DatabaseService CreateInitialized()
        {
            var database = new DatabaseService();
            database.Init();
            return database;
        }
    }

}
