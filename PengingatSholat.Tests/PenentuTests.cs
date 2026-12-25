using System;
using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PenentuTests
    {
        private static readonly List<JadwalHari> Jadwal = new List<JadwalHari>
        {
            Hari(25, "04:15", "05:35", "11:56", "15:22", "18:10", "19:26"),
            Hari(26, "04:16", "05:35", "11:57", "15:23", "18:11", "19:26"),
        };

        [Fact]
        public void SoreHari_BerikutnyaMaghrib()
        {
            WaktuSholat hasil = Penentu.Berikutnya(Jam(25, 16, 50), Jadwal);

            Assert.Equal(Sholat.Maghrib, hasil.Sholat);
            Assert.Equal(Jam(25, 18, 10), hasil.Waktu);
        }

        [Fact]
        public void TepatMaghrib_BerikutnyaIsya()
        {
            WaktuSholat hasil = Penentu.Berikutnya(Jam(25, 18, 10), Jadwal);

            Assert.Equal(Sholat.Isya, hasil.Sholat);
        }

        [Fact]
        public void SetelahIsya_BerikutnyaSubuhBesok()
        {
            WaktuSholat hasil = Penentu.Berikutnya(Jam(25, 22, 0), Jadwal);

            Assert.Equal(Sholat.Subuh, hasil.Sholat);
            Assert.Equal(Jam(26, 4, 16), hasil.Waktu);
        }

        [Fact]
        public void ZonaLaptopSalah_SisaWaktuTetapBenar()
        {
            DateTimeOffset jamWita = new DateTimeOffset(
                2026,
                12,
                25,
                17,
                50,
                0,
                TimeSpan.FromHours(8)
            );

            WaktuSholat hasil = Penentu.Berikutnya(jamWita, Jadwal);

            Assert.Equal(TimeSpan.FromMinutes(80), hasil.Waktu - jamWita);
        }

        [Fact]
        public void JadwalHabis_HasilnyaNull()
        {
            Assert.Null(Penentu.Berikutnya(Jam(26, 23, 0), Jadwal));
        }

        [Theory]
        [InlineData(80 * 60, "1 jam 20 menit lagi")]
        [InlineData(60 * 60, "1 jam lagi")]
        [InlineData(59 * 60, "59 menit lagi")]
        [InlineData(30, "1 menit lagi")]
        public void TeksSisa_MudahDibaca(int detik, string harapan)
        {
            Assert.Equal(harapan, Penentu.TeksSisa(TimeSpan.FromSeconds(detik)));
        }

        [Fact]
        public void TeksTray_JamnyaSelaluPakaiTitikDua()
        {
            CultureInfo semula = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("id-ID");

            try
            {
                WaktuSholat maghrib = new WaktuSholat
                {
                    Sholat = Sholat.Maghrib,
                    Waktu = Jam(25, 18, 10),
                };

                string hasil = Penentu.TeksTray(maghrib, Jam(25, 16, 50));

                Assert.Equal("Maghrib 18:10 - 1 jam 20 menit lagi", hasil);
            }
            finally
            {
                CultureInfo.CurrentCulture = semula;
            }
        }

        [Theory]
        [InlineData(0, 60)]
        [InlineData(45, 15)]
        public void JedaKeMenitBerikutnya_SampaiMenitBerganti(int detik, int harapan)
        {
            DateTimeOffset sekarang = Jam(25, 16, 50).AddSeconds(detik);

            Assert.Equal(TimeSpan.FromSeconds(harapan), Penentu.JedaKeMenitBerikutnya(sekarang));
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(61, true)]
        [InlineData(-120, true)]
        public void PerluMuat_JadwalLengkap_TiapSejam(int menitSejakMuat, bool harapan)
        {
            DateTimeOffset sekarang = Jam(25, 12, 0);

            Assert.Equal(
                harapan,
                Penentu.PerluMuat(sekarang, sekarang.AddMinutes(-menitSejakMuat), Jadwal)
            );
        }

        [Theory]
        [InlineData(20, false)]
        [InlineData(59, true)]
        public void PerluMuat_BesokBelumAda_TiapSemenit(int detikSejakMuat, bool harapan)
        {
            DateTimeOffset sekarang = Jam(26, 12, 0);

            Assert.Equal(
                harapan,
                Penentu.PerluMuat(sekarang, sekarang.AddSeconds(-detikSejakMuat), Jadwal)
            );
        }

        private static DateTimeOffset Jam(int tanggal, int jam, int menit)
        {
            return new DateTimeOffset(2026, 12, tanggal, jam, menit, 0, TimeSpan.FromHours(7));
        }

        private static JadwalHari Hari(
            int tanggal,
            string subuh,
            string terbit,
            string dzuhur,
            string ashar,
            string maghrib,
            string isya
        )
        {
            return new JadwalHari
            {
                Tanggal = new DateTime(2026, 12, tanggal),
                Zona = TimeSpan.FromHours(7),
                Subuh = TimeSpan.Parse(subuh),
                Terbit = TimeSpan.Parse(terbit),
                Dzuhur = TimeSpan.Parse(dzuhur),
                Ashar = TimeSpan.Parse(ashar),
                Maghrib = TimeSpan.Parse(maghrib),
                Isya = TimeSpan.Parse(isya),
            };
        }
    }
}
