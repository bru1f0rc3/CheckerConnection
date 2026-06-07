using System;
using System.IO;

namespace LoggerConnection
{
    /// <summary>
    /// Кэш найденного порта в .txt рядом с .exe — чтобы после перезапуска
    /// монитора стартовать сразу с известным портом.
    /// </summary>
    internal sealed class PortCache
    {
        private readonly string _file;
        private readonly Logger _log;

        public PortCache(string file, Logger log)
        {
            _file = file;
            _log = log;
        }

        public int Read()
        {
            try
            {
                if (!File.Exists(_file))
                    return 0;
                int port;
                return int.TryParse(File.ReadAllText(_file).Trim(), out port) ? port : 0;
            }
            catch
            {
                return 0;
            }
        }

        public void Write(int port)
        {
            try
            {
                File.WriteAllText(_file, port.ToString());
            }
            catch (Exception ex)
            {
                _log.Write("ОШИБКА", "не удалось записать " + _file + ": " + ex.Message);
            }
        }

        public void Clear()
        {
            try
            {
                if (File.Exists(_file))
                    File.Delete(_file);
            }
            catch
            {
                // не критично
            }
        }
    }
}
