using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Xunit;

namespace PengingatSholat.Tests
{
    public class TampilanTests
    {
        private const int Ukuran100Persen = -1;
        private const int UkuranLayarAsli = -2;

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr cara);

        [Theory]
        [InlineData(Ukuran100Persen)]
        [InlineData(UkuranLayarAsli)]
        public void JendelaPengaturan_IsinyaTidakSalingMenutupi(int ukuran)
        {
            Assert.Equal("", YangBertumpuk(ukuran, () =>
                new PengaturanForm(new Pengaturan(), new MulaiOtomatis("Software", "uji"))
            ));
        }

        [Theory]
        [InlineData(Ukuran100Persen)]
        [InlineData(UkuranLayarAsli)]
        public void JendelaPilihKota_IsinyaTidakSalingMenutupi(int ukuran)
        {
            Assert.Equal("", YangBertumpuk(ukuran, () => new PilihKotaForm(DaftarKota.Dari("2622"))));
        }

        // Program uji biasanya memakai ukuran 100%, jadi ukurannya diatur sendiri di utas baru
        private static string YangBertumpuk(int ukuran, Func<Form> buat)
        {
            List<string> hasil = new List<string>();
            Thread utas = new Thread(() =>
            {
                SetThreadDpiAwarenessContext(new IntPtr(ukuran));

                using (Form jendela = buat())
                {
                    Control[] isi = jendela.Controls.Cast<Control>().ToArray();

                    for (int i = 0; i < isi.Length; i++)
                    {
                        hasil.AddRange(isi.Skip(i + 1)
                            .Where(lain => lain.Bounds.IntersectsWith(isi[i].Bounds))
                            .Select(lain => Nama(isi[i]) + " menutupi " + Nama(lain)));
                    }
                }
            });

            utas.SetApartmentState(ApartmentState.STA);
            utas.Start();
            utas.Join();

            return string.Join(Environment.NewLine, hasil);
        }

        private static string Nama(Control kontrol)
        {
            return kontrol.GetType().Name + " '" + kontrol.Text + "' " + kontrol.Bounds;
        }
    }
}
