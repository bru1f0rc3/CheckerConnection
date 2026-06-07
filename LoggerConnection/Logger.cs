using System;
using System.IO;
using System.Text;

namespace LoggerConnection
{
    /// <summary>
    /// Пишет лог-файл по одному на день: C:\Logs\RadminConnections_ГГГГ-ММ-ДД.log
    /// </summary>
    internal sealed class Logger
    {
        private readonly string _dir;

        // Текущий порт — попадает в каждую строку лога (0 = не печатаем)
        public int CurrentPort { get; set; }

        public Logger(string dir)
        {
            _dir = dir;
            Directory.CreateDirectory(_dir);
        }

        public void Write(string action, string info)
        {
            try
            {
                string file = Path.Combine(_dir,
                    "RadminConnections_" + DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                string portStr = CurrentPort != 0 ? "порт " + CurrentPort : "";
                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss} | {1,-12} | {2} | {3}",
                    DateTime.Now, action, info, portStr);
                File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // лог не должен ронять приложение
            }
        }
    }
}
