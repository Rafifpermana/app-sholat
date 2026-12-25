using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class HitungLokalTests
    {
        private const double Lintang = -6.2;
        private const double Bujur = 106.8167;
        private static readonly TimeSpan Wib = TimeSpan.FromHours(7);
        private static readonly DateTime HariIni = new DateTime(2027, 1, 15);

        [Theory]
        [InlineData("jakarta-2027-01.json", 2027, 1, -6.2, 106.8167)]
        [InlineData("bandung-2026-12.json", 2026, 12, -6.9175, 107.6191)]
        public void Hitung_DekatDenganKemenag(string berkas, int tahun, int bulan, double lintang, double bujur)
        {
            string json = File.ReadAllText("Contoh/" + berkas);

            foreach (JadwalHari asli in SumberKemenag.Baca(json, tahun, bulan, Wib))
            {
                JadwalHari hitungan = HitungLokal.Hitung(asli.Tanggal, lintang, bujur, Wib);

                foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
                {
                    double selisih = (hitungan.Waktu(sholat) - asli.Waktu(sholat)).TotalMinutes;

                    if (sholat == Sholat.Maghrib)
                    {
                        Assert.InRange(selisih, 0, 6);
                    }
                    else
                    {
                        Assert.InRange(selisih, -1, 1);
                    }
                }
            }
        }

        [Fact]
        public void Lengkapi_JadwalKosong_HitungHariIniDanBesok()
        {
            List<JadwalHari> hasil = HitungLokal.Lengkapi(new List<JadwalHari>(), HariIni, Lintang, Bujur, Wib);

            Assert.Equal(2, hasil.Count);
            Assert.Equal(HariIni, hasil[0].Tanggal);
            Assert.Equal(HariIni.AddDays(1), hasil[1].Tanggal);
            Assert.True(hasil[0].Perkiraan);
        }

        [Fact]
        public void Lengkapi_JadwalKemenagAda_TidakDiubah()
        {
            string json = File.ReadAllText("Contoh/jakarta-2027-01.json");
            List<JadwalHari> kemenag = SumberKemenag.Baca(json, 2027, 1, Wib);

            List<JadwalHari> hasil = HitungLokal.Lengkapi(kemenag, HariIni, Lintang, Bujur, Wib);

            Assert.Equal(kemenag, hasil);
        }

        [Theory]
        [InlineData(true, "Perkiraan 1 jam 20 menit")]
        [InlineData(false, "1 jam 20 menit lagi")]
        public void TeksPulau_MenandaiPerkiraan(bool perkiraan, string harapan)
        {
            DateTimeOffset sekarang = new DateTimeOffset(2027, 1, 15, 16, 50, 0, Wib);
            JadwalHari hari = new JadwalHari
            {
                Tanggal = HariIni,
                Zona = Wib,
                Perkiraan = perkiraan,
                Maghrib = new TimeSpan(18, 10, 0)
            };

            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, new List<JadwalHari> { hari });

            Assert.Equal(harapan, Penentu.TeksPulau(berikutnya, sekarang));
        }
    }
}