using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MindPalace.Data;

namespace MindPalace.Test
{
    /// <summary>
    /// Временная база SQLite для одного теста: создается в папке временных файлов,
    /// заполняется демонстрационными данными и удаляется после теста.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        /// <summary>
        /// Путь к файлу временной базы данных
        /// </summary>
        public string DatabasePath { get; }

        /// <summary>
        /// Сервис доступа к данным временной базы
        /// </summary>
        public DatabaseService Service { get; }

        /// <summary>
        /// Создает временную базу и заполняет ее демонстрационными данными
        /// </summary>
        public TestDatabase()
        {
            DatabasePath = Path.Combine(
                Path.GetTempPath(),
                $"mindpalace_test_{Guid.NewGuid():N}.db");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={DatabasePath}")
                .Options;

            Service = new DatabaseService(options);
            Service.Init();
        }

        /// <summary>
        /// Закрывает соединения с временной базой и удаляет ее файл
        /// </summary>
        public void Dispose()
        {
            SqliteConnection.ClearAllPools();

            try
            {
                if (File.Exists(DatabasePath))
                {
                    File.Delete(DatabasePath);
                }
            }
            catch (IOException)
            {
            }
        }
    }
}
