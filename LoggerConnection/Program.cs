using System;
using System.Threading;
using System.Windows.Forms;

namespace LoggerConnection
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Не даём запустить две копии монитора одновременно
            bool createdNew;
            using (var mutex = new Mutex(true, "RadminConnectionMonitor_Mutex", out createdNew))
            {
                if (!createdNew)
                    return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new RadminMonitorContext());
            }
        }
    }
}
