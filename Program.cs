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
            using (Mutex kunci = new Mutex(true, "PengingatSholat", out bool pertama))
            {
                if (!pertama)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (Aplikasi aplikasi = new Aplikasi())
                {
                    Application.Run(aplikasi);
                }
            }
        }
    }
}