using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class IkonTray : IDisposable
    {
        private readonly NotifyIcon ikon = new NotifyIcon();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private Sholat? terpasang;

        public event EventHandler KeluarDiklik;
        public event EventHandler Diklik;
        public event EventHandler TesAdzanDiklik;
        public event EventHandler TesTerlewatDiklik;

        public IkonTray()
        {
            menu.Items.Add("Tes adzan", null, (s, e) =>
                TesAdzanDiklik?.Invoke(this, EventArgs.Empty)
            );
            menu.Items.Add("Tes terlewat", null, (s, e) =>
                TesTerlewatDiklik?.Invoke(this, EventArgs.Empty)
            );
            menu.Items.Add("Keluar", null, SaatKeluarDiklik);
            ikon.ContextMenuStrip = menu;
            ikon.MouseClick += SaatIkonDiklik;
        }

        public void Atur(Sholat sholat, string teks)
        {
            if (terpasang != sholat)
            {
                GantiGambar(sholat);
                terpasang = sholat;
            }

            ikon.Text = teks.Length > 63 ? teks.Substring(0, 63) : teks;
            ikon.Visible = true;
        }

        public void Dispose()
        {
            ikon.Visible = false;
            ikon.Icon?.Dispose();
            ikon.Dispose();
            menu.Dispose();
        }

        private void SaatIkonDiklik(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Diklik?.Invoke(this, EventArgs.Empty);
            }
        }

        private void SaatKeluarDiklik(object sender, EventArgs e)
        {
            KeluarDiklik?.Invoke(this, EventArgs.Empty);
        }

        private void GantiGambar(Sholat sholat)
        {
            Icon lama = ikon.Icon;

            using (
                Bitmap gambar = PelukisPulau.UntukTray(
                    sholat,
                    SystemInformation.SmallIconSize.Width
                )
            )
            {
                IntPtr pegangan = gambar.GetHicon();

                using (Icon sementara = Icon.FromHandle(pegangan))
                {
                    ikon.Icon = (Icon)sementara.Clone();
                }

                DestroyIcon(pegangan);
            }

            lama?.Dispose();
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr ikon);
    }
}
