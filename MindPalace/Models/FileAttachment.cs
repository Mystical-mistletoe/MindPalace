using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.Models
{
    public class FileAttachment
    {
        /// <summary>
        /// Файл, прикрепленный к заметке. Хранится путь к файлу и его размер
        /// </summary>
        public int Id { get; set; } 
        /// <summary>
        /// имя файла без папки 
        /// </summary>
        public string FileName { get; set; } = string.Empty;
        /// <summary>
        /// полный путь к файлу
        /// </summary>
        public string FilePath { get; set; } = string.Empty;
        /// <summary>
        /// размер в байтах
        /// </summary>
        public long SizeBytes { get; set; }
        /// <summary>
        /// дата, время прикрепления
        /// </summary>
        public DateTime AddedAt { get; set; } = DateTime.Now;
        public int? NoteId { get; set; }
        /// <summary>
        /// заметка, к которой прикреплен файл
        /// </summary>
        public Note? Note { get; set; }
        /// <summary>
        /// размер файла в удобном виде
        /// </summary>
        public string SizeText
        {
            get
            {
                if (SizeBytes < 1024)
                {
                    return $"{SizeBytes} Б";
                }
                if (SizeBytes < 1024 * 1024)
                {
                    return $"{SizeBytes / 1024.0:0.#} КБ";
                }
                return $"{SizeBytes / 1024.0 / 1024.0:0.#} МБ";
            }
        }
    }
}
