using System;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PeristiwaTests
    {
        [Theory]
        [InlineData(Bentuk.Adzan, 434, 54, Tombol.Hentikan)]
        [InlineData(Bentuk.Adzan, 100, 54, Tombol.Tidak)]
        [InlineData(Bentuk.Terlewat, 394, 42, Tombol.Oke)]
        [InlineData(Bentuk.Terlewat, 100, 42, Tombol.Tidak)]
        [InlineData(Bentuk.Segera, 174, 30, Tombol.Tidak)]
        public void TombolDi_SesuaiBentuknya(Bentuk bentuk, float x, float y, Tombol harapan)
        {
            Assert.Equal(harapan, Tata.TombolDi(bentuk, new PointF(x, y)));
        }

        [Theory]
        [InlineData(Bentuk.Kecil, false, true)]
        [InlineData(Bentuk.Kecil, true, false)]
        [InlineData(Bentuk.Adzan, true, true)]
        public void Tampil_HanyaKecilYangBersembunyiSaatLayarPenuh(
            Bentuk bentuk,
            bool layarPenuh,
            bool harapan
        )
        {
            Assert.Equal(harapan, Tata.Tampil(bentuk, layarPenuh));
        }

        [Theory]
        [InlineData(600, "10:00")]
        [InlineData(582, "9:42")]
        [InlineData(4.2, "0:05")]
        public void TeksHitungMundur_MenitDanDetik(double detik, string harapan)
        {
            Assert.Equal(harapan, Penentu.TeksHitungMundur(TimeSpan.FromSeconds(detik)));
        }

        [Theory]
        [InlineData(4250, 250)]
        [InlineData(5000, 1000)]
        public void JedaHitungMundur_SampaiAngkanyaBerganti(int milidetik, int harapan)
        {
            Assert.Equal(
                harapan,
                Penentu.JedaHitungMundur(TimeSpan.FromMilliseconds(milidetik)).TotalMilliseconds,
                3
            );
        }

        [Fact]
        public void TeksTerlewat_MenitnyaDibulatkanKeBawah()
        {
            WaktuSholat dzuhur = new WaktuSholat { Sholat = Sholat.Dzuhur, Waktu = Jam(11, 56, 0) };

            Assert.Equal(
                "Sejak 11:56, 25 menit lalu",
                Penentu.TeksTerlewat(dzuhur, Jam(12, 21, 40))
            );
        }

        [Fact]
        public void Gelombang_TiapBatangBergerakSendiri()
        {
            for (float detik = 0; detik < 3; detik += 0.1f)
            {
                Assert.InRange(Gerak.Gelombang(0, detik), 0.35f, 1f);
            }

            Assert.NotEqual(Gerak.Gelombang(0, 1), Gerak.Gelombang(1, 1));
            Assert.NotEqual(Gerak.Gelombang(0, 1), Gerak.Gelombang(0, 1.2f));
        }

        private static DateTimeOffset Jam(int jam, int menit, int detik)
        {
            return new DateTimeOffset(2026, 12, 25, jam, menit, detik, TimeSpan.FromHours(7));
        }
    }
}
