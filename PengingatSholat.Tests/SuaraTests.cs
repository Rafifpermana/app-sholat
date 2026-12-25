using System;
using System.Linq;
using Xunit;

namespace PengingatSholat.Tests
{
    public class SuaraTests
    {
        [Theory]
        [InlineData(Sholat.Subuh, "subuh.mp3")]
        [InlineData(Sholat.Maghrib, "azan_biasa.mp3")]
        public void Berkas_SubuhPunyaAdzanSendiri(Sholat sholat, string harapan)
        {
            Assert.EndsWith(harapan, PemutarAdzan.Berkas(sholat));
        }

        [Theory]
        [InlineData(Sholat.Subuh)]
        [InlineData(Sholat.Isya)]
        public void Adzan_BisaDibacaDanPanjangnyaWajar(Sholat sholat)
        {
            using (SumberSuara sumber = new SumberSuara(PemutarAdzan.Berkas(sholat), 80))
            {
                Assert.InRange(sumber.Panjang, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(4.5));
                Assert.True(PalingKeras(sumber) > 0.05f);
                Assert.True(sumber.Posisi > TimeSpan.FromSeconds(9));
            }
        }

        [Fact]
        public void Volume_SetengahBerartiSetengahKeras()
        {
            using (SumberSuara penuh = new SumberSuara(PemutarAdzan.Berkas(Sholat.Isya), 100))
            using (SumberSuara setengah = new SumberSuara(PemutarAdzan.Berkas(Sholat.Isya), 50))
            {
                Assert.Equal(PalingKeras(penuh) / 2, PalingKeras(setengah), 3);
            }
        }

        [Fact]
        public void SetelahDitutup_TidakAdaSuaraLagi()
        {
            SumberSuara sumber = new SumberSuara(PemutarAdzan.Berkas(Sholat.Isya), 80);
            sumber.Dispose();

            Assert.Equal(0, sumber.Read(new float[1000], 0, 1000));
        }

        [Fact]
        public void Disenyapkan_AdzanTetapBerjalanLaluTerdengarLagi()
        {
            using (SumberSuara sumber = new SumberSuara(PemutarAdzan.Berkas(Sholat.Isya), 80))
            {
                sumber.Senyap = true;
                Assert.Equal(0f, PalingKeras(sumber));
                Assert.True(sumber.Posisi > TimeSpan.FromSeconds(9));

                sumber.Senyap = false;
                Assert.True(PalingKeras(sumber) > 0.05f);
            }
        }

        private static float PalingKeras(SumberSuara sumber)
        {
            float[] sepuluhDetik = new float[
                sumber.WaveFormat.SampleRate * sumber.WaveFormat.Channels * 10
            ];
            sumber.Read(sepuluhDetik, 0, sepuluhDetik.Length);

            return sepuluhDetik.Max(x => Math.Abs(x));
        }
    }
}
