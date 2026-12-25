using System;
using System.Drawing;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class PulauForm : Form
    {
        public PulauForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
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

        // protected override void OnLoad(EventArgs e)
        // {
        //     base.OnLoad(e);
        //     TampilkanKecil(Sholat.Maghrib, "1 jam 20 menit lagi");
        // }

        public void TampilkanKecil(Sholat sholat, string sisa)
        {
            float skala = JendelaHalus.Skala(this);

            using (Bitmap gambar = PelukisPulau.Kecil(sholat, sisa, skala))
            {
                TaruhDiTengahAtas(gambar.Size, skala);
                JendelaHalus.Tampilkan(this, gambar);
            }
        }

        private void TaruhDiTengahAtas(Size ukuran, float skala)
        {
            Rectangle layar = Screen.PrimaryScreen.WorkingArea;
            int kiri = layar.Left + (layar.Width - ukuran.Width) / 2;
            int atas = layar.Top + (int)(12 * skala);
            Bounds = new Rectangle(kiri, atas, ukuran.Width, ukuran.Height);
        }

        // protected override void OnClick(EventArgs e)
        // {
        //     base.OnClick(e);
        //     Close();
        // }
    }
}