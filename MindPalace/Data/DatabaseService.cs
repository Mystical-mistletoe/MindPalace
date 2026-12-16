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

        public static DatabaseService CreateInitialized()
        {
            var database = new DatabaseService();
            database.Init();
            return database;
        }
    }

}
