using System;
using System.IO;

namespace LoggerConnection
{
    /// <summary>
    /// Конфиг рядом с .exe (application.txt). В нём одна строка: exe=имя_процесса.
    /// По умолчанию rserver3.exe. Если порт не находится — пользователь может
    /// открыть этот файл и вписать другой процесс, монитор подхватит его на лету.
    /// </summary>
    internal sealed class ProcessConfig
    {
        // Что пишем по умолчанию при создании файла
        public const string DefaultExe = "rserver3.exe";

        private readonly string _file;

        public ProcessConfig(string file)
        {
            _file = file;
        }

        public string FilePath
        {
            get { return _file; }
        }

        /// <summary>
        /// Создаёт application.txt с дефолтным процессом, если его ещё нет.
        /// </summary>
        public void EnsureCreated()
        {
            try
            {
                if (File.Exists(_file))
                    return;

                string content =
                    "# Какой процесс слушать. Укажи имя .exe, например rserver3.exe" + Environment.NewLine +
                    "# Монитор перечитывает этот файл на лету — менять можно не закрывая программу." + Environment.NewLine +
                    "exe=" + DefaultExe + Environment.NewLine;
                File.WriteAllText(_file, content);
            }
            catch
            {
                // не удалось создать — будем работать с дефолтом в памяти
            }
        }

        /// <summary>
        /// Имя процесса в том виде, как его ждёт Process.GetProcessesByName (без .exe).
        /// Читается заново при каждом вызове — правки в файле применяются сразу.
        /// </summary>
        public string GetProcessName()
        {
            return StripExe(GetExeRaw());
        }

        /// <summary>
        /// Сырое значение exe= как написано в файле (для показа в статусе).
        /// </summary>
        public string GetExeRaw()
        {
            try
            {
                if (File.Exists(_file))
                {
                    foreach (string raw in File.ReadAllLines(_file))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#"))
                            continue;
                        if (line.StartsWith("exe=", StringComparison.OrdinalIgnoreCase))
                        {
                            string value = line.Substring(4).Trim();
                            if (value.Length > 0)
                                return value;
                        }
                    }
                }
            }
            catch
            {
                // не прочиталось — вернём дефолт
            }
            return DefaultExe;
        }

        // rserver3.exe -> rserver3 ; rserver3 -> rserver3
        private static string StripExe(string name)
        {
            if (string.IsNullOrEmpty(name))
                return StripExe(DefaultExe);
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - 4);
            return name.Trim();
        }
    }
}
