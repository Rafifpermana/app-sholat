using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class Aplikasi : ApplicationContext
    {
        private const string IdKota = "1301"; // Kota Jakarta
        private static readonly TimeSpan Zona = TimeSpan.FromHours(7);

        private readonly SumberKemenag sumber = new SumberKemenag();
        private readonly PulauForm pulau = new PulauForm();
        private readonly IkonTray tray = new IkonTray();
        private readonly Timer timer = new Timer();

        private List<JadwalHari> jadwal = new List<JadwalHari>();
        private DateTimeOffset terakhirMuat = DateTimeOffset.MinValue;

        public Aplikasi()
        {
            tray.KeluarDiklik += SaatKeluar;
            timer.Tick += SaatMenitBerganti;

            Perbarui();
        }

        private void Perbarui()
        {
            DateTimeOffset sekarang = DateTimeOffset.Now;

            if (Penentu.PerluMuat(sekarang, terakhirMuat, jadwal))
            {
                MuatJadwal(sekarang);
            }

            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, jadwal);

            if (berikutnya == null)
            {
                pulau.Hide();
                tray.Atur(Sholat.Subuh, "Menunggu jadwal dari internet");
            }
            else
            {
                pulau.TampilkanKecil(berikutnya.Sholat, Penentu.TeksSisa(berikutnya.Waktu - sekarang));
                pulau.Show();
                tray.Atur(berikutnya.Sholat, Penentu.TeksTray(berikutnya, sekarang));
            }

            timer.Interval = (int)Penentu.JedaKeMenitBerikutnya(sekarang).TotalMilliseconds + 50;
            timer.Start();
        }

        private async void MuatJadwal(DateTimeOffset sekarang)
        {
            terakhirMuat = sekarang;
            DateTime hariIni = sekarang.ToOffset(Zona).Date;
            List<JadwalHari> baru = await sumber.AmbilAsync(IdKota, Zona, hariIni);

            if (baru.Count > 0)
            {
                jadwal = baru;
                Perbarui();
            }
        }

        private void SaatMenitBerganti(object sender, EventArgs e)
        {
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
                timer.Dispose();
                tray.Dispose();
                pulau.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}