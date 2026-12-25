using System;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public static class Log
    {
        private const long MaxSize = 500 * 1024;

        public static string Folder { get; set; } =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PengingatSholat"
            );

        public static void Write(string message)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, "catatan.log");
                RotateIfFull(path);

                string time = DateTime.Now.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture
                );
                File.AppendAllText(path, time + "  " + message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Gagal mencatat tidak boleh menghentikan aplikasi
            }
        }

        private static void RotateIfFull(string path)
        {
            FileInfo info = new FileInfo(path);

            if (info.Exists && info.Length > MaxSize)
            {
                string oldPath = Path.Combine(Folder, "catatan-lama.log");
                File.Delete(oldPath);
                File.Move(path, oldPath);
            }
        }
    }
}
