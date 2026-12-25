using System;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public class Riwayat
    {
        private readonly string folder;
        private readonly string berkas;

        public Riwayat()
            : this(Catatan.Folder) { }

        public Riwayat(string folder)
        {
            this.folder = folder;
            berkas = Path.Combine(folder, "terakhir.txt");
        }

        public DateTimeOffset? Baca()
        {
            try
            {
                return DateTimeOffset.ParseExact(
                    File.ReadAllText(berkas),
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

        public void Simpan(DateTimeOffset waktu)
        {
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(berkas, waktu.ToString("o", CultureInfo.InvariantCulture));
            }
            catch (Exception e)
            {
                Catatan.Tulis("Gagal menyimpan riwayat: " + e.Message);
            }
        }
    }
}
