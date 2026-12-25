using System;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public static class Catatan
    {
        private const long UkuranPenuh = 500 * 1024;

        public static string Folder { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PengingatSholat");

        public static void Tulis(string pesan)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string berkas = Path.Combine(Folder, "catatan.log");
                PindahkanKalauPenuh(berkas);

                string jam = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                File.AppendAllText(berkas, jam + "  " + pesan + Environment.NewLine);
            }
            catch (Exception)
            {
                // Gagal mencatat tidak boleh menghentikan aplikasi
            }
        }

        private static void PindahkanKalauPenuh(string berkas)
        {
            FileInfo info = new FileInfo(berkas);

            if (info.Exists && info.Length > UkuranPenuh)
            {
                string lama = Path.Combine(Folder, "catatan-lama.log");
                File.Delete(lama);
                File.Move(berkas, lama);
            }
        }
    }
}