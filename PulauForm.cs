using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PengingatSholat
{
    public class PulauForm : Form
    {
        private const float LamaGerak = 400;
        private const int PesanSkalaBerubah = 0x02E0;

        private readonly Timer pewaktu = new Timer();
        private readonly Timer pengawas = new Timer { Interval = 2000 };
        private readonly Stopwatch jam = new Stopwatch();
        private IsiPulau isi;
        private Bitmap gambarIsi;
        private SizeF ukuranAwal;
        private SizeF ukuran;
        private float skala;
        private bool bergerak;

        public event EventHandler<Tombol> TombolDiklik;

        public PulauForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            pewaktu.Tick += SaatBergerak;
            pengawas.Tick += SaatDiawasi;
            SystemEvents.DisplaySettingsChanged += SaatLayarBerubah;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= JendelaHalus.Gaya;
                return p;
            }
        }

        public void Ganti(IsiPulau baru)
        {
            bool gantiBentuk = isi != null && isi.Bentuk != baru.Bentuk;
            isi = baru;

            if (gantiBentuk)
            {
                ukuranAwal = ukuran;
                jam.Restart();
                bergerak = JendelaHalus.AnimasiMenyala();
            }

            GambarIsi();
            GambarBingkai();
            AturTampil(LayarPenuh.Ada());
            pengawas.Start();
        }

        private void GambarIsi()
        {
            skala = JendelaHalus.Skala(this);
            isi.Detik = jam.ElapsedMilliseconds / 1000f;
            gambarIsi?.Dispose();
            gambarIsi = PelukisPulau.Isi(isi, skala);
        }

        private void GambarBingkai()
        {
            float lewat = bergerak ? Math.Min(jam.ElapsedMilliseconds, LamaGerak) : LamaGerak;
            bergerak = lewat < LamaGerak;

            SizeF tujuan = Tata.Ukuran(isi.Bentuk);
            float bagian = Gerak.Lembut(lewat / LamaGerak);
            float kepekatan = Math.Min(1, Math.Max(0, (lewat - 80) / 280));

            ukuran = new SizeF(
                Gerak.Antara(ukuranAwal.Width, tujuan.Width, bagian),
                Gerak.Antara(ukuranAwal.Height, tujuan.Height, bagian)
            );

            using (Bitmap gambar = PelukisPulau.Bingkai(gambarIsi, ukuran, kepekatan, skala))
            {
                JendelaHalus.Tampilkan(this, gambar, TengahAtas(gambar.Size));
            }

            AturPewaktu();
        }

        private void AturPewaktu()
        {
            bool gelombang =
                isi.Bentuk == Bentuk.Adzan && isi.Berbunyi && JendelaHalus.AnimasiMenyala();

            pewaktu.Interval = bergerak ? 15 : 60;
            pewaktu.Enabled = bergerak || gelombang;
        }

        private void AturTampil(bool layarPenuh)
        {
            Visible = Tata.Tampil(isi.Bentuk, layarPenuh || !isi.SelaluTampil);
        }

        private Point TengahAtas(Size besar)
        {
            Rectangle layar = Screen.PrimaryScreen.WorkingArea;

            return new Point(
                layar.Left + (layar.Width - besar.Width) / 2,
                layar.Top + (int)(12 * skala)
            );
        }

        private Tombol TombolDi(MouseEventArgs e)
        {
            if (bergerak)
            {
                return Tombol.Tidak;
            }

            return Tata.TombolDi(isi.Bentuk, new PointF(e.X / skala, e.Y / skala));
        }

        private void SaatBergerak(object sender, EventArgs e)
        {
            if (isi.Bentuk == Bentuk.Adzan)
            {
                GambarIsi();
            }

            GambarBingkai();
        }

        private void SaatDiawasi(object sender, EventArgs e)
        {
            AturTampil(LayarPenuh.Ada());
        }

        private void SaatLayarBerubah(object sender, EventArgs e)
        {
            if (isi != null)
            {
                Ganti(isi);
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == PesanSkalaBerubah)
            {
                SaatLayarBerubah(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = TombolDi(e) == Tombol.Tidak ? Cursors.Default : Cursors.Hand;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Tombol tombol = TombolDi(e);

            if (e.Button == MouseButtons.Left && tombol != Tombol.Tidak)
            {
                TombolDiklik?.Invoke(this, tombol);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= SaatLayarBerubah;
                pewaktu.Dispose();
                pengawas.Dispose();
                gambarIsi?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
