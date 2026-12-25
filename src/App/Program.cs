using System;
using System.Threading;
using System.Windows.Forms;

namespace PengingatSholat
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            using (Mutex mutex = new Mutex(true, "PengingatSholat", out bool isFirst))
            {
                if (!isFirst)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (ReminderApp app = new ReminderApp())
                {
                    Application.Run(app);
                }
            }
        }
    }
}
