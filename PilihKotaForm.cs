using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class PilihKotaForm : Form
    {
        private readonly Label petunjuk = new Label();
        private readonly TextBox kotakCari = new TextBox { AccessibleName = "Cari kota" };
        private readonly ListBox daftar = new ListBox
        {
            AccessibleName = "Daftar kota",
            DisplayMember = "Nama",
            IntegralHeight = false,
            Dock = DockStyle.Fill,
        };
        private readonly Panel wadah = new Panel();
        private readonly Button pilih = new Button
        {
            Text = "Pilih",
            DialogResult = DialogResult.OK,
        };
        private readonly Button batal = new Button
        {
            Text = "Batal",
            DialogResult = DialogResult.Cancel,
        };

        public Kota Terpilih
        {
            get { return daftar.SelectedItem as Kota; }
        }

        public PilihKotaForm(Kota sekarang)
        {
            SuspendLayout();
            ClientSize = new Size(380, 460);
            Text = "Pilih kota";
            Font = new Font("Segoe UI", 10.5f);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            petunjuk.SetBounds(20, 14, 340, 24);
            kotakCari.SetBounds(20, 42, 340, 28);
            wadah.SetBounds(20, 80, 340, 316);
            wadah.Controls.Add(daftar);
            pilih.SetBounds(164, 408, 94, 36);
            batal.SetBounds(266, 408, 94, 36);
            Controls.AddRange(new Control[] { petunjuk, kotakCari, wadah, pilih, batal });

            AcceptButton = pilih;
            CancelButton = batal;
            kotakCari.TextChanged += (s, e) => Saring(kotakCari.Text);
            daftar.DoubleClick += (s, e) => pilih.PerformClick();
            // Dipasang paling akhir, supaya tiap isi hanya dibesarkan satu kali
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout();

            Saring("");
            daftar.SelectedItem = sekarang;
        }

        public void Saring(string teks)
        {
            daftar.BeginUpdate();
            daftar.Items.Clear();
            daftar.Items.AddRange(DaftarKota.Cari(teks).ToArray<object>());
            daftar.EndUpdate();

            bool ada = daftar.Items.Count > 0;
            daftar.SelectedIndex = ada ? 0 : -1;
            pilih.Enabled = ada;
            petunjuk.Text = ada
                ? "Ketik nama kota atau kabupaten"
                : "Tidak ditemukan, coba nama lain";
        }
    }
}
