using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PengingatSholat
{
    public enum Perintah
    {
        BukaJadwal,
        TesAdzan,
        SenyapSatuJam,
        SenyapDuaJam,
        SenyapSampaiBesok,
        BatalSenyap,
        SelaluTampil,
        BukaPengaturan,
        Keluar,
    }

    public class IkonTray : IDisposable
    {
        private readonly NotifyIcon ikon = new NotifyIcon();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem senyapkan = new ToolStripMenuItem("Senyapkan");
        private readonly ToolStripItem batalSenyap;
        private readonly ToolStripMenuItem selaluTampil;
        private Sholat? terpasang;

        public event EventHandler Diklik;
        public event EventHandler<Perintah> Dipilih;

        public IkonTray()
        {
            Tambah(menu.Items, "Jadwal hari ini", Perintah.BukaJadwal);
            Tambah(menu.Items, "Tes adzan", Perintah.TesAdzan);

            menu.Items.Add(senyapkan);
            Tambah(senyapkan.DropDownItems, "1 jam", Perintah.SenyapSatuJam);
            Tambah(senyapkan.DropDownItems, "2 jam", Perintah.SenyapDuaJam);
            Tambah(senyapkan.DropDownItems, "Sampai besok", Perintah.SenyapSampaiBesok);
            batalSenyap = Tambah(menu.Items, "Bunyikan lagi", Perintah.BatalSenyap);

            selaluTampil = Tambah(menu.Items, "Selalu tampil di layar", Perintah.SelaluTampil);
            Tambah(menu.Items, "Pengaturan", Perintah.BukaPengaturan);
            menu.Items.Add(new ToolStripSeparator());
            Tambah(menu.Items, "Keluar", Perintah.Keluar);

            ikon.ContextMenuStrip = menu;
            ikon.MouseClick += SaatIkonDiklik;
        }

        public void AturMenu(bool sedangSenyap, bool tampil)
        {
            senyapkan.Checked = sedangSenyap;
            batalSenyap.Visible = sedangSenyap;
            selaluTampil.Checked = tampil;
        }

        private ToolStripMenuItem Tambah(
            ToolStripItemCollection tempat,
            string teks,
            Perintah perintah
        )
        {
            ToolStripMenuItem item = new ToolStripMenuItem(teks);
            item.Click += (s, e) => Dipilih?.Invoke(this, perintah);
            tempat.Add(item);

            return item;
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
