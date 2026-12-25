using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class AturanAdzanTests
    {
        private static readonly List<JadwalHari> Jadwal = new List<JadwalHari>
        {
            Hari(25),
            Hari(26),
        };

        [Theory]
        [InlineData("25 17:59:59", "25 15:22", Bentuk.Kecil, Sholat.Maghrib, Bunyi.Tidak)]
        [InlineData("25 18:00:00", "25 15:22", Bentuk.Segera, Sholat.Maghrib, Bunyi.Tidak)]
        [InlineData("25 18:10:00", "25 15:22", Bentuk.Adzan, Sholat.Maghrib, Bunyi.Adzan)]
        [InlineData("25 18:12:00", "25 18:10", Bentuk.Kecil, Sholat.Isya, Bunyi.Tidak)]
        public void HariBiasa(
            string sekarang,
            string sudahSampai,
            Bentuk bentuk,
            Sholat sholat,
            Bunyi bunyi
        )
        {
            Periksa(sekarang, sudahSampai, bentuk, sholat, bunyi);
        }

        [Theory]
        [InlineData("25 12:01:00", "25 04:15", Bentuk.Adzan, Sholat.Dzuhur, Bunyi.Adzan)]
        [InlineData("25 12:04:00", "25 04:15", Bentuk.Terlewat, Sholat.Dzuhur, Bunyi.Pendek)]
        [InlineData("25 15:30:00", "25 04:15", Bentuk.Terlewat, Sholat.Ashar, Bunyi.Pendek)]
        [InlineData("26 04:17:00", "25 15:22", Bentuk.Adzan, Sholat.Subuh, Bunyi.Adzan)]
        [InlineData("26 05:34:00", "25 19:26", Bentuk.Terlewat, Sholat.Subuh, Bunyi.Pendek)]
        [InlineData("26 05:35:00", "25 19:26", Bentuk.Kecil, Sholat.Dzuhur, Bunyi.Tidak)]
        [InlineData("26 04:06:00", "25 18:10", Bentuk.Segera, Sholat.Subuh, Bunyi.Tidak)]
        public void BangunDariTidur(
            string sekarang,
            string sudahSampai,
            Bentuk bentuk,
            Sholat sholat,
            Bunyi bunyi
        )
        {
            Periksa(sekarang, sudahSampai, bentuk, sholat, bunyi);
        }

        [Theory]
        [InlineData("25 18:09:00", "25 18:10", Bentuk.Kecil, Sholat.Maghrib, Bunyi.Tidak)]
        [InlineData("25 18:10:00", "25 18:06", Bentuk.Kecil, Sholat.Isya, Bunyi.Tidak)]
        public void AdzanYangSama_TidakDuaKali(
            string sekarang,
            string sudahSampai,
            Bentuk bentuk,
            Sholat sholat,
            Bunyi bunyi
        )
        {
            Periksa(sekarang, sudahSampai, bentuk, sholat, bunyi);
        }

        [Fact]
        public void BaruDipasang_YangSudahLewatTidakMuncul_YangBerikutnyaMuncul()
        {
            DateTimeOffset awal = AturanAdzan.Awal(Jam("25 18:05"));

            Assert.Equal(Bentuk.Segera, AturanAdzan.Putuskan(Jam("25 18:05"), awal, Jadwal).Bentuk);
            Assert.Equal(Bentuk.Adzan, AturanAdzan.Putuskan(Jam("25 18:10"), awal, Jadwal).Bentuk);
            Assert.Equal(
                Bentuk.Kecil,
                AturanAdzan
                    .Putuskan(Jam("25 14:00"), AturanAdzan.Awal(Jam("25 14:00")), Jadwal)
                    .Bentuk
            );
        }

        [Fact]
        public void SebelumSubuh_JadwalKemarinTidakAda_TetapAman()
        {
            Periksa("25 01:00:00", "24 18:10", Bentuk.Kecil, Sholat.Subuh, Bunyi.Tidak);
        }

        [Fact]
        public void Benarkan_JamSempatKelewatMaju_AdzanBerikutnyaTetapMuncul()
        {
            DateTimeOffset benar = AturanAdzan.Benarkan(Jam("25 19:26"), Jam("25 16:26"));

            Assert.Equal(Bentuk.Adzan, AturanAdzan.Putuskan(Jam("25 18:10"), benar, Jadwal).Bentuk);
            Assert.Equal(Jam("25 18:10"), AturanAdzan.Benarkan(Jam("25 18:10"), Jam("25 18:09")));
        }

        [Theory]
        [InlineData(Bentuk.Jadwal, "25 18:00:00", Bentuk.Segera, true)]
        [InlineData(Bentuk.Jadwal, "25 18:10:00", Bentuk.Adzan, false)]
        [InlineData(Bentuk.Adzan, "25 12:05:59", Bentuk.Kecil, true)]
        [InlineData(Bentuk.Adzan, "25 12:06:00", Bentuk.Kecil, false)]
        [InlineData(Bentuk.Terlewat, "25 14:00:00", Bentuk.Kecil, true)]
        [InlineData(Bentuk.Terlewat, "25 15:12:00", Bentuk.Segera, false)]
        [InlineData(Bentuk.Kecil, "25 14:00:00", Bentuk.Kecil, false)]
        public void Bertahan_SampaiAdaYangLebihPenting(
            Bentuk tampil,
            string sekarang,
            Bentuk baru,
            bool harapan
        )
        {
            WaktuSholat dzuhur = new WaktuSholat
            {
                Sholat = Sholat.Dzuhur,
                Waktu = Jam("25 11:56"),
                Hari = Jadwal[0],
            };

            Assert.Equal(
                harapan,
                AturanAdzan.Bertahan(tampil, dzuhur, new Keputusan { Bentuk = baru }, Jam(sekarang))
            );
        }

        [Fact]
        public void Bertahan_SubuhTerlewat_HilangSaatMatahariTerbit()
        {
            WaktuSholat subuh = new WaktuSholat
            {
                Sholat = Sholat.Subuh,
                Waktu = Jam("25 04:15"),
                Hari = Jadwal[0],
            };
            Keputusan kecil = new Keputusan { Bentuk = Bentuk.Kecil };

            Assert.True(AturanAdzan.Bertahan(Bentuk.Terlewat, subuh, kecil, Jam("25 05:34")));
            Assert.False(AturanAdzan.Bertahan(Bentuk.Terlewat, subuh, kecil, Jam("25 05:35")));
        }

        [Fact]
        public void Riwayat_DisimpanDibacaDanTahanBerkasRusak()
        {
            string folder = Path.Combine(Path.GetTempPath(), "uji-riwayat-" + Guid.NewGuid());
            Riwayat riwayat = new Riwayat(folder);

            try
            {
                Assert.Null(riwayat.Baca());

                riwayat.Simpan(Jam("25 18:10"));
                Assert.Equal(Jam("25 18:10"), new Riwayat(folder).Baca());

                File.WriteAllText(Path.Combine(folder, "terakhir.txt"), "rusak");
                Assert.Null(riwayat.Baca());
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private static void Periksa(
            string sekarang,
            string sudahSampai,
            Bentuk bentuk,
            Sholat sholat,
            Bunyi bunyi
        )
        {
            Keputusan hasil = AturanAdzan.Putuskan(Jam(sekarang), Jam(sudahSampai), Jadwal);

            Assert.Equal(bentuk, hasil.Bentuk);
            Assert.Equal(sholat, hasil.Sholat.Sholat);
            Assert.Equal(bunyi, hasil.Bunyi);
        }

        private static DateTimeOffset Jam(string tanggalDanJam)
        {
            string[] bagian = tanggalDanJam.Split(' ');
            DateTime tanggal = new DateTime(2026, 12, int.Parse(bagian[0]));

            return new DateTimeOffset(tanggal + TimeSpan.Parse(bagian[1]), TimeSpan.FromHours(7));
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
