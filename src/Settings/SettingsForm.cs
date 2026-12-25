using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class SettingsForm : Form
    {
        private static readonly Color Dark = Color.FromArgb(21, 23, 26);
        private static readonly Color Gray = Color.FromArgb(86, 92, 98);
        private static readonly Color LineColor = Color.FromArgb(185, 190, 194);
        private static readonly Color OptionBackground = Color.FromArgb(236, 238, 239);

        private readonly Settings settings;
        private readonly AutoStart autoStart;

        // Tiap isian menitipkan cara mengisi dirinya di sini, lalu RefreshValues menjalankan semuanya
        private readonly List<Action> fillers = new List<Action>();
        private bool isFilling;

        public event EventHandler Changed;
        public event EventHandler TestClicked;

        public SettingsForm(Settings settings, AutoStart autoStart)
        {
            this.settings = settings;
            this.autoStart = autoStart;

            SuspendLayout();
            ClientSize = new Size(640, 624);
            Text = "Pengaturan Pengingat Sholat";
            Font = new Font("Segoe UI", 10.5f);
            BackColor = Color.White;
            ForeColor = Dark;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Icon = Icon.ExtractAssociatedIcon(typeof(SettingsForm).Assembly.Location);
            StartPosition = FormStartPosition.Manual;

            AddLocationSection(16);
            AddPrayerSection(92);
            AddSoundSection(368);
            AddDisplaySection(452);
            AddFooter(564);

            // Dipasang paling akhir, supaya tiap isi hanya dibesarkan satu kali
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout();
            RefreshValues();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                screen.Left + (screen.Width - Width) / 2,
                screen.Top + (screen.Height - Height) / 2
            );
        }

        public void RefreshValues()
        {
            isFilling = true;

            foreach (Action fill in fillers)
            {
                fill();
            }

            isFilling = false;
        }

        private void Change(Action change)
        {
            if (isFilling)
            {
                return;
            }

            change();
            RefreshValues();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void AddLocationSection(int y)
        {
            AddTitle("Lokasi", y);
            Label cityLabel = AddLabel("", 32, y + 32, 400, Dark, ContentAlignment.MiddleLeft);
            Button changeButton = AddButton("Ganti kota", 498, y + 30, 110);

            AddCheckBox(
                "Ikuti lokasi laptop",
                330,
                y,
                () => settings.AutoLocation,
                value => settings.AutoLocation = value
            );
            fillers.Add(() =>
                cityLabel.Text = settings.IsCityKnown
                    ? settings.City.Name
                    : "Belum diketahui, silakan pilih kota"
            );
            changeButton.Click += (s, e) => ChangeCity();
        }

        private void ChangeCity()
        {
            using (CityPickerForm picker = new CityPickerForm(settings.City))
            {
                if (picker.ShowDialog(this) == DialogResult.OK)
                {
                    Change(() =>
                    {
                        settings.CityId = picker.SelectedCity.Id;
                        settings.AutoLocation = false;
                    });
                }
            }
        }

        private void AddPrayerSection(int y)
        {
            AddTitle("Sholat", y);
            AddLabel("Saat waktunya tiba", 150, y, 300, Gray, ContentAlignment.MiddleLeft);
            AddLabel("Koreksi menit", 470, y, 138, Gray, ContentAlignment.MiddleCenter);
            y += 38;

            foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
            {
                Place(new Panel { BackColor = OptionBackground }, 32, y, 576, 1);
                AddLabel(prayer.ToString(), 32, y + 8, 110, Dark, ContentAlignment.MiddleLeft);
                AddModeOptions(prayer, y + 6);
                AddAdjustment(prayer, y + 6);
                y += 46;
            }
        }

        private void AddModeOptions(Prayer prayer, int y)
        {
            Panel container = Place(new Panel { BackColor = OptionBackground }, 150, y, 300, 34);
            string[] names = { "Adzan", "Tanpa suara", "Mati" };

            foreach (PrayerMode mode in Enum.GetValues(typeof(PrayerMode)))
            {
                RadioButton button = new RadioButton
                {
                    Text = names[(int)mode],
                    AccessibleName = prayer + " " + names[(int)mode],
                    Appearance = Appearance.Button,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Bounds = new Rectangle(3 + (int)mode * 98, 3, 98, 28),
                };

                button.FlatAppearance.BorderSize = 0;
                container.Controls.Add(button);
                fillers.Add(() => MarkOption(button, settings.Mode[prayer] == mode));
                button.CheckedChanged += (s, e) =>
                {
                    if (button.Checked)
                    {
                        Change(() => settings.Mode[prayer] = mode);
                    }
                };
            }
        }

        private static void MarkOption(RadioButton button, bool isSelected)
        {
            button.Checked = isSelected;
            button.ForeColor = isSelected ? Color.White : Dark;
            button.BackColor = isSelected ? Color.Black : OptionBackground;
            button.FlatAppearance.CheckedBackColor = Color.Black;
            button.FlatAppearance.MouseOverBackColor = isSelected ? Color.Black : Color.White;
        }

        private void AddAdjustment(Prayer prayer, int y)
        {
            Label valueLabel = AddLabel("", 508, y + 2, 62, Dark, ContentAlignment.MiddleCenter);
            Button minusButton = AddButton("−", 470, y, 36);
            Button plusButton = AddButton("+", 572, y, 36);

            minusButton.AccessibleName = "Kurangi koreksi " + prayer;
            plusButton.AccessibleName = "Tambah koreksi " + prayer;
            minusButton.Click += (s, e) => Change(() => settings.ChangeAdjustment(prayer, -1));
            plusButton.Click += (s, e) => Change(() => settings.ChangeAdjustment(prayer, 1));
            fillers.Add(() => valueLabel.Text = settings.Adjustment[prayer].ToString("+0;−0;0"));
        }

        private void AddSoundSection(int y)
        {
            AddTitle("Suara", y);
            AddLabel("Volume adzan", 32, y + 38, 110, Dark, ContentAlignment.MiddleLeft);

            TrackBar slider = new TrackBar
            {
                AccessibleName = "Volume adzan",
                AutoSize = false,
                Maximum = 100,
                LargeChange = 10,
                TickStyle = TickStyle.None,
            };
            Place(slider, 142, y + 44, 336, 28);
            Label percentLabel = AddLabel("", 480, y + 38, 50, Dark, ContentAlignment.MiddleRight);
            Button testButton = AddButton("Tes", 544, y + 34, 64);

            fillers.Add(() => slider.Value = settings.Volume);
            fillers.Add(() => percentLabel.Text = settings.Volume + "%");
            slider.ValueChanged += (s, e) => Change(() => settings.Volume = slider.Value);
            testButton.Click += (s, e) => TestClicked?.Invoke(this, EventArgs.Empty);
        }

        private void AddDisplaySection(int y)
        {
            AddTitle("Tampilan dan mulai", y);

            AddCheckBox(
                "Jalan saat Windows menyala",
                32,
                y + 34,
                () => autoStart.IsEnabled,
                autoStart.SetEnabled
            );
            AddCheckBox(
                "Selalu tampil di layar",
                330,
                y + 34,
                () => settings.AlwaysVisible,
                value => settings.AlwaysVisible = value
            );
            AddCheckBox(
                "Ingatkan 10 menit sebelumnya",
                32,
                y + 66,
                () => settings.RemindBefore,
                value => settings.RemindBefore = value
            );
            AddCheckBox(
                "Tampilkan jadwal saat mulai",
                330,
                y + 66,
                () => settings.ShowScheduleAtStart,
                value => settings.ShowScheduleAtStart = value
            );
        }

        private void AddFooter(int y)
        {
            AddLabel(
                "Perubahan langsung tersimpan.",
                32,
                y + 8,
                300,
                Gray,
                ContentAlignment.MiddleLeft
            );

            Button doneButton = AddButton("Selesai", 498, y, 110);
            doneButton.Height = 40;
            doneButton.BackColor = Color.Black;
            doneButton.ForeColor = Color.White;
            doneButton.FlatAppearance.BorderSize = 0;
            doneButton.Click += (s, e) => Close();
            CancelButton = doneButton;
            ActiveControl = doneButton;
        }

        private void AddCheckBox(
            string text,
            int x,
            int y,
            Func<bool> getValue,
            Action<bool> setValue
        )
        {
            CheckBox checkBox = Place(
                new CheckBox { Text = text, AccessibleName = text },
                x,
                y,
                278,
                30
            );

            fillers.Add(() => checkBox.Checked = getValue());
            checkBox.CheckedChanged += (s, e) => Change(() => setValue(checkBox.Checked));
        }

        private void AddTitle(string text, int y)
        {
            Label title = AddLabel(text, 32, y + 2, 0, Dark, ContentAlignment.MiddleLeft);
            title.Font = new Font("Segoe UI Semibold", 13.5f);
            title.AutoSize = true;
        }

        private Label AddLabel(
            string text,
            int x,
            int y,
            int width,
            Color color,
            ContentAlignment align
        )
        {
            return Place(
                new Label
                {
                    Text = text,
                    ForeColor = color,
                    TextAlign = align,
                },
                x,
                y,
                width,
                30
            );
        }

        private Button AddButton(string text, int x, int y, int width)
        {
            Button button = Place(
                new Button { Text = text, FlatStyle = FlatStyle.Flat },
                x,
                y,
                width,
                34
            );
            button.FlatAppearance.BorderColor = LineColor;

            return button;
        }

        private T Place<T>(T control, int x, int y, int width, int height)
            where T : Control
        {
            control.SetBounds(x, y, width, height);
            Controls.Add(control);

            return control;
        }
    }
}
