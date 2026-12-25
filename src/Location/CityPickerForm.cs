using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class CityPickerForm : Form
    {
        private readonly Label hint = new Label();
        private readonly TextBox searchBox = new TextBox { AccessibleName = "Search city" };
        private readonly ListBox list = new ListBox
        {
            AccessibleName = "City list",
            DisplayMember = nameof(City.Name),
            IntegralHeight = false,
            Dock = DockStyle.Fill,
        };
        private readonly Panel container = new Panel();
        private readonly Button selectButton = new Button
        {
            Text = "Select",
            DialogResult = DialogResult.OK,
        };
        private readonly Button closeButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
        };

        public City SelectedCity
        {
            get { return list.SelectedItem as City; }
        }

        public CityPickerForm(City current)
        {
            SuspendLayout();
            ClientSize = new Size(380, 460);
            Text = "Choose a city";
            Font = new Font("Segoe UI", 10.5f);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            hint.SetBounds(20, 14, 340, 24);
            searchBox.SetBounds(20, 42, 340, 28);
            container.SetBounds(20, 80, 340, 316);
            container.Controls.Add(list);
            selectButton.SetBounds(164, 408, 94, 36);
            closeButton.SetBounds(266, 408, 94, 36);
            Controls.AddRange(
                new Control[] { hint, searchBox, container, selectButton, closeButton }
            );

            AcceptButton = selectButton;
            CancelButton = closeButton;
            searchBox.TextChanged += (s, e) => Filter(searchBox.Text);
            list.DoubleClick += (s, e) => selectButton.PerformClick();
            // Dipasang paling akhir, supaya tiap isi hanya dibesarkan satu kali
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout();

            Filter("");
            list.SelectedItem = current;
        }

        public void Filter(string text)
        {
            list.BeginUpdate();
            list.Items.Clear();
            list.Items.AddRange(CityList.Search(text).ToArray<object>());
            list.EndUpdate();

            bool hasItems = list.Items.Count > 0;
            list.SelectedIndex = hasItems ? 0 : -1;
            selectButton.Enabled = hasItems;
            hint.Text = hasItems
                ? "Type the name of a city or regency"
                : "Not found, try another name";
        }
    }
}
