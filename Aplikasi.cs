using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace PengingatSholat
{
    public class Aplikasi : ApplicationContext
    {
        private const string Kota = "Jakarta";
        private const string IdKota = "1301";
        private const double Lintang = -6.2;
        private const double Bujur = 106.8167;
        private static readonly TimeSpan Zona = TimeSpan.FromHours(7);

        private readonly SumberKemenag sumber = new SumberKemenag();
        private readonly PulauForm pulau = new PulauForm();
        private readonly IkonTray tray = new IkonTray();
        private readonly Timer timer = new Timer();
        private readonly Timer jedaJaringan = new Timer { Interval = 2000 };
        private readonly SynchronizationContext layar;

        private List<JadwalHari> jadwal = new List<JadwalHari>();
        private DateTimeOffset terakhirMuat = DateTimeOffset.MinValue;
        private bool sedangMuat;
        private Bentuk bentuk = Bentuk.Kecil;

        public Aplikasi()
        {
            tray.KeluarDiklik += SaatKeluar;
            tray.Diklik += SaatTrayDiklik;
            pulau.TombolDiklik += SaatTombolDiklik;
            timer.Tick += SaatMenitBerganti;
            jedaJaringan.Tick += SaatJaringanSiap;

            layar = SynchronizationContext.Current;
            NetworkChange.NetworkAddressChanged += SaatJaringanBerubah;

            Perbarui();
        }

        private void Perbarui()
        {
            DateTimeOffset sekarang = DateTimeOffset.Now;

            if (!sedangMuat && Penentu.PerluMuat(sekarang, terakhirMuat, jadwal))
            {
                MuatJadwal(sekarang);
            }

            DateTime hariIni = sekarang.ToOffset(Zona).Date;
            List<JadwalHari> lengkap = HitungLokal.Lengkapi(jadwal, hariIni, Lintang, Bujur, Zona);
            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, lengkap);

            pulau.Ganti(
                new IsiPulau
                {
                    Bentuk = bentuk,
                    Berikutnya = berikutnya,
                    Sekarang = sekarang,
                    Kota = Kota,
                }
            );
            pulau.Show();
            tray.Atur(berikutnya.Sholat, Penentu.TeksTray(berikutnya, sekarang));

            timer.Interval = (int)Penentu.JedaKeMenitBerikutnya(sekarang).TotalMilliseconds + 50;
            timer.Start();
        }

        private async void MuatJadwal(DateTimeOffset sekarang)
        {
            sedangMuat = true;
            terakhirMuat = sekarang;
            DateTime hariIni = sekarang.ToOffset(Zona).Date;
            List<JadwalHari> baru = await sumber.AmbilAsync(IdKota, Zona, hariIni);
            sedangMuat = false;

            if (baru.Count > 0)
            {
                jadwal = baru;
                Perbarui();
            }
        }

        private void Pindah(Bentuk baru)
        {
            bentuk = baru;
            Perbarui();
        }

        private void SaatTombolDiklik(object sender, Tombol tombol)
        {
            Pindah(tombol == Tombol.Buka ? Bentuk.Jadwal : Bentuk.Kecil);
        }

        private void SaatTrayDiklik(object sender, EventArgs e)
        {
            Pindah(bentuk == Bentuk.Jadwal ? Bentuk.Kecil : Bentuk.Jadwal);
        }

        private void SaatMenitBerganti(object sender, EventArgs e)
        {
            Perbarui();
        }

        private void SaatJaringanBerubah(object sender, EventArgs e)
        {
            layar.Post(_ => MulaiJedaJaringan(), null);
        }

        private void MulaiJedaJaringan()
        {
            jedaJaringan.Stop();
            jedaJaringan.Start();
        }

        private void SaatJaringanSiap(object sender, EventArgs e)
        {
            jedaJaringan.Stop();
            terakhirMuat = DateTimeOffset.MinValue;
            Perbarui();
        }

        private void SaatKeluar(object sender, EventArgs e)
        {
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                NetworkChange.NetworkAddressChanged -= SaatJaringanBerubah;
                jedaJaringan.Dispose();
                timer.Dispose();
                tray.Dispose();
                pulau.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
