using System;
using System.Windows.Forms;

namespace LoggerConnection
{
    /// <summary>
    /// Автозапуск вместе с Windows: запись в HKCU\...\Run
    /// (не требует прав администратора, ведёт себя как служба).
    /// </summary>
    internal static class Autostart
    {
        private const string ValueName = "RadminConnectionMonitor";

        public static void Ensure(Logger log)
        {
            try
            {
                string exe = "\"" + Application.ExecutablePath + "\"";
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null)
                        return;
                    string current = key.GetValue(ValueName) as string;
                    if (current != exe)
                        key.SetValue(ValueName, exe);
                }
            }
            catch (Exception ex)
            {
                log.Write("ОШИБКА", "не удалось прописать автозапуск: " + ex.Message);
            }
        }
    }
}
