using System;
using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PulauTests
    {
        private static readonly JadwalHari Jumat = Hari(25);
        private static readonly JadwalHari Sabtu = Hari(26);

        [Fact]
        public void Kecil_DiklikDiManaSaja_MembukaJadwal()
        {
            Assert.Equal(Tombol.Buka, Tata.TombolDi(Bentuk.Kecil, new PointF(143, 19)));
        }

        [Theory]
        [InlineData(494, 272, Tombol.Tutup)]
        [InlineData(280, 100, Tombol.Tidak)]
        public void Jadwal_HanyaTombolTutupYangBisaDiklik(float x, float y, Tombol harapan)
        {
            Assert.Equal(harapan, Tata.TombolDi(Bentuk.Jadwal, new PointF(x, y)));
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(11, 56, 151)]
        [InlineData(16, 46, 302.5)]
        [InlineData(19, 26, 454)]
        public void Matahari_BergerakMengikutiWaktuSholat(int jam, int menit, float harapan)
        {
            Assert.Equal(harapan, Tata.PosisiMatahari(Jumat, Jam(25, jam, menit)), 1);
        }

        [Fact]
        public void Matahari_JadwalBesok_MenungguDiUjungKiri()
        {
            Assert.Equal(0f, Tata.PosisiMatahari(Sabtu, Jam(25, 20, 0)));
        }

        [Fact]
        public void Gerak_MulaiPelanLewatSedikitLaluPas()
        {
            Assert.Equal(0f, Gerak.Lembut(0), 3);
            Assert.InRange(Gerak.Lembut(0.7f), 1.01f, 1.05f);
            Assert.Equal(1f, Gerak.Lembut(1), 3);
        }

        [Fact]
        public void Antara_SetengahJalan()
        {
            Assert.Equal(423f, Gerak.Antara(286, 560, 0.5f));
        }

        [Fact]
        public void SetelahIsya_JadwalYangDibawaAdalahBesok()
        {
            WaktuSholat hasil = Penentu.Berikutnya(
                Jam(25, 20, 0),
                new List<JadwalHari> { Jumat, Sabtu }
            );

            Assert.Same(Sabtu, hasil.Hari);
        }

        [Theory]
        [InlineData(16, "Jumat, 25 Desember")]
        [InlineData(20, "Besok, 26 Desember")]
        public void TeksTanggal_BahasaIndonesia(int jam, string harapan)
        {
            JadwalHari hari = jam < 19 ? Jumat : Sabtu;

            Assert.Equal(harapan, Penentu.TeksTanggal(hari, Jam(25, jam, 0)));
        }

        private static DateTimeOffset Jam(int tanggal, int jam, int menit)
        {
            return new DateTimeOffset(2026, 12, tanggal, jam, menit, 0, TimeSpan.FromHours(7));
        }

        private static JadwalHari Hari(int tanggal)
        {
            return new JadwalHari
            {
                Tanggal = new DateTime(2026, 12, tanggal),
                Zona = TimeSpan.FromHours(7),
                Subuh = new TimeSpan(4, 15, 0),
                Terbit = new TimeSpan(5, 35, 0),
                Dzuhur = new TimeSpan(11, 56, 0),
                Ashar = new TimeSpan(15, 22, 0),
                Maghrib = new TimeSpan(18, 10, 0),
                Isya = new TimeSpan(19, 26, 0),
            };
        }
    }
}
