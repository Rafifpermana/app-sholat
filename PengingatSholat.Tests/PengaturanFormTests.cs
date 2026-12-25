using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using Xunit;

namespace PengingatSholat.Tests
{
    public class PengaturanFormTests : IDisposable
    {
        private const string Program = @"C:\Folder Uji\PengingatSholat.exe";

        private readonly string kunci = @"Software\PengingatSholatUji-" + Guid.NewGuid();
        private readonly Pengaturan pengaturan = new Pengaturan();
        private readonly MulaiOtomatis mulai;
        private readonly PengaturanForm jendela;
        private int berubah;

        public PengaturanFormTests()
        {
            mulai = new MulaiOtomatis(kunci, Program);
            jendela = new PengaturanForm(pengaturan, mulai);
            jendela.Berubah += (s, e) => berubah++;
        }

        public void Dispose()
        {
            jendela.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(kunci, false);
        }

        [Fact]
        public void MulaiOtomatis_BisaDinyalakanDanDimatikan()
        {
            Assert.False(mulai.Aktif);

            mulai.Atur(true);
            Assert.True(mulai.Aktif);
            Assert.False(new MulaiOtomatis(kunci, @"C:\Lain\PengingatSholat.exe").Aktif);

            mulai.Atur(false);
            Assert.False(mulai.Aktif);
        }

        [Fact]
        public void MulaiOtomatis_AlamatMemakaiTandaKutip()
        {
            mulai.Atur(true);

            using (RegistryKey isi = Registry.CurrentUser.OpenSubKey(kunci))
            {
                Assert.Equal("\"" + Program + "\"", isi.GetValue("PengingatSholat"));
            }
        }

        [Theory]
        [InlineData(0, 1, 1)]
        [InlineData(10, 1, 10)]
        [InlineData(-10, -1, -10)]
        public void UbahKoreksi_PalingJauhSepuluhMenit(int awal, int selisih, int harapan)
        {
            pengaturan.Koreksi[Sholat.Maghrib] = awal;

            pengaturan.UbahKoreksi(Sholat.Maghrib, selisih);

            Assert.Equal(harapan, pengaturan.Koreksi[Sholat.Maghrib]);
        }

        [Fact]
        public void SaatDibuka_IsinyaSesuaiPengaturanDanBelumAdaPerubahan()
        {
            Assert.True(Cari<RadioButton>("Isya Adzan").Checked);
            Assert.True(Cari<CheckBox>("Selalu tampil di layar").Checked);
            Assert.False(Cari<CheckBox>("Tampilkan jadwal saat mulai").Checked);
            Assert.False(Cari<CheckBox>("Jalan saat Windows menyala").Checked);
            Assert.Equal(80, Cari<TrackBar>("Volume adzan").Value);
            Assert.Equal(0, berubah);
        }

        [Fact]
        public void PilihMode_HanyaMengubahSholatItu()
        {
            Cari<RadioButton>("Dzuhur Tanpa suara").Checked = true;

            Assert.Equal(ModeSholat.TanpaSuara, pengaturan.Mode[Sholat.Dzuhur]);
            Assert.Equal(ModeSholat.Adzan, pengaturan.Mode[Sholat.Ashar]);
            Assert.False(Cari<RadioButton>("Dzuhur Adzan").Checked);
            Assert.Equal(1, berubah);
        }

        [Fact]
        public void VolumeDanCentang_LangsungMengubahPengaturan()
        {
            Cari<TrackBar>("Volume adzan").Value = 35;
            Cari<CheckBox>("Ingatkan 10 menit sebelumnya").Checked = false;
            Cari<CheckBox>("Jalan saat Windows menyala").Checked = true;

            Assert.Equal(35, pengaturan.Volume);
            Assert.False(pengaturan.Ingatkan);
            Assert.True(mulai.Aktif);
            Assert.Equal(3, berubah);
        }

        [Fact]
        public void Segarkan_MengikutiPerubahanDariTray()
        {
            pengaturan.SelaluTampil = false;

            jendela.Segarkan();

            Assert.False(Cari<CheckBox>("Selalu tampil di layar").Checked);
            Assert.Equal(0, berubah);
        }

        [Fact]
        public void AturVolume_BerlakuSaatAdzanSedangDiputar()
        {
            using (SumberSuara sumber = new SumberSuara(PemutarAdzan.Berkas(Sholat.Isya), 80))
            {
                float[] suara = new float[
                    sumber.WaveFormat.SampleRate * sumber.WaveFormat.Channels * 5
                ];
                sumber.AturVolume(0);
                sumber.Read(suara, 0, suara.Length);
                Assert.Equal(0f, suara.Max());

                sumber.Senyap = true;
                sumber.AturVolume(100);
                sumber.Read(suara, 0, suara.Length);
                Assert.Equal(0f, suara.Max());

                sumber.Senyap = false;
                sumber.Read(suara, 0, suara.Length);
                Assert.True(suara.Max() > 0.05f);
            }
        }

        [Fact]
        public void TombolPengaturan_AdaDiBentukJadwal()
        {
            Assert.Equal(Tombol.Pengaturan, Tata.TombolDi(Bentuk.Jadwal, new PointF(392, 272)));
            Assert.Equal(Tombol.Tutup, Tata.TombolDi(Bentuk.Jadwal, new PointF(494, 272)));
            Assert.False(Tata.Pengaturan.IntersectsWith(Tata.Tutup));
        }

        private T Cari<T>(string nama)
            where T : Control
        {
            return Semua(jendela).OfType<T>().Single(x => x.AccessibleName == nama);
        }

        private static Control[] Semua(Control induk)
        {
            return induk
                .Controls.Cast<Control>()
                .SelectMany(x => Semua(x).Concat(new[] { x }))
                .ToArray();
        }
    }
}
