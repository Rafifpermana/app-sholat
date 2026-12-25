using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

// Folder catatan dipakai bersama, jadi uji dijalankan bergantian
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PengingatSholat.Tests
{
    public class SumberKemenagTests : IDisposable
    {
        private static readonly TimeSpan Wib = TimeSpan.FromHours(7);
        private static readonly DateTime Tanggal15 = new DateTime(2027, 1, 15);

        private readonly string contoh = File.ReadAllText("Contoh/jakarta-2027-01.json");
        private readonly string folder = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid());

        public SumberKemenagTests()
        {
            Catatan.Folder = folder;
        }

        public void Dispose()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Baca_SebulanPenuh()
        {
            List<JadwalHari> hasil = SumberKemenag.Baca(contoh, 2027, 1, Wib);

            Assert.Equal(31, hasil.Count);
            Assert.Equal(new DateTime(2027, 1, 1), hasil[0].Tanggal);
            Assert.Equal(new TimeSpan(4, 19, 0), hasil[0].Subuh);
            Assert.Equal(new TimeSpan(5, 38, 0), hasil[0].Terbit);
            Assert.Equal(new TimeSpan(18, 13, 0), hasil[0].Maghrib);
        }

        [Theory]
        [InlineData("")]
        [InlineData("<html>Sedang perbaikan</html>")]
        [InlineData("{\"status\":false}")]
        public void Baca_BalasanRusak_Ditolak(string balasan)
        {
            Assert.Throws<FormatException>(() => SumberKemenag.Baca(balasan, 2027, 1, Wib));
        }

        [Fact]
        public void Baca_SatuHariHilang_Ditolak()
        {
            int hariKedua = contoh.IndexOf("{\"tanggal\":\"Sabtu, 02/01/2027\"");
            int hariKetiga = contoh.IndexOf("{\"tanggal\":\"Minggu, 03/01/2027\"");
            string kurang = contoh.Remove(hariKedua, hariKetiga - hariKedua);

            Assert.Throws<FormatException>(() => SumberKemenag.Baca(kurang, 2027, 1, Wib));
        }

        [Fact]
        public async Task Offline_PakaiYangTersimpan()
        {
            SumberKemenag online = new SumberKemenag(folder, alamat =>
                Task.FromResult(alamat.EndsWith("/1301/2027/01") ? contoh : "<html></html>"));
            await online.AmbilAsync("1301", Wib, Tanggal15);

            SumberKemenag offline = new SumberKemenag(folder, alamat =>
                throw new InvalidOperationException("tidak ada internet"));
            List<JadwalHari> hasil = await offline.AmbilAsync("1301", Wib, Tanggal15);

            Assert.Equal(31, hasil.Count);
        }

        [Fact]
        public async Task HalamanError_TidakDisimpan()
        {
            SumberKemenag sumber = new SumberKemenag(folder, alamat =>
                Task.FromResult("<html>Sedang perbaikan</html>"));

            List<JadwalHari> hasil = await sumber.AmbilAsync("1301", Wib, Tanggal15);

            Assert.Empty(hasil);
            Assert.Empty(Directory.GetFiles(folder, "jadwal-*"));
        }
    }
}