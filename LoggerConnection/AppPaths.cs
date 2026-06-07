using System;
using System.IO;

namespace LoggerConnection
{
    /// <summary>
    /// Все пути в одном месте: папка с .exe, файл логов, файл с конфигом процесса,
    /// файл с закэшированным портом.
    /// </summary>
    internal static class AppPaths
    {
        // Папка, где лежит сам .exe
        public static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory;

        // Куда писать логи
        public const string LogDir = @"C:\Logs";

        // Файл рядом с .exe, где пользователь может указать другой процесс: exe=...
        public static readonly string ConfigFile = Path.Combine(BaseDir, "application.txt");

        // Файл рядом с .exe с закэшированным портом
        public static readonly string PortFile = Path.Combine(BaseDir, "radmin_port.txt");
    }
}
