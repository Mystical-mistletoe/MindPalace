using System;
using System.Collections.Generic;
using System.IO;
using Serilog;

namespace MindPalace.Services
{
    /// <summary>
    /// сохранение ошибок и всех сообщений в файл
    /// </summary>
    public static class LogService
    {
        public static string AppFolder => Path.Combine(
            Environment.GetFolderPath(Environment
                .SpecialFolder.LocalApplicationData),
            "MindPalace");
        public static string LogFolder =>
            Path.Combine(AppFolder, "logs");

        public static void Init()
        {
            Directory.CreateDirectory(LogFolder);
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(
                Path.Combine(LogFolder, "log-.txt"),
                rollingInterval: RollingInterval.Day,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }
        public static void Info(string message)
        {
            Log.Information(message);
        }
        public static void Error(string message, Exception exception)
        {
            Log.Error(exception, message);
        }
        public static void Close()
        {
            Log.CloseAndFlush();
        }
    }
}
