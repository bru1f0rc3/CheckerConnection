using System.Diagnostics;

namespace LoggerConnection
{
    /// <summary>
    /// Находит PID процесса по имени (без .exe).
    /// </summary>
    internal static class ProcessFinder
    {
        public static int? GetPid(string processName)
        {
            Process[] procs = Process.GetProcessesByName(processName);
            try
            {
                if (procs.Length == 0)
                    return null;
                return procs[0].Id;
            }
            finally
            {
                foreach (var p in procs)
                    p.Dispose();
            }
        }
    }
}
