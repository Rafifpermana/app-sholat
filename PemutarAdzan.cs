using System;
using System.IO;
using System.Media;
using System.Windows.Forms;
using NAudio.Wave;

namespace PengingatSholat
{
    public class PemutarAdzan : IDisposable
    {
        private const int BatasDiam = 30;

        private readonly Timer pengawas = new Timer { Interval = 1000 };
        private SumberSuara sumber;
        private WaveOutEvent keluaran;
        private TimeSpan posisiTadi;
        private int detikDiam;

        public event EventHandler Selesai;

        public bool Berbunyi
        {
            get { return sumber != null && !sumber.Senyap; }
        }

        public PemutarAdzan()
        {
            pengawas.Tick += SaatDiawasi;
        }

        public static string Berkas(Sholat sholat)
        {
            string nama = sholat == Sholat.Subuh ? "subuh.mp3" : "azan_biasa.mp3";

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Suara", nama);
        }

        public void Putar(Sholat sholat, int volume)
        {
            Hentikan();

            try
            {
                sumber = new SumberSuara(Berkas(sholat), volume);
            }
            catch (Exception e)
            {
                Menyerah("Suara adzan gagal dibuka: " + e.Message);
                return;
            }

            posisiTadi = TimeSpan.Zero;
            detikDiam = 0;
            Sambung();
            pengawas.Start();
        }

        public void Senyapkan(bool senyap)
        {
            if (sumber != null)
            {
                sumber.Senyap = senyap;
            }
        }

        public void AturVolume(int volume)
        {
            sumber?.AturVolume(volume);
        }

        public void BunyiPendek()
        {
            SystemSounds.Exclamation.Play();
        }

        public void Hentikan()
        {
            pengawas.Stop();
            Lepas();
            sumber?.Dispose();
            sumber = null;
        }

        public void Dispose()
        {
            Hentikan();
            pengawas.Dispose();
        }

        private void Sambung()
        {
            Lepas();

            try
            {
                keluaran = new WaveOutEvent();
                keluaran.PlaybackStopped += SaatBerhenti;
                keluaran.Init(sumber, true);
                keluaran.Play();
            }
            catch (Exception e)
            {
                Catatan.Tulis("Perangkat suara belum siap: " + e.Message);
                Lepas();
            }
        }

        private void Lepas()
        {
            WaveOutEvent lama = keluaran;
            keluaran = null;
            lama?.Dispose();
        }

        private void SaatBerhenti(object sender, StoppedEventArgs e)
        {
            if (sender != keluaran)
            {
                return;
            }

            if (e.Exception == null)
            {
                Akhiri();
                return;
            }

            Catatan.Tulis("Perangkat suara terputus: " + e.Exception.Message);
            Lepas();
        }

        private void SaatDiawasi(object sender, EventArgs e)
        {
            TimeSpan posisi = sumber.Posisi;
            detikDiam = posisi == posisiTadi ? detikDiam + 1 : 0;
            posisiTadi = posisi;

            if (detikDiam >= BatasDiam)
            {
                Menyerah("Adzan dihentikan, tidak ada perangkat suara selama 30 detik");
            }
            else if (detikDiam > 0 && detikDiam % 3 == 0)
            {
                Sambung();
            }
        }

        private void Menyerah(string sebab)
        {
            Catatan.Tulis(sebab);
            BunyiPendek();
            Akhiri();
        }

        private void Akhiri()
        {
            Hentikan();
            Selesai?.Invoke(this, EventArgs.Empty);
        }
    }
}
