using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Xunit;

namespace PengingatSholat.Tests
{
    public class KotaTests
    {
        private const string NamaPanjang = "Kab. Kepulauan Siau Tagulandang Biaro";

        [Fact]
        public void Daftar_LengkapDanTidakAdaYangGanda()
        {
            Assert.Equal(517, DaftarKota.Semua.Count);
            Assert.Equal(517, DaftarKota.Semua.Select(kota => kota.Id).Distinct().Count());
            Assert.All(DaftarKota.Semua, kota => Assert.InRange(kota.Zona.TotalHours, 7, 9));
            Assert.All(DaftarKota.Semua, kota => Assert.InRange(kota.Lintang, -11.1, 6.1));
            Assert.All(DaftarKota.Semua, kota => Assert.InRange(kota.Bujur, 95, 141.1));
        }

        [Theory]
        [InlineData("1301", "Kota Jakarta", "Jakarta", 7)]
        [InlineData("2622", "Kota Makassar", "Makassar", 8)]
        [InlineData("3329", "Kota Jayapura", "Jayapura", 9)]
        [InlineData("1204", "Kab. Bogor", "Kab. Bogor", 7)]
        public void Dari_NamaDanZonanyaBenar(string id, string nama, string pendek, int zona)
        {
            Kota kota = DaftarKota.Dari(id);

            Assert.Equal(nama, kota.Nama);
            Assert.Equal(pendek, kota.NamaPendek);
            Assert.Equal(TimeSpan.FromHours(zona), kota.Zona);
        }

        [Theory]
        [InlineData("ngawur")]
        [InlineData("")]
        [InlineData(null)]
        public void Dari_IdTidakDikenal_PakaiJakarta(string id)
        {
            Assert.Equal("1301", DaftarKota.Dari(id).Id);
        }

        [Fact]
        public void Cari_TidakPeduliHurufBesarDanSpasi()
        {
            IEnumerable<string> hasil = DaftarKota.Cari("  BANDUNG ").Select(kota => kota.Nama);

            Assert.Equal(new[] { "Kab. Bandung", "Kota Bandung", "Kab. Bandung Barat" }, hasil);
            Assert.Equal(517, DaftarKota.Cari("").Count);
            Assert.Empty(DaftarKota.Cari("tidak ada"));
        }

        [Fact]
        public void Pengaturan_KotaTersimpan()
        {
            string berkas = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid() + ".txt");
            Assert.Equal("Jakarta", new Pengaturan().Kota.NamaPendek);

            new Pengaturan { IdKota = "2622" }.Simpan(berkas);
            Pengaturan hasil = Pengaturan.Muat(berkas);
            File.Delete(berkas);

            Assert.Equal("Makassar", hasil.Kota.NamaPendek);
        }

        [Fact]
        public void PilihKota_DaftarMenyempitSaatDiketik()
        {
            using (PilihKotaForm jendela = new PilihKotaForm(DaftarKota.Dari("2622")))
            {
                Assert.Equal("Kota Makassar", jendela.Terpilih.Nama);

                jendela.Saring("surabaya");
                Assert.Equal("Kota Surabaya", jendela.Terpilih.Nama);

                jendela.Saring("tidak ada");
                Assert.Null(jendela.Terpilih);
            }
        }

        [Fact]
        public void NamaKotaPanjang_TidakMenabrakGelombang()
        {
            IsiPulau isi = Isi(Bentuk.Adzan);

            using (Bitmap gambar = PelukisPulau.Isi(isi, 1))
            {
                Assert.True(Kosong(gambar, new Rectangle(326, 60, 50, 26)));
                Assert.False(Kosong(gambar, new Rectangle(96, 60, 200, 26)));
            }
        }

        [Fact]
        public void NamaKotaPanjang_TidakMenabrakSisaWaktu()
        {
            using (Bitmap gambar = PelukisPulau.Isi(Isi(Bentuk.Jadwal), 1))
            {
                Assert.True(Kosong(gambar, new Rectangle(270, 28, 60, 24)));
            }
        }

        private static IsiPulau Isi(Bentuk bentuk)
        {
            JadwalHari hari = HitungLokal.Hitung(
                new DateTime(2026, 12, 25),
                2.7,
                125.4,
                TimeSpan.FromHours(8)
            );
            WaktuSholat maghrib = new WaktuSholat
            {
                Sholat = Sholat.Maghrib,
                Waktu = hari.Waktu(Sholat.Maghrib),
                Hari = hari,
            };

            return new IsiPulau
            {
                Bentuk = bentuk,
                Berikutnya = maghrib,
                Sorotan = maghrib,
                Sekarang = maghrib.Waktu.AddMinutes(-5),
                Kota = NamaPanjang,
            };
        }

        private static bool Kosong(Bitmap gambar, Rectangle area)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top; y < area.Bottom; y++)
                {
                    if (gambar.GetPixel(x, y).A > 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
