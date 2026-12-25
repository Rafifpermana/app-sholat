using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace PengingatSholat
{
    public class Aplikasi : ApplicationContext
    {
        private const string Kota = "Jakarta";
        private const string IdKota = "1301";
        private const double Lintang = -6.2;
        private const double Bujur = 106.8167;
        private const int Volume = 80;
        private static readonly TimeSpan Zona = TimeSpan.FromHours(7);

        private readonly SumberKemenag sumber = new SumberKemenag();
        private readonly Riwayat riwayat = new Riwayat();
        private readonly PulauForm pulau = new PulauForm();
        private readonly IkonTray tray = new IkonTray();
        private readonly PemutarAdzan pemutar = new PemutarAdzan();
        private readonly Timer timer = new Timer();
        private readonly Timer jedaJaringan = new Timer { Interval = 2000 };
        private readonly Timer jedaTutup = new Timer { Interval = 10000 };
        private readonly SynchronizationContext layar;

        private List<JadwalHari> jadwal = new List<JadwalHari>();
        private DateTimeOffset terakhirMuat = DateTimeOffset.MinValue;
        private bool sedangMuat;
        private Bentuk bentuk = Bentuk.Kecil;
        private WaktuSholat sorotan;
        private DateTimeOffset sudahSampai;

        public Aplikasi()
        {
            tray.KeluarDiklik += SaatKeluar;
            tray.Diklik += SaatTrayDiklik;
            tray.TesAdzanDiklik += SaatTesAdzan;
            pulau.TombolDiklik += SaatTombolDiklik;
            pemutar.Selesai += SaatSuaraSelesai;
            timer.Tick += SaatPerluCek;
            jedaTutup.Tick += SaatJedaTutup;
            jedaJaringan.Tick += SaatJaringanSiap;

            layar = SynchronizationContext.Current;
            NetworkChange.NetworkAddressChanged += SaatJaringanBerubah;
            SystemEvents.PowerModeChanged += SaatPerluCek;
            SystemEvents.SessionSwitch += SaatPerluCek;
            SystemEvents.TimeChanged += SaatPerluCek;

            sudahSampai = riwayat.Baca() ?? AturanAdzan.Awal(DateTimeOffset.Now);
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

            IkutiAturan(sekarang, lengkap);

            pulau.Ganti(
                new IsiPulau
                {
                    Bentuk = bentuk,
                    Berikutnya = berikutnya,
                    Sorotan = sorotan,
                    Sekarang = sekarang,
                    Kota = Kota,
                }
            );
            tray.Atur(berikutnya.Sholat, Penentu.TeksTray(berikutnya, sekarang));

            TimeSpan jeda =
                bentuk == Bentuk.Segera
                    ? Penentu.JedaHitungMundur(sorotan.Waktu - sekarang)
                    : Penentu.JedaKeMenitBerikutnya(sekarang);
            timer.Interval = (int)jeda.TotalMilliseconds + 50;
            timer.Start();
        }

        private void IkutiAturan(DateTimeOffset sekarang, List<JadwalHari> lengkap)
        {
            sudahSampai = AturanAdzan.Benarkan(sudahSampai, sekarang);
            Keputusan baru = AturanAdzan.Putuskan(sekarang, sudahSampai, lengkap);

            if (baru.Bentuk == Bentuk.Adzan || baru.Bentuk == Bentuk.Terlewat)
            {
                sudahSampai = baru.Sholat.Waktu;
                riwayat.Simpan(sudahSampai);
                Catatan.Tulis(
                    baru.Bentuk
                        + ": "
                        + baru.Sholat.Sholat
                        + " "
                        + baru.Sholat.Waktu.ToString("HH.mm")
                );
            }

            if (!AturanAdzan.Bertahan(bentuk, sorotan, baru, sekarang))
            {
                AturBentuk(baru.Bentuk, baru.Sholat);
            }

            if (baru.Bunyi == Bunyi.Adzan)
            {
                pemutar.Putar(baru.Sholat.Sholat, Volume);
            }
            else if (baru.Bunyi == Bunyi.Pendek)
            {
                pemutar.BunyiPendek();
            }
        }

        private void AturBentuk(Bentuk baru, WaktuSholat sholat)
        {
            bentuk = baru;
            sorotan = sholat;
            jedaTutup.Stop();

            if (baru != Bentuk.Adzan)
            {
                pemutar.Hentikan();
            }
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
            AturBentuk(baru, sorotan);
            Perbarui();
        }

        private void SaatTesAdzan(object sender, EventArgs e)
        {
            AturBentuk(
                Bentuk.Adzan,
                new WaktuSholat { Sholat = Sholat.Maghrib, Waktu = DateTimeOffset.Now }
            );
            pemutar.Putar(Sholat.Maghrib, Volume);
            Perbarui();
        }

        private void SaatSuaraSelesai(object sender, EventArgs e)
        {
            jedaTutup.Start();
        }

        private void SaatJedaTutup(object sender, EventArgs e)
        {
            Pindah(Bentuk.Kecil);
        }

        private void SaatTombolDiklik(object sender, Tombol tombol)
        {
            Pindah(tombol == Tombol.Buka ? Bentuk.Jadwal : Bentuk.Kecil);
        }

        private void SaatTrayDiklik(object sender, EventArgs e)
        {
            bool sedangBesar = bentuk == Bentuk.Jadwal || bentuk == Bentuk.Adzan;
            Pindah(sedangBesar ? Bentuk.Kecil : Bentuk.Jadwal);
        }

        private void SaatPerluCek(object sender, EventArgs e)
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
                SystemEvents.PowerModeChanged -= SaatPerluCek;
                SystemEvents.SessionSwitch -= SaatPerluCek;
                SystemEvents.TimeChanged -= SaatPerluCek;
                jedaJaringan.Dispose();
                jedaTutup.Dispose();
                pemutar.Dispose();
                timer.Dispose();
                tray.Dispose();
                pulau.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
