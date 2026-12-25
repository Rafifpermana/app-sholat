using System;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace PengingatSholat
{
    public class Aplikasi : ApplicationContext
    {
        private readonly string berkasPengaturan = Path.Combine(Catatan.Folder, "pengaturan.txt");
        private readonly Pengaturan pengaturan;
        private readonly SumberKemenag sumber = new SumberKemenag();
        private readonly Riwayat riwayat = new Riwayat();
        private readonly PulauForm pulau = new PulauForm();
        private readonly IkonTray tray = new IkonTray();
        private readonly PemutarAdzan pemutar = new PemutarAdzan();
        private readonly PencariLokasi lokasi;
        private readonly Timer timer = new Timer();
        private readonly Timer jedaJaringan = new Timer { Interval = 2000 };
        private readonly Timer jedaTutup = new Timer();
        private readonly SynchronizationContext layar;

        private List<JadwalHari> jadwal = new List<JadwalHari>();
        private DateTimeOffset terakhirMuat = DateTimeOffset.MinValue;
        private bool sedangMuat;
        private Kota kotaJadwal;
        private bool sudahDiminta;
        private PengaturanForm jendela;
        private Bentuk bentuk;
        private WaktuSholat sorotan;
        private DateTimeOffset sudahSampai;

        private Kota Kota
        {
            get { return pengaturan.Kota; }
        }

        private TimeSpan Zona
        {
            get { return Kota.Zona; }
        }

        public Aplikasi()
        {
            pengaturan = Pengaturan.Muat(berkasPengaturan);
            bentuk = pengaturan.JadwalSaatMulai ? Bentuk.Jadwal : Bentuk.Kecil;

            lokasi = new PencariLokasi(pengaturan);
            lokasi.Ditemukan += SaatKotaDitemukan;
            lokasi.Gagal += SaatLokasiGagal;
            tray.Diklik += SaatTrayDiklik;
            tray.Dipilih += SaatMenuDipilih;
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
            GantiJadwalKalauPindahKota();
            lokasi.Periksa(sekarang);

            if (!sedangMuat && Penentu.PerluMuat(sekarang, terakhirMuat, jadwal))
            {
                MuatJadwal(sekarang);
            }

            DateTime hariIni = sekarang.ToOffset(Zona).Date;
            List<JadwalHari> lengkap = pengaturan.Terapkan(
                HitungLokal.Lengkapi(jadwal, hariIni, Kota.Lintang, Kota.Bujur, Zona)
            );
            WaktuSholat berikutnya = Penentu.Berikutnya(sekarang, lengkap);

            bool senyap = pengaturan.SedangSenyap(sekarang);

            IkutiAturan(sekarang, lengkap);

            pulau.Ganti(
                new IsiPulau
                {
                    Bentuk = bentuk,
                    Berikutnya = berikutnya,
                    Sorotan = sorotan,
                    Sekarang = sekarang,
                    Kota = Kota.NamaPendek,
                    Berbunyi = pemutar.Berbunyi,
                    SelaluTampil = pengaturan.SelaluTampil,
                    SenyapSampai = senyap ? pengaturan.SenyapSampai : null,
                }
            );
            tray.Atur(
                berikutnya.Sholat,
                Penentu.TeksTray(berikutnya, sekarang) + (senyap ? " (senyap)" : "")
            );
            tray.AturMenu(senyap, pengaturan.SelaluTampil);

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
            Keputusan baru = AturanAdzan.Putuskan(sekarang, sudahSampai, lengkap, pengaturan);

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
                pemutar.Putar(baru.Sholat.Sholat, pengaturan.Volume);
            }
            else if (baru.Bunyi == Bunyi.Pendek)
            {
                pemutar.BunyiPendek();
            }
            else if (baru.Bentuk == Bentuk.Adzan)
            {
                TutupSetelah(60);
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

        private void TutupSetelah(int detik)
        {
            jedaTutup.Interval = detik * 1000;
            jedaTutup.Start();
        }

        private void GantiJadwalKalauPindahKota()
        {
            if (kotaJadwal != Kota)
            {
                kotaJadwal = Kota;
                jadwal = new List<JadwalHari>();
                terakhirMuat = DateTimeOffset.MinValue;
            }
        }

        private async void MuatJadwal(DateTimeOffset sekarang)
        {
            sedangMuat = true;
            terakhirMuat = sekarang;
            Kota tujuan = Kota;
            DateTime hariIni = sekarang.ToOffset(tujuan.Zona).Date;
            List<JadwalHari> baru = await sumber.AmbilAsync(tujuan.Id, tujuan.Zona, hariIni);
            sedangMuat = false;

            if (tujuan != Kota)
            {
                Perbarui();
            }
            else if (baru.Count > 0)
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

        private void TesAdzan()
        {
            AturBentuk(
                Bentuk.Adzan,
                new WaktuSholat
                {
                    Sholat = Sholat.Maghrib,
                    Waktu = DateTimeOffset.Now.ToOffset(Zona),
                }
            );
            pemutar.Putar(Sholat.Maghrib, pengaturan.Volume);
            Perbarui();
        }

        private void Senyapkan(DateTimeOffset? sampai)
        {
            pengaturan.SenyapSampai = sampai;
            pengaturan.Simpan(berkasPengaturan);
            pemutar.Senyapkan(sampai != null);
            Perbarui();
        }

        private void SaatMenuDipilih(object sender, Perintah perintah)
        {
            DateTimeOffset sekarang = DateTimeOffset.Now.ToOffset(Zona);

            switch (perintah)
            {
                case Perintah.BukaJadwal:
                    Pindah(Bentuk.Jadwal);
                    break;
                case Perintah.TesAdzan:
                    TesAdzan();
                    break;
                case Perintah.SenyapSatuJam:
                    Senyapkan(sekarang.AddHours(1));
                    break;
                case Perintah.SenyapDuaJam:
                    Senyapkan(sekarang.AddHours(2));
                    break;
                case Perintah.SenyapSampaiBesok:
                    Senyapkan(new DateTimeOffset(sekarang.Date.AddDays(1), Zona));
                    break;
                case Perintah.BatalSenyap:
                    Senyapkan(null);
                    break;
                case Perintah.SelaluTampil:
                    pengaturan.SelaluTampil = !pengaturan.SelaluTampil;
                    jendela?.Segarkan();
                    pengaturan.Simpan(berkasPengaturan);
                    Perbarui();
                    break;
                case Perintah.BukaPengaturan:
                    BukaPengaturan();
                    break;
                case Perintah.Keluar:
                    ExitThread();
                    break;
            }
        }

        private void BukaPengaturan()
        {
            if (jendela == null)
            {
                jendela = new PengaturanForm(pengaturan, new MulaiOtomatis());
                jendela.Berubah += SaatPengaturanBerubah;
                jendela.TesDiklik += (s, e) => TesAdzan();
                jendela.FormClosed += (s, e) => jendela = null;
                jendela.Show();
            }

            jendela.WindowState = FormWindowState.Normal;
            jendela.Activate();
        }

        private void SaatPengaturanBerubah(object sender, EventArgs e)
        {
            pengaturan.Simpan(berkasPengaturan);
            pemutar.AturVolume(pengaturan.Volume);
            Perbarui();
        }

        private void SaatSuaraSelesai(object sender, EventArgs e)
        {
            TutupSetelah(10);
            Perbarui();
        }

        private void SaatJedaTutup(object sender, EventArgs e)
        {
            Pindah(Bentuk.Kecil);
        }

        private void SaatTombolDiklik(object sender, Tombol tombol)
        {
            Pindah(tombol == Tombol.Buka ? Bentuk.Jadwal : Bentuk.Kecil);

            if (tombol == Tombol.Pengaturan)
            {
                BukaPengaturan();
            }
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

        private void SaatKotaDitemukan(object sender, EventArgs e)
        {
            pengaturan.Simpan(berkasPengaturan);
            jendela?.Segarkan();
            Perbarui();
        }

        private void SaatLokasiGagal(object sender, EventArgs e)
        {
            if (!pengaturan.KotaSudahDiketahui && !sudahDiminta)
            {
                sudahDiminta = true;
                BukaPengaturan();
            }
        }

        private void SaatJaringanBerubah(object sender, EventArgs e)
        {
            layar.Post(_ => MulaiJedaJaringan(), null);
        }

        private void MulaiJedaJaringan()
        {
            jedaJaringan.Stop();
            lokasi.Ulangi();
            jedaJaringan.Start();
        }

        private void SaatJaringanSiap(object sender, EventArgs e)
        {
            jedaJaringan.Stop();
            terakhirMuat = DateTimeOffset.MinValue;
            Perbarui();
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
                lokasi.Dispose();
                jendela?.Dispose();
                pemutar.Dispose();
                timer.Dispose();
                tray.Dispose();
                pulau.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
