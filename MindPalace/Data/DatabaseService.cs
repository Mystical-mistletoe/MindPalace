using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

    }

}
