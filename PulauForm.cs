using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
            BackColor = Color.Black;
            Size = new Size(286, 38);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            TaruhDiTengahAtas();
            BulatkanSudut();
        }

        private void TaruhDiTengahAtas()
        {
            Rectangle layar = Screen.PrimaryScreen.WorkingArea;
            Left = layar.Left + (layar.Width - Width) / 2;
            Top = layar.Top + 12;
        }

        private void BulatkanSudut()
        {
            int d = Height;

            using (GraphicsPath jalur = new GraphicsPath())
            {
                jalur.AddArc(0, 0, d, d, 90, 180);
                jalur.AddArc(Width - d, 0, d, d, 270, 180);
                jalur.CloseFigure();
                Region = new Region(jalur);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Rectangle area = new Rectangle(18, 0, Width - 36, Height);

            using (Font tebal = new Font("Segoe UI Semibold", 10f))
            using (Font biasa = new Font("Segoe UI", 10f))
            {
                TextRenderer.DrawText(e.Graphics, "Maghrib", tebal, area, Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(e.Graphics, "1 jam 20 menit lagi", biasa, area, Color.Silver,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Close();
        }
    }
}