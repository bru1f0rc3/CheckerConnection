using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LoggerConnection
{
    /// <summary>
    /// Фоновое приложение в трее. Логика в две фазы:
    ///   1) ПОИСК ПОРТА — непрерывно (каждые 5 сек) ищем LISTENING-порт нужного
    ///      процесса. Имя процесса берём из application.txt (exe=...), по умолчанию
    ///      rserver3.exe. Файл перечитывается каждый раз, так что процесс можно
    ///      сменить на лету.
    ///   2) МОНИТОРИНГ — как только порт найден, перестаём его искать и в реальном
    ///      времени смотрим, кто подключён (ESTABLISHED), с уведомлениями и логом.
    ///   Если процесс пропал — сбрасываемся обратно в фазу поиска.
    /// </summary>
    internal sealed class RadminMonitorContext : ApplicationContext
    {
        private readonly Logger _log;
        private readonly ProcessConfig _config;
        private readonly PortCache _portCache;

        private readonly NotifyIcon _tray;
        private readonly Timer _timer;

        // Текущий найденный порт (0 — фаза поиска)
        private int _port;

        // Кто подключён прямо сейчас: ключ — IP клиента, значение — момент подключения
        private readonly Dictionary<string, DateTime> _connected = new Dictionary<string, DateTime>();

        // Был ли процесс запущен на прошлой проверке (чтобы не спамить трей)
        private bool _serverWasRunning = true;

        public RadminMonitorContext()
        {
            _log = new Logger(AppPaths.LogDir);
            _config = new ProcessConfig(AppPaths.ConfigFile);
            _portCache = new PortCache(AppPaths.PortFile, _log);

            // Создаём application.txt рядом с .exe (если его ещё нет), чтобы было куда
            // вписать процесс, если дефолтный rserver3.exe не подойдёт.
            _config.EnsureCreated();

            // Автозапуск вместе с Windows
            Autostart.Ensure(_log);

            // Меню без "Выхода": закрыть процесс можно только через Диспетчер задач
            var menu = new ContextMenuStrip();
            menu.Items.Add("Показать статус", null, (s, e) => ShowStatus());
            menu.Items.Add("Переискать порт", null, (s, e) => ForceRescanPort());
            menu.Items.Add("Открыть application.txt", null, (s, e) => OpenConfig());
            menu.Items.Add("Открыть папку логов", null, (s, e) => OpenLogsFolder());

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Visible = true,
                Text = "Radmin Monitor — запуск...",
                ContextMenuStrip = menu
            };
            _tray.DoubleClick += (s, e) => ShowStatus();

            // Закэшированный порт, чтобы стартовать сразу в фазе мониторинга
            _port = _portCache.Read();
            _log.CurrentPort = _port;

            _timer = new Timer { Interval = 5000 }; // каждые 5 секунд
            _timer.Tick += (s, e) => SafeCheck();
            _timer.Start();

            // Первая проверка сразу
            SafeCheck();
        }

        // ---------- основной цикл ----------

        private void SafeCheck()
        {
            try
            {
                Check();
            }
            catch (Exception ex)
            {
                _log.Write("ОШИБКА", ex.Message);
            }
        }

        private void Check()
        {
            string procName = _config.GetProcessName();
            int? pid = ProcessFinder.GetPid(procName);

            // Процесс не запущен — отключаем всех и сбрасываемся в фазу поиска
            if (pid == null)
            {
                foreach (var ip in _connected.Keys.ToList())
                    HandleDisconnect(ip);

                if (_port != 0)
                {
                    _port = 0;
                    _log.CurrentPort = 0;
                }

                if (_serverWasRunning)
                {
                    _serverWasRunning = false;
                    _tray.Text = "Radmin Monitor — процесс " + procName + ".exe не запущен";
                }
                return;
            }

            _serverWasRunning = true;

            // Один вызов netstat на проверку
            List<string[]> tcpRows = NetstatReader.GetTcpRows();

            // ---- фаза 1: поиск порта ----
            if (_port == 0)
            {
                int listenPort = NetstatReader.FindListenPort(tcpRows, pid.Value);
                if (listenPort == 0)
                {
                    // Процесс есть, но порт ещё не слушается — ждём следующей проверки
                    _tray.Text = "Radmin Monitor — поиск порта (" + procName + ".exe)...";
                    return;
                }

                _port = listenPort;
                _log.CurrentPort = _port;
                _portCache.Write(_port);
                _log.Write("ПОРТ НАЙДЕН", procName + ".exe");
            }

            // ---- фаза 2: мониторинг подключений ----
            HashSet<string> current = NetstatReader.GetConnectedClients(tcpRows, pid.Value, _port);

            // Новые подключения
            foreach (string ip in current)
            {
                if (!_connected.ContainsKey(ip))
                    HandleConnect(ip);
            }

            // Отключения (были раньше, сейчас в netstat нет)
            foreach (string ip in _connected.Keys.ToList())
            {
                if (!current.Contains(ip))
                    HandleDisconnect(ip);
            }

            UpdateTrayText();
        }

        private void HandleConnect(string ip)
        {
            _connected[ip] = DateTime.Now;
            _log.Write("ПОДКЛЮЧИЛСЯ", ip);
            ShowBalloon("Подключение к Radmin", ip + " подключился", ToolTipIcon.Warning);
        }

        private void HandleDisconnect(string ip)
        {
            _connected.Remove(ip);
            _log.Write("ОТКЛЮЧИЛСЯ", ip);
            ShowBalloon("Отключение от Radmin", ip + " отключился", ToolTipIcon.Info);
        }

        // ---------- трей / UI ----------

        private void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            _tray.BalloonTipTitle = title;
            _tray.BalloonTipText = text;
            _tray.BalloonTipIcon = icon;
            _tray.ShowBalloonTip(5000);
        }

        private void UpdateTrayText()
        {
            // Text у NotifyIcon ограничен 63 символами
            string text = string.Format("Radmin порт {0} | подключено: {1}", _port, _connected.Count);
            if (text.Length > 63)
                text = text.Substring(0, 63);
            _tray.Text = text;
        }

        private void ShowStatus()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Процесс: " + _config.GetExeRaw());
            sb.AppendLine("Порт: " + (_port != 0 ? _port.ToString() : "не найден (идёт поиск)"));
            sb.AppendLine("Конфиг: " + _config.FilePath);
            sb.AppendLine("Файл порта: " + AppPaths.PortFile);
            sb.AppendLine("Папка логов: " + AppPaths.LogDir);
            sb.AppendLine();
            if (_connected.Count == 0)
            {
                sb.AppendLine("Сейчас никто не подключён.");
            }
            else
            {
                sb.AppendLine("Подключены сейчас:");
                foreach (var kv in _connected)
                    sb.AppendLine("  " + kv.Key + "  (с " + kv.Value.ToString("HH:mm:ss") + ")");
            }
            MessageBox.Show(sb.ToString(), "Radmin Monitor", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ForceRescanPort()
        {
            _port = 0;
            _log.CurrentPort = 0;
            _portCache.Clear();
            SafeCheck();
            ShowBalloon("Radmin Monitor",
                _port != 0 ? "Найден порт " + _port : "Порт не найден (процесс запущен?)",
                ToolTipIcon.Info);
        }

        private void OpenConfig()
        {
            try
            {
                _config.EnsureCreated();
                Process.Start("notepad.exe", _config.FilePath);
            }
            catch { }
        }

        private void OpenLogsFolder()
        {
            try
            {
                Process.Start("explorer.exe", AppPaths.LogDir);
            }
            catch { }
        }
    }
}
