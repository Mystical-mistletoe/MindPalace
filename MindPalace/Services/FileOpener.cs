using System.Diagnostics;
using System.IO;
using MindPalace.Models;

namespace MindPalace.Services
{
    /// <summary>
    /// открывает прикрепленный файл программой по умолчанию
    /// </summary>
    public static class FileOpener
    {
        /// <summary>
        /// проверяет, что файл есть на диске, и открывает его
        /// </summary>
        public static void Open(FileAttachment attachment)
        {
            if (!File.Exists(attachment.FilePath))
            {
                throw new FileNotFoundException(
                    $"Файл «{attachment.FileName}» не найден по пути {attachment.FilePath}");
            }

            Process.Start(new ProcessStartInfo(attachment.FilePath) { UseShellExecute = true });
        }
    }
}
