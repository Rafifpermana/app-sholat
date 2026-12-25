using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PengaturanTests : IDisposable
    {
        private static readonly List<JadwalHari> Jadwal = new List<JadwalHari>
        {
            Hari(25),
            Hari(26),
        };
        private readonly string berkas = Path.Combine(
            Path.GetTempPath(),
            "uji-" + Guid.NewGuid() + ".txt"
        );

        public void Dispose()
        {
            File.Delete(berkas);
        }

        [Fact]
        public void BerkasBelumAda_PakaiBawaan()
        {
            Pengaturan hasil = Pengaturan.Muat(berkas);

            Assert.Equal(80, hasil.Volume);
            Assert.True(hasil.SelaluTampil);
            Assert.True(hasil.Ingatkan);
            Assert.False(hasil.JadwalSaatMulai);
            Assert.Null(hasil.SenyapSampai);
            Assert.Equal(ModeSholat.Adzan, hasil.Mode[Sholat.Isya]);
            Assert.Equal(0, hasil.Koreksi[Sholat.Subuh]);
        }

        [Fact]
        public void DisimpanLaluDimuat_IsinyaSama()
        {
            Pengaturan awal = new Pengaturan
            {
                Volume = 35,
                SelaluTampil = false,
                Ingatkan = false,
                JadwalSaatMulai = true,
                SenyapSampai = Jam("25 17:50"),
            };
            awal.Mode[Sholat.Dzuhur] = ModeSholat.TanpaSuara;
            awal.Koreksi[Sholat.Maghrib] = -3;

            awal.Simpan(berkas);
            Pengaturan hasil = Pengaturan.Muat(berkas);

            Assert.Equal(35, hasil.Volume);
            Assert.False(hasil.SelaluTampil);
            Assert.False(hasil.Ingatkan);
            Assert.True(hasil.JadwalSaatMulai);
            Assert.Equal(Jam("25 17:50"), hasil.SenyapSampai);
            Assert.Equal(ModeSholat.TanpaSuara, hasil.Mode[Sholat.Dzuhur]);
            Assert.Equal(-3, hasil.Koreksi[Sholat.Maghrib]);
        }

        [Fact]
        public void BarisRusak_DilewatiDanAngkaDibatasi()
        {
            File.WriteAllLines(
                berkas,
                new[]
                {
                    "ngawur",
                    "Volume=abc",
                    "SelaluTampil=mungkin",
                    "ModeIsya=99",
                    "KoreksiSubuh=15",
                    "Ingatkan=False",
                }
            );

            Pengaturan hasil = Pengaturan.Muat(berkas);

            Assert.Equal(80, hasil.Volume);
            Assert.True(hasil.SelaluTampil);
            Assert.Equal(ModeSholat.Adzan, hasil.Mode[Sholat.Isya]);
            Assert.Equal(10, hasil.Koreksi[Sholat.Subuh]);
            Assert.False(hasil.Ingatkan);
        }

        [Theory]
        [InlineData("25 18:10", Bentuk.Adzan)]
        [InlineData("25 18:20", Bentuk.Terlewat)]
        public void Disenyapkan_PulauMunculTanpaBunyi(string sekarang, Bentuk bentuk)
        {
            Pengaturan pengaturan = new Pengaturan { SenyapSampai = Jam("25 19:00") };

            Keputusan hasil = Putuskan(sekarang, pengaturan);

            Assert.Equal(bentuk, hasil.Bentuk);
            Assert.Equal(Bunyi.Tidak, hasil.Bunyi);
        }

        [Fact]
        public void ModeTanpaSuara_HanyaUntukSholatItu()
        {
            Pengaturan pengaturan = new Pengaturan();
            pengaturan.Mode[Sholat.Maghrib] = ModeSholat.TanpaSuara;

            Assert.Equal(Bentuk.Adzan, Putuskan("25 18:10", pengaturan).Bentuk);
            Assert.Equal(Bunyi.Tidak, Putuskan("25 18:10", pengaturan).Bunyi);
            Assert.Equal(Bunyi.Adzan, Putuskan("25 19:26", pengaturan).Bunyi);
        }

        [Theory]
        [InlineData("25 18:00")]
        [InlineData("25 18:10")]
        [InlineData("25 18:20")]
        public void ModeMati_TidakMunculSamaSekali(string sekarang)
        {
            Pengaturan pengaturan = new Pengaturan();
            pengaturan.Mode[Sholat.Maghrib] = ModeSholat.Mati;

            Assert.Equal(Bentuk.Kecil, Putuskan(sekarang, pengaturan).Bentuk);
            Assert.Equal(Bunyi.Tidak, Putuskan(sekarang, pengaturan).Bunyi);
        }

        [Fact]
        public void IngatkanDimatikan_TidakAdaHitungMundur()
        {
            Assert.Equal(
                Bentuk.Kecil,
                Putuskan("25 18:00", new Pengaturan { Ingatkan = false }).Bentuk
            );
        }

        [Theory]
        [InlineData("25 14:00", true)]
        [InlineData("25 12:00", false)]
        [InlineData("28 13:00", false)]
        public void SedangSenyap_PalingLamaSehari(string sampai, bool harapan)
        {
            Pengaturan pengaturan = new Pengaturan { SenyapSampai = Jam(sampai) };

            Assert.Equal(harapan, pengaturan.SedangSenyap(Jam("25 13:00")));
        }

        [Fact]
        public void Koreksi_MenggeserSholatItuSajaTanpaMengubahAslinya()
        {
            Pengaturan pengaturan = new Pengaturan();
            pengaturan.Koreksi[Sholat.Maghrib] = 3;

            JadwalHari hasil = pengaturan.Terapkan(Jadwal)[0];

            Assert.Equal(Jam("25 18:13"), hasil.Waktu(Sholat.Maghrib));
            Assert.Equal(Jam("25 15:22"), hasil.Waktu(Sholat.Ashar));
            Assert.Equal(Jadwal[0].Terbit, hasil.Terbit);
            Assert.Equal(Jam("25 18:10"), Jadwal[0].Waktu(Sholat.Maghrib));
        }

        [Theory]
        [InlineData("25 17:50", "Senyap sampai 17:50")]
        [InlineData("26 00:00", "Senyap sampai besok")]
        public void TeksSenyap_JamAtauBesok(string sampai, string harapan)
        {
            Assert.Equal(harapan, Penentu.TeksSenyap(Jam(sampai)));
        }

        private static Keputusan Putuskan(string sekarang, Pengaturan pengaturan)
        {
            return AturanAdzan.Putuskan(Jam(sekarang), Jam("25 15:22"), Jadwal, pengaturan);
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
