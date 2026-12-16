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

            return db.BellSchedules
                .OrderBy(bell => bell.PairNumber)
                .ToList();
        }
        /// <summary>
        /// добавление звонка в бд
        /// </summary>
        /// <param name="pairNumber"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        public void AddBell(int pairNumber, TimeSpan start, TimeSpan end)
        {
            using var db = new AppDbContext(_options);
            db.BellSchedules.Add(new BellSchedule
            {
                PairNumber = pairNumber,
                StartTime = start,
                EndTime = end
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
        public void UpdateBell(int id, int pairNumber, TimeSpan start, TimeSpan end)
        {
            using var db = new AppDbContext(_options);
            var bell = db.BellSchedules.FirstOrDefault(item => item.Id == id);

            if (bell == null)
                return;
            bell.PairNumber = pairNumber;
            bell.StartTime = start;
            bell.EndTime = end;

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
        public static DatabaseService CreateInitialized()
        {
            var database = new DatabaseService();
            database.Init();
            return database;
        }
    }

}
