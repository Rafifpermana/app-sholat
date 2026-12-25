using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PengingatSholat.Tests
{
    public class LokasiTests : IDisposable
    {
        private static readonly GeoCoordinate Rumah = new GeoCoordinate(-6.3512, 107.0398);

        private readonly Pengaturan pengaturan = new Pengaturan { IdKota = "1301" };
        private readonly List<string> alamat = new List<string>();
        private readonly string folder = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid());
        private readonly PencariLokasi pencari;
        private Func<Task<string>> balasan;
        private int ditemukan;
        private int gagal;

        public LokasiTests()
        {
            Catatan.Folder = folder;
            pencari = new PencariLokasi(pengaturan, tujuan =>
            {
                alamat.Add(tujuan);
                return balasan();
            });
            pencari.Ditemukan += (s, e) => ditemukan++;
            pencari.Gagal += (s, e) => gagal++;
        }

        public void Dispose()
        {
            pencari.Dispose();

            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Theory]
        [InlineData("Kab. Bekasi", "Setu")]
        [InlineData("Kab. Bogor", "Bogor")]
        [InlineData("Kota Bogor", "Bogor")]
        [InlineData("Kota Tangerang Selatan", "Tangerang Selatan")]
        [InlineData("Kota Jakarta", "Jakarta")]
        public void Cocokkan_MemakaiNomorBukanNama(string harapan, string namaDariLayanan)
        {
            string json = Json("ID", namaDariLayanan, Nomor(harapan));

            Assert.Equal(harapan, PencariLokasi.Cocokkan(json).Nama);
        }

        [Fact]
        public void Cocokkan_DuaDaerah_PilihYangPalingKhusus()
        {
            string json = Json("ID", "Yogyakarta", Nomor("Kota Yogyakarta"), Nomor("Kab. Sleman"));

            Assert.Equal("Kab. Sleman", PencariLokasi.Cocokkan(json).Nama);
        }

        [Fact]
        public void Cocokkan_NomorTidakAda_PakaiNamaKota()
        {
            Assert.Equal(
                "Kota Palangka Raya",
                PencariLokasi.Cocokkan(Json("ID", "Palangka Raya", "Q3891")).Nama
            );
        }

        [Theory]
        [InlineData("SG", "Singapura")]
        [InlineData("MY", "Bogor")]
        [InlineData("ID", "")]
        [InlineData("ID", "Setu")]
        public void Cocokkan_TidakAdaDiDaftar_Kosong(string negara, string nama)
        {
            Assert.Null(PencariLokasi.Cocokkan(Json(negara, nama, "Q1")));
        }

        [Fact]
        public void Alamat_HanyaDuaDesimalDanMemakaiTitik()
        {
            CultureInfo semula = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("id-ID");
            string hasil = PencariLokasi.Alamat(new GeoCoordinate(-6.28765, 106.71832));
            CultureInfo.CurrentCulture = semula;

            Assert.Contains("latitude=-6.29&longitude=106.72&", hasil);
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(5000, true)]
        [InlineData(25000, false)]
        public void CukupTepat_TebakanKasarDitolak(double meleset, bool harapan)
        {
            GeoCoordinate tempat = new GeoCoordinate(-6.2, 106.8) { HorizontalAccuracy = meleset };

            Assert.Equal(harapan, PencariLokasi.CukupTepat(tempat));
        }

        [Fact]
        public async Task PindahJauh_KotaBerganti_PindahDekatTidakBertanyaLagi()
        {
            balasan = () => Task.FromResult(Json("ID", "Setu", Nomor("Kab. Bekasi")));
            await pencari.TerimaAsync(Rumah);

            Assert.Equal("Kab. Bekasi", pengaturan.Kota.Nama);
            Assert.Equal(1, ditemukan);

            await pencari.TerimaAsync(new GeoCoordinate(-6.3812, 107.0398));
            Assert.Single(alamat);

            balasan = () => Task.FromResult(Json("ID", "Makassar", Nomor("Kota Makassar")));
            await pencari.TerimaAsync(new GeoCoordinate(-5.14, 119.43));
            Assert.Equal(2, alamat.Count);
            Assert.Equal("Makassar", pengaturan.Kota.NamaPendek);
        }

        [Fact]
        public async Task Offline_KotaTerakhirTetapDipakai_LaluDicobaLagi()
        {
            balasan = () => Task.FromException<string>(new Exception("tidak ada internet"));
            await pencari.TerimaAsync(Rumah);

            Assert.Equal("1301", pengaturan.IdKota);
            Assert.Equal(1, gagal);

            balasan = () => Task.FromResult(Json("ID", "Setu", Nomor("Kab. Bekasi")));
            await pencari.TerimaAsync(Rumah);
            Assert.Equal("Kab. Bekasi", pengaturan.Kota.Nama);
        }

        [Fact]
        public async Task KotaDipilihSendiriSaatMenunggu_PilihanItuYangDipakai()
        {
            TaskCompletionSource<string> menunggu = new TaskCompletionSource<string>();
            balasan = () => menunggu.Task;
            Task proses = pencari.TerimaAsync(Rumah);

            pengaturan.IdKota = "2622";
            pengaturan.LokasiOtomatis = false;
            menunggu.SetResult(Json("ID", "Setu", Nomor("Kab. Bekasi")));
            await proses;

            Assert.Equal("2622", pengaturan.IdKota);
            Assert.Equal(0, ditemukan);
        }

        [Fact]
        public void Pengaturan_LokasiOtomatisTersimpan()
        {
            string berkas = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid() + ".txt");
            Assert.True(new Pengaturan().LokasiOtomatis);
            Assert.False(new Pengaturan().KotaSudahDiketahui);

            new Pengaturan { IdKota = "2622", LokasiOtomatis = false }.Simpan(berkas);
            Pengaturan hasil = Pengaturan.Muat(berkas);
            File.Delete(berkas);

            Assert.False(hasil.LokasiOtomatis);
            Assert.True(hasil.KotaSudahDiketahui);
        }

        private static string Nomor(string nama)
        {
            return DaftarKota.Semua.Single(kota => kota.Nama == nama).NomorWikidata;
        }

        private static string Json(string negara, string nama, params string[] nomor)
        {
            IEnumerable<string> daerah = nomor.Select(
                (n, i) => "{\"wikidataId\":\"" + n + "\",\"order\":" + (i + 8) + "}"
            );

            return "{\"countryCode\":\""
                + negara
                + "\",\"city\":\""
                + nama
                + "\",\"localityInfo\":{\"administrative\":["
                + string.Join(",", daerah.Reverse())
                + "]}}";
        }
    }
}
