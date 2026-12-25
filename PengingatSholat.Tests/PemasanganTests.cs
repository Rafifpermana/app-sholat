using System.Diagnostics;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PemasanganTests
    {
        private static readonly string Program = typeof(Aplikasi).Assembly.Location;

        [Fact]
        public void Program_PunyaNamaDanVersi()
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(Program);

            Assert.Equal("Pengingat Sholat", info.FileDescription);
            Assert.Equal("1.0.0.0", info.FileVersion);
        }

        [Fact]
        public void JendelaPengaturan_MemakaiIkonAplikasi()
        {
            using (
                PengaturanForm jendela = new PengaturanForm(
                    new Pengaturan(),
                    new MulaiOtomatis("Software", "uji")
                )
            )
            using (Bitmap gambar = jendela.Icon.ToBitmap())
            {
                Assert.True(jendela.ShowIcon);
                Assert.Equal(
                    PelukisPulau.Warna(Sholat.Isya).ToArgb(),
                    gambar.GetPixel(10, 16).ToArgb()
                );
            }
        }
    }
}
