using System;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class Aplikasi : ApplicationContext
    {
        private readonly PulauForm pulau = new PulauForm();
        private readonly IkonTray tray = new IkonTray();
        private readonly Timer timer = new Timer();

        public Aplikasi()
        {
            tray.KeluarDiklik += SaatKeluar;
            timer.Tick += SaatMenitBerganti;

            Perbarui();
            pulau.Show();
        }

        private void Perbarui()
        {
            DateTimeOffset sekarang = DateTimeOffset.Now;
            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, JadwalContoh.Ambil(sekarang));

            pulau.TampilkanKecil(berikutnya.Sholat, Penentu.TeksSisa(berikutnya.Waktu - sekarang));
            tray.Atur(berikutnya.Sholat, Penentu.TeksTray(berikutnya, sekarang));

            timer.Interval = (int)Penentu.JedaKeMenitBerikutnya(sekarang).TotalMilliseconds + 50;
            timer.Start();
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