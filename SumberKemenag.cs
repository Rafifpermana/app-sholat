using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace PengingatSholat
{
    public class SumberKemenag
    {
        private const string Alamat = "https://api.myquran.com/v2/sholat/jadwal/";
        private static readonly HttpClient Internet = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        private readonly string folder;
        private readonly Func<string, Task<string>> unduh;

        public SumberKemenag() : this(Catatan.Folder, Internet.GetStringAsync)
        {
        }

        public SumberKemenag(string folder, Func<string, Task<string>> unduh)
        {
            this.folder = folder;
            this.unduh = unduh;
        }

        public async Task<List<JadwalHari>> AmbilAsync(string idKota, TimeSpan zona, DateTime hariIni)
        {
            DateTime bulanIni = new DateTime(hariIni.Year, hariIni.Month, 1);
            List<JadwalHari> hasil = new List<JadwalHari>();

            hasil.AddRange(await AmbilBulanAsync(idKota, zona, bulanIni));
            hasil.AddRange(await AmbilBulanAsync(idKota, zona, bulanIni.AddMonths(1)));

            return hasil;
        }

        public static List<JadwalHari> Baca(string json, int tahun, int bulan, TimeSpan zona)
        {
            Balasan balasan = Urai(json);

            if (balasan?.Data?.Jadwal == null)
            {
                throw new FormatException("Balasan layanan jadwal tidak dikenali");
            }

            List<JadwalHari> hasil = new List<JadwalHari>();

            foreach (HariKemenag hari in balasan.Data.Jadwal)
            {
                DateTime harapan = new DateTime(tahun, bulan, 1).AddDays(hasil.Count);

                if (hari.Tanggal != harapan.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                {
                    throw new FormatException("Tanggal jadwal tidak urut: " + hari.Tanggal);
                }

                hasil.Add(new JadwalHari
                {
                    Tanggal = harapan,
                    Zona = zona,
                    Subuh = Jam(hari.Subuh),
                    Terbit = Jam(hari.Terbit),
                    Dzuhur = Jam(hari.Dzuhur),
                    Ashar = Jam(hari.Ashar),
                    Maghrib = Jam(hari.Maghrib),
                    Isya = Jam(hari.Isya)
                });
            }

            if (hasil.Count != DateTime.DaysInMonth(tahun, bulan))
            {
                throw new FormatException("Jadwal sebulan tidak lengkap: " + hasil.Count + " hari");
            }

            return hasil;
        }

        private async Task<List<JadwalHari>> AmbilBulanAsync(string idKota, TimeSpan zona, DateTime bulan)
        {
            string kodeBulan = bulan.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            string berkas = Path.Combine(folder, "jadwal-" + idKota + "-" + kodeBulan + ".json");

            try
            {
                if (File.Exists(berkas))
                {
                    return Baca(File.ReadAllText(berkas), bulan.Year, bulan.Month, zona);
                }
            }
            catch (Exception e)
            {
                Catatan.Tulis("Simpanan jadwal " + kodeBulan + " rusak, diunduh ulang: " + e.Message);
            }

            try
            {
                string json = await unduh(Alamat + idKota + "/" + kodeBulan.Replace('-', '/'));
                List<JadwalHari> hasil = Baca(json, bulan.Year, bulan.Month, zona);

                Simpan(berkas, json);
                Catatan.Tulis("Jadwal " + kodeBulan + " berhasil diunduh");

                return hasil;
            }
            catch (Exception e)
            {
                Catatan.Tulis("Gagal mengambil jadwal " + kodeBulan + ": " + e.Message);

                return new List<JadwalHari>();
            }
        }

        private static void Simpan(string berkas, string json)
        {
            string sementara = berkas + ".baru";

            Directory.CreateDirectory(Path.GetDirectoryName(berkas));
            File.WriteAllText(sementara, json);
            File.Delete(berkas);
            File.Move(sementara, berkas);
        }

        private static Balasan Urai(string json)
        {
            DataContractJsonSerializer pembaca = new DataContractJsonSerializer(typeof(Balasan));

            using (MemoryStream aliran = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                try
                {
                    return (Balasan)pembaca.ReadObject(aliran);
                }
                catch (SerializationException e)
                {
                    throw new FormatException("Balasan bukan JSON", e);
                }
            }
        }

        private static TimeSpan Jam(string teks)
        {
            if (!TimeSpan.TryParseExact(teks, @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan jam))
            {
                throw new FormatException("Jam tidak dikenali: " + teks);
            }

            return jam;
        }

        [DataContract]
        private class Balasan
        {
            [DataMember(Name = "data")] public DataKota Data { get; set; }
        }

        [DataContract]
        private class DataKota
        {
            [DataMember(Name = "jadwal")] public List<HariKemenag> Jadwal { get; set; }
        }

        [DataContract]
        private class HariKemenag
        {
            [DataMember(Name = "date")] public string Tanggal { get; set; }
            [DataMember(Name = "subuh")] public string Subuh { get; set; }
            [DataMember(Name = "terbit")] public string Terbit { get; set; }
            [DataMember(Name = "dzuhur")] public string Dzuhur { get; set; }
            [DataMember(Name = "ashar")] public string Ashar { get; set; }
            [DataMember(Name = "maghrib")] public string Maghrib { get; set; }
            [DataMember(Name = "isya")] public string Isya { get; set; }
        }
    }
}