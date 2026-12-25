using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class PengaturanForm : Form
    {
        private static readonly Color Gelap = Color.FromArgb(21, 23, 26);
        private static readonly Color Abu = Color.FromArgb(86, 92, 98);
        private static readonly Color Garis = Color.FromArgb(185, 190, 194);
        private static readonly Color LatarPilihan = Color.FromArgb(236, 238, 239);

        private readonly Pengaturan pengaturan;
        private readonly MulaiOtomatis mulai;

        // Tiap isian menitipkan cara mengisi dirinya di sini, lalu Segarkan menjalankan semuanya
        private readonly List<Action> pengisi = new List<Action>();
        private bool sedangMengisi;

        public event EventHandler Berubah;
        public event EventHandler TesDiklik;

        public PengaturanForm(Pengaturan pengaturan, MulaiOtomatis mulai)
        {
            this.pengaturan = pengaturan;
            this.mulai = mulai;

            SuspendLayout();
            ClientSize = new Size(640, 624);
            Text = "Pengaturan Pengingat Sholat";
            Font = new Font("Segoe UI", 10.5f);
            BackColor = Color.White;
            ForeColor = Gelap;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Icon = Icon.ExtractAssociatedIcon(typeof(PengaturanForm).Assembly.Location);
            StartPosition = FormStartPosition.Manual;

            BagianLokasi(16);
            BagianSholat(92);
            BagianSuara(368);
            BagianTampilan(452);
            BagianBawah(564);

            // Dipasang paling akhir, supaya tiap isi hanya dibesarkan satu kali
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout();
            Segarkan();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle layar = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                layar.Left + (layar.Width - Width) / 2,
                layar.Top + (layar.Height - Height) / 2
            );
        }

        public void Segarkan()
        {
            sedangMengisi = true;

            foreach (Action isi in pengisi)
            {
                isi();
            }

            sedangMengisi = false;
        }

        private void Ubah(Action perubahan)
        {
            if (sedangMengisi)
            {
                return;
            }

            perubahan();
            Segarkan();
            Berubah?.Invoke(this, EventArgs.Empty);
        }

        private void BagianLokasi(int y)
        {
            Judul("Lokasi", y);
            Label kota = Tulisan("", 32, y + 32, 400, Gelap, ContentAlignment.MiddleLeft);
            Button ganti = TombolBiasa("Ganti kota", 498, y + 30, 110);

            Centang(
                "Ikuti lokasi laptop",
                330,
                y,
                () => pengaturan.LokasiOtomatis,
                nilai => pengaturan.LokasiOtomatis = nilai
            );
            pengisi.Add(() =>
                kota.Text = pengaturan.KotaSudahDiketahui
                    ? pengaturan.Kota.Nama
                    : "Belum diketahui, silakan pilih kota"
            );
            ganti.Click += (s, e) => GantiKota();
        }

        private void GantiKota()
        {
            using (PilihKotaForm pilihan = new PilihKotaForm(pengaturan.Kota))
            {
                if (pilihan.ShowDialog(this) == DialogResult.OK)
                {
                    Ubah(() =>
                    {
                        pengaturan.IdKota = pilihan.Terpilih.Id;
                        pengaturan.LokasiOtomatis = false;
                    });
                }
            }
        }

        private void BagianSholat(int y)
        {
            Judul("Sholat", y);
            Tulisan("Saat waktunya tiba", 150, y, 300, Abu, ContentAlignment.MiddleLeft);
            Tulisan("Koreksi menit", 470, y, 138, Abu, ContentAlignment.MiddleCenter);
            y += 38;

            foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
            {
                Pasang(new Panel { BackColor = LatarPilihan }, 32, y, 576, 1);
                Tulisan(sholat.ToString(), 32, y + 8, 110, Gelap, ContentAlignment.MiddleLeft);
                PilihanMode(sholat, y + 6);
                PilihanKoreksi(sholat, y + 6);
                y += 46;
            }
        }

        private void PilihanMode(Sholat sholat, int y)
        {
            Panel wadah = Pasang(new Panel { BackColor = LatarPilihan }, 150, y, 300, 34);
            string[] nama = { "Adzan", "Tanpa suara", "Mati" };

            foreach (ModeSholat mode in Enum.GetValues(typeof(ModeSholat)))
            {
                RadioButton tombol = new RadioButton
                {
                    Text = nama[(int)mode],
                    AccessibleName = sholat + " " + nama[(int)mode],
                    Appearance = Appearance.Button,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(3 + (int)mode * 98, 3, 98, 28),
                };

                tombol.FlatAppearance.BorderSize = 0;
                wadah.Controls.Add(tombol);
                pengisi.Add(() => TandaiPilihan(tombol, pengaturan.Mode[sholat] == mode));
                tombol.CheckedChanged += (s, e) =>
                {
                    if (tombol.Checked)
                    {
                        Ubah(() => pengaturan.Mode[sholat] = mode);
                    }
                };
            }
        }

        private static void TandaiPilihan(RadioButton tombol, bool dipilih)
        {
            tombol.Checked = dipilih;
            tombol.ForeColor = dipilih ? Color.White : Gelap;
            tombol.BackColor = dipilih ? Color.Black : LatarPilihan;
            tombol.FlatAppearance.CheckedBackColor = Color.Black;
            tombol.FlatAppearance.MouseOverBackColor = dipilih ? Color.Black : Color.White;
        }

        private void PilihanKoreksi(Sholat sholat, int y)
        {
            Label angka = Tulisan("", 508, y + 2, 62, Gelap, ContentAlignment.MiddleCenter);
            Button kurang = TombolBiasa("−", 470, y, 36);
            Button tambah = TombolBiasa("+", 572, y, 36);

            kurang.AccessibleName = "Kurangi koreksi " + sholat;
            tambah.AccessibleName = "Tambah koreksi " + sholat;
            kurang.Click += (s, e) => Ubah(() => pengaturan.UbahKoreksi(sholat, -1));
            tambah.Click += (s, e) => Ubah(() => pengaturan.UbahKoreksi(sholat, 1));
            pengisi.Add(() => angka.Text = pengaturan.Koreksi[sholat].ToString("+0;−0;0"));
        }

        private void BagianSuara(int y)
        {
            Judul("Suara", y);
            Tulisan("Volume adzan", 32, y + 38, 110, Gelap, ContentAlignment.MiddleLeft);

            TrackBar geser = new TrackBar
            {
                AccessibleName = "Volume adzan",
                AutoSize = false,
                Maximum = 100,
                LargeChange = 10,
                TickStyle = TickStyle.None,
            };
            Pasang(geser, 142, y + 44, 336, 28);
            Label persen = Tulisan("", 480, y + 38, 50, Gelap, ContentAlignment.MiddleRight);
            Button tes = TombolBiasa("Tes", 544, y + 34, 64);

            pengisi.Add(() => geser.Value = pengaturan.Volume);
            pengisi.Add(() => persen.Text = pengaturan.Volume + "%");
            geser.ValueChanged += (s, e) => Ubah(() => pengaturan.Volume = geser.Value);
            tes.Click += (s, e) => TesDiklik?.Invoke(this, EventArgs.Empty);
        }

        private void BagianTampilan(int y)
        {
            Judul("Tampilan dan mulai", y);

            Centang("Jalan saat Windows menyala", 32, y + 34, () => mulai.Aktif, mulai.Atur);
            Centang(
                "Selalu tampil di layar",
                330,
                y + 34,
                () => pengaturan.SelaluTampil,
                nilai => pengaturan.SelaluTampil = nilai
            );
            Centang(
                "Ingatkan 10 menit sebelumnya",
                32,
                y + 66,
                () => pengaturan.Ingatkan,
                nilai => pengaturan.Ingatkan = nilai
            );
            Centang(
                "Tampilkan jadwal saat mulai",
                330,
                y + 66,
                () => pengaturan.JadwalSaatMulai,
                nilai => pengaturan.JadwalSaatMulai = nilai
            );
        }

        private void BagianBawah(int y)
        {
            Tulisan(
                "Perubahan langsung tersimpan.",
                32,
                y + 8,
                300,
                Abu,
                ContentAlignment.MiddleLeft
            );

            Button selesai = TombolBiasa("Selesai", 498, y, 110);
            selesai.Height = 40;
            selesai.BackColor = Color.Black;
            selesai.ForeColor = Color.White;
            selesai.FlatAppearance.BorderSize = 0;
            selesai.Click += (s, e) => Close();
            CancelButton = selesai;
            ActiveControl = selesai;
        }

        private void Centang(string teks, int x, int y, Func<bool> baca, Action<bool> tulis)
        {
            CheckBox kotak = Pasang(
                new CheckBox { Text = teks, AccessibleName = teks },
                x,
                y,
                278,
                30
            );

            pengisi.Add(() => kotak.Checked = baca());
            kotak.CheckedChanged += (s, e) => Ubah(() => tulis(kotak.Checked));
        }

        private void Judul(string teks, int y)
        {
            Label judul = Tulisan(teks, 32, y + 2, 0, Gelap, ContentAlignment.MiddleLeft);
            judul.Font = new Font("Segoe UI Semibold", 13.5f);
            judul.AutoSize = true;
        }

        private Label Tulisan(
            string teks,
            int x,
            int y,
            int lebar,
            Color warna,
            ContentAlignment rata
        )
        {
            return Pasang(
                new Label
                {
                    Text = teks,
                    ForeColor = warna,
                    TextAlign = rata,
                },
                x,
                y,
                lebar,
                30
            );
        }

        private Button TombolBiasa(string teks, int x, int y, int lebar)
        {
            Button tombol = Pasang(
                new Button { Text = teks, FlatStyle = FlatStyle.Flat },
                x,
                y,
                lebar,
                34
            );
            tombol.FlatAppearance.BorderColor = Garis;

            return tombol;
        }

        private T Pasang<T>(T kontrol, int x, int y, int lebar, int tinggi)
            where T : Control
        {
            kontrol.SetBounds(x, y, lebar, tinggi);
            Controls.Add(kontrol);

            return kontrol;
        }
    }
}
