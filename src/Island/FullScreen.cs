using System.Runtime.InteropServices;

namespace PengingatSholat
{
    public static class FullScreen
    {
        // 2 = aplikasi layar penuh, 3 = game layar penuh, 4 = mode presentasi
        public static bool IsActive()
        {
            int state;
            bool succeeded = SHQueryUserNotificationState(out state) == 0;

            return succeeded && state >= 2 && state <= 4;
        }

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);
    }
}
