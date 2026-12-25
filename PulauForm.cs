using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class PulauForm : Form
    {
        private const float LamaGerak = 400;

        private readonly Timer pewaktu = new Timer { Interval = 15 };
        private readonly Stopwatch jam = new Stopwatch();
        private IsiPulau isi;
        private Bitmap gambarIsi;
        private SizeF ukuranAwal;
        private SizeF ukuran;
        private float skala;

        public event EventHandler<Tombol> TombolDiklik;

        public PulauForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            pewaktu.Tick += SaatBergerak;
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
            skala = JendelaHalus.Skala(this);
            gambarIsi?.Dispose();
            gambarIsi = PelukisPulau.Isi(isi, skala);

            if (gantiBentuk && JendelaHalus.AnimasiMenyala())
            {
                ukuranAwal = ukuran;
                jam.Restart();
                pewaktu.Start();
            }

            GambarBingkai();
        }

        private void SaatBergerak(object sender, EventArgs e)
        {
            GambarBingkai();
        }

        private void GambarBingkai()
        {
            float lewat = pewaktu.Enabled ? jam.ElapsedMilliseconds : LamaGerak;

            if (lewat >= LamaGerak)
            {
                pewaktu.Stop();
                lewat = LamaGerak;
            }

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
            if (pewaktu.Enabled)
            {
                return Tombol.Tidak;
            }

            return Tata.TombolDi(isi.Bentuk, new PointF(e.X / skala, e.Y / skala));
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
                pewaktu.Dispose();
                gambarIsi?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
