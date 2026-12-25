using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class PencariLokasi : IDisposable
    {
        private const string Layanan = "https://api.bigdatacloud.net/data/reverse-geocode-client";
        private const double LimaKilometer = 5000;
        private static readonly TimeSpan JedaBiasa = TimeSpan.FromHours(3);
        private static readonly TimeSpan JedaGagal = TimeSpan.FromMinutes(10);
        private static readonly HttpClient Internet = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20),
        };

        private readonly Pengaturan pengaturan;
        private readonly Func<string, Task<string>> unduh;
        private readonly Timer batasTunggu = new Timer { Interval = 60000 };
        private GeoCoordinateWatcher pengamat;
        private GeoCoordinate tempatTerakhir;
        private DateTimeOffset terakhirCek = DateTimeOffset.MinValue;
        private TimeSpan jeda = JedaGagal;
        private string catatanTerakhir;

        public event EventHandler Ditemukan;
        public event EventHandler Gagal;

        public PencariLokasi(Pengaturan pengaturan)
            : this(pengaturan, Internet.GetStringAsync) { }

        public PencariLokasi(Pengaturan pengaturan, Func<string, Task<string>> unduh)
        {
            this.pengaturan = pengaturan;
            this.unduh = unduh;
            batasTunggu.Tick += SaatKelamaan;
        }

        public void Periksa(DateTimeOffset sekarang)
        {
            if (!pengaturan.LokasiOtomatis)
            {
                Berhenti();
                tempatTerakhir = null;
                Ulangi();
            }
            else if (pengamat == null && (sekarang - terakhirCek).Duration() >= jeda)
            {
                terakhirCek = sekarang;
                Mulai();
            }
        }

        public void Ulangi()
        {
            terakhirCek = DateTimeOffset.MinValue;
        }

        public async Task TerimaAsync(GeoCoordinate tempat)
        {
            if (tempatTerakhir != null && tempat.GetDistanceTo(tempatTerakhir) <= LimaKilometer)
            {
                jeda = JedaBiasa;
                return;
            }

            try
            {
                Kota kota = Cocokkan(await unduh(Alamat(tempat)));

                if (!pengaturan.LokasiOtomatis)
                {
                    return;
                }

                tempatTerakhir = tempat;
                jeda = JedaBiasa;

                if (kota == null)
                {
                    LaporGagal("Lokasi di luar daftar kota Kemenag");
                    return;
                }

                pengaturan.IdKota = kota.Id;
                Catat("Lokasi: " + kota.Nama);
                Ditemukan?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception e)
            {
                jeda = JedaGagal;
                LaporGagal("Nama kota gagal dicari: " + e.Message);
            }
        }

        public static string Alamat(GeoCoordinate tempat)
        {
            // Dua desimal kira-kira 1 km, jadi posisi persis tidak terkirim
            string lintang = tempat.Latitude.ToString("0.00", CultureInfo.InvariantCulture);
            string bujur = tempat.Longitude.ToString("0.00", CultureInfo.InvariantCulture);

            return Layanan
                + "?latitude="
                + lintang
                + "&longitude="
                + bujur
                + "&localityLanguage=id";
        }

        public static bool CukupTepat(GeoCoordinate tempat)
        {
            return !tempat.IsUnknown && !(tempat.HorizontalAccuracy > LimaKilometer);
        }

        public static Kota Cocokkan(string json)
        {
            Jawaban jawaban = Urai(json);

            if (jawaban.Negara != "ID")
            {
                return null;
            }

            foreach (Daerah daerah in jawaban.Rincian.Daerah.OrderByDescending(d => d.Urutan))
            {
                Kota kota = DaftarKota.Semua.FirstOrDefault(k => k.NomorWikidata == daerah.Nomor);

                if (kota != null && kota.NomorWikidata != "")
                {
                    return kota;
                }
            }

            return DaftarKota.Semua.FirstOrDefault(kota => kota.Nama == "Kota " + jawaban.Kota);
        }

        public void Dispose()
        {
            Berhenti();
            batasTunggu.Dispose();
        }

        private void Mulai()
        {
            pengamat = new GeoCoordinateWatcher(GeoPositionAccuracy.Default);
            pengamat.PositionChanged += SaatPosisiDidapat;
            batasTunggu.Start();
            pengamat.Start();
        }

        private void Berhenti()
        {
            batasTunggu.Stop();
            pengamat?.Dispose();
            pengamat = null;
        }

        private async void SaatPosisiDidapat(
            object sender,
            GeoPositionChangedEventArgs<GeoCoordinate> e
        )
        {
            if (sender == pengamat && CukupTepat(e.Position.Location))
            {
                Berhenti();
                await TerimaAsync(e.Position.Location);
            }
        }

        private void SaatKelamaan(object sender, EventArgs e)
        {
            Berhenti();
            jeda = JedaGagal;
            LaporGagal("Lokasi laptop tidak didapat dalam 60 detik");
        }

        private void LaporGagal(string sebab)
        {
            Catat(sebab);
            Gagal?.Invoke(this, EventArgs.Empty);
        }

        private void Catat(string pesan)
        {
            if (pesan != catatanTerakhir)
            {
                Catatan.Tulis(pesan);
                catatanTerakhir = pesan;
            }
        }

        private static Jawaban Urai(string json)
        {
            DataContractJsonSerializer pembaca = new DataContractJsonSerializer(typeof(Jawaban));

            using (MemoryStream aliran = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (Jawaban)pembaca.ReadObject(aliran);
            }
        }

        [DataContract]
        private class Jawaban
        {
            [DataMember(Name = "countryCode")]
            public string Negara { get; set; }

            [DataMember(Name = "city")]
            public string Kota { get; set; }

            [DataMember(Name = "localityInfo")]
            public Rincian Rincian { get; set; }
        }

        [DataContract]
        private class Rincian
        {
            [DataMember(Name = "administrative")]
            public List<Daerah> Daerah { get; set; }
        }

        [DataContract]
        private class Daerah
        {
            [DataMember(Name = "wikidataId")]
            public string Nomor { get; set; }

            [DataMember(Name = "order")]
            public int Urutan { get; set; }
        }
    }
}
