using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PengingatSholat
{
    public class Kota
    {
        public string Id { get; set; }
        public string Nama { get; set; }
        public string NomorWikidata { get; set; }
        public TimeSpan Zona { get; set; }
        public double Lintang { get; set; }
        public double Bujur { get; set; }

        public string NamaPendek
        {
            get { return Nama.StartsWith("Kota ") ? Nama.Substring(5) : Nama; }
        }
    }

    public static class DaftarKota
    {
        private const string IdJakarta = "1301";

        public static readonly IReadOnlyList<Kota> Semua = Baca();

        public static Kota Dari(string id)
        {
            return Semua.FirstOrDefault(kota => kota.Id == id)
                ?? Semua.First(kota => kota.Id == IdJakarta);
        }

        public static List<Kota> Cari(string teks)
        {
            string dicari = teks.Trim();

            return Semua
                .Where(kota => kota.Nama.IndexOf(dicari, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        private static List<Kota> Baca()
        {
            List<Kota> hasil = new List<Kota>();

            using (
                Stream berkas = typeof(DaftarKota).Assembly.GetManifestResourceStream(
                    "PengingatSholat.Data.kota.txt"
                )
            )
            using (StreamReader pembaca = new StreamReader(berkas))
            {
                while (!pembaca.EndOfStream)
                {
                    string[] bagian = pembaca.ReadLine().Split(';');

                    hasil.Add(
                        new Kota
                        {
                            Id = bagian[0],
                        Nama = bagian[1],
                        NomorWikidata = bagian[5],
                            Zona = TimeSpan.FromHours(int.Parse(bagian[2])),
                            Lintang = double.Parse(bagian[3], CultureInfo.InvariantCulture),
                            Bujur = double.Parse(bagian[4], CultureInfo.InvariantCulture),
                        }
                    );
                }
            }

            return hasil;
        }
    }
}
