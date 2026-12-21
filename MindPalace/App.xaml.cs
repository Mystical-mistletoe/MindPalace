using MindPalace.Data;
using MindPalace.Services;
using MindPalace.ViewModels;
using System.Windows;

namespace MindPalace
{
    /// <summary>
    /// логика запуска приложения: журнал и подготовка базы данных
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            LogService.Init();
            LogService.Info("Приложение запущено");

            var database = new DatabaseService();

            try
            {
                database.Init();
            }
            catch (Exception ex)
            {
                LogService.Error("Не удалось подготовить базу данных", ex);

                MessageBox.Show(
                    "Не удалось открыть базу данных: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
                return;
            }
            var mainViewModel = new MainViewModel(database);
            var mainWindow = new MainWindow(mainViewModel);

            MainWindow = mainWindow;
            mainWindow.Show();
        }
        protected override void OnExit(ExitEventArgs e)
        {
            LogService.Info("Приложение закрыто");
            LogService.Close();
            base.OnExit(e);
        }
    }

}
