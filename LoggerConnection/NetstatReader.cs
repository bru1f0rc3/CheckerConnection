using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace LoggerConnection
{
    /// <summary>
    /// Один вызов netstat -ano на проверку. Из его вывода достаём и LISTENING-порт
    /// нужного процесса, и список подключённых клиентов (ESTABLISHED).
    /// </summary>
    internal static class NetstatReader
    {
        // Возвращает только TCP-строки в виде { localAddr, foreignAddr, state, pid }
        public static List<string[]> GetTcpRows()
        {
            var rows = new List<string[]>();

            var psi = new ProcessStartInfo("netstat", "-ano")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true
            };

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();

                string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string[] t = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    // TCP-строка с PID: Proto Local Foreign State PID  -> 5 колонок
                    if (t.Length < 5)
                        continue;
                    if (!t[0].Equals("TCP", StringComparison.OrdinalIgnoreCase))
                        continue;

                    // { local, foreign, state, pid }
                    rows.Add(new[] { t[1], t[2], t[3], t[t.Length - 1] });
                }
            }

            return rows;
        }

        // LISTENING-строка нашего PID -> локальный порт (0 — ещё не слушает)
        public static int FindListenPort(List<string[]> rows, int pid)
        {
            foreach (string[] r in rows)
            {
                // r = { local, foreign, state, pid }
                if (r[3] != pid.ToString())
                    continue;
                if (!r[2].Equals("LISTENING", StringComparison.OrdinalIgnoreCase))
                    continue;

                int port = ParsePort(r[0]);
                if (port != 0)
                    return port;
            }
            return 0;
        }

        // Все клиенты в состоянии ESTABLISHED на нашем порту нашего PID
        public static HashSet<string> GetConnectedClients(List<string[]> rows, int pid, int port)
        {
            var set = new HashSet<string>();
            foreach (string[] r in rows)
            {
                if (r[3] != pid.ToString())
                    continue;
                if (!r[2].Equals("ESTABLISHED", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (ParsePort(r[0]) != port)
                    continue;

                string ip = ParseIp(r[1]); // foreign address -> IP
                if (!string.IsNullOrEmpty(ip))
                    set.Add(ip);
            }
            return set;
        }

        // Порт = часть после последнего двоеточия (работает и для IPv6 вида [::]:4899)
        private static int ParsePort(string addr)
        {
            if (string.IsNullOrEmpty(addr))
                return 0;
            int i = addr.LastIndexOf(':');
            if (i < 0 || i == addr.Length - 1)
                return 0;
            int port;
            return int.TryParse(addr.Substring(i + 1), out port) ? port : 0;
        }

        // IP = часть до последнего двоеточия, без скобок IPv6
        private static string ParseIp(string addr)
        {
            if (string.IsNullOrEmpty(addr))
                return null;
            int i = addr.LastIndexOf(':');
            string ip = i > 0 ? addr.Substring(0, i) : addr;
            ip = ip.Trim('[', ']');
            return ip;
        }
    }
}
