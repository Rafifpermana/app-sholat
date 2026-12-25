using System.Runtime.InteropServices;

namespace PengingatSholat
{
    public static class LayarPenuh
    {
        // 2 = aplikasi layar penuh, 3 = game layar penuh, 4 = mode presentasi
        public static bool Ada()
        {
            int keadaan;
            bool berhasil = SHQueryUserNotificationState(out keadaan) == 0;

            return berhasil && keadaan >= 2 && keadaan <= 4;
        }

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int keadaan);
    }
}
