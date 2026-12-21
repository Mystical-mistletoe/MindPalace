using System.IO;
using System.Text;
using System.Windows;

namespace MindPalace.Views
{
    /// <summary>
    /// окно справки: текст загружается из файла Help.txt рядом с программой
    /// </summary>
    public partial class HelpWindow : Window
    {
        /// <summary>
        /// открывает окно и загружает текст справки
        /// </summary>
        public HelpWindow()
        {
            InitializeComponent();
            HelpTextBox.Text = LoadHelpText();
        }

        /// <summary>
        /// читает текст справки из файла Help.txt рядом с исполняемым файлом
        /// </summary>
        private static string LoadHelpText()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Help.txt");

            try
            {
                if (File.Exists(path))
                {
                    return File.ReadAllText(path, Encoding.UTF8);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // ниже выводится сообщение о недоступности файла
            }

            return "Не удалось загрузить файл справки Help.txt";
        }
    }
}
