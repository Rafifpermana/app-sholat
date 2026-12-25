using System;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public class History
    {
        private readonly string folder;
        private readonly string path;

        public History()
            : this(Log.Folder) { }

        public History(string folder)
        {
            this.folder = folder;
            path = Path.Combine(folder, "terakhir.txt");
        }

        public DateTimeOffset? Load()
        {
            try
            {
                return DateTimeOffset.ParseExact(
                    File.ReadAllText(path),
                    "o",
                    CultureInfo.InvariantCulture
                );
            }
            catch (Exception)
            {
                // Belum ada atau rusak: dianggap baru dipasang
                return null;
            }
        }

        public void Save(DateTimeOffset time)
        {
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(path, time.ToString("o", CultureInfo.InvariantCulture));
            }
            catch (Exception e)
            {
                Log.Write("Gagal menyimpan riwayat: " + e.Message);
            }
        }
    }
}
