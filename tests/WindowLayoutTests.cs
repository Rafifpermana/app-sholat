using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Xunit;

namespace PengingatSholat.Tests
{
    public class WindowLayoutTests
    {
        private const int Dpi100Percent = -1;
        private const int ActualScreenDpi = -2;

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr mode);

        [Theory]
        [InlineData(Dpi100Percent)]
        [InlineData(ActualScreenDpi)]
        public void SettingsWindow_ControlsDoNotOverlap(int dpiMode)
        {
            Assert.Equal(
                "",
                FindOverlaps(dpiMode, () =>
                    new SettingsForm(new Settings(), new AutoStart("Software", "uji"))
                )
            );
        }

        [Theory]
        [InlineData(Dpi100Percent)]
        [InlineData(ActualScreenDpi)]
        public void CityPicker_ControlsDoNotOverlap(int dpiMode)
        {
            Assert.Equal(
                "",
                FindOverlaps(dpiMode, () => new CityPickerForm(CityList.Find("2622")))
            );
        }

        [Fact]
        public void Windows_TextFitsInsideControls()
        {
            using (
                Form settings = new SettingsForm(new Settings(), new AutoStart("Software", "uji"))
            )
            using (Form picker = new CityPickerForm(CityList.Find("2622")))
            {
                IEnumerable<string> cutOff = AllControls(settings)
                    .Concat(AllControls(picker))
                    .Where(control => control is Label || control is ButtonBase)
                    .Where(control => control.GetPreferredSize(Size.Empty).Width > control.Width)
                    .Select(Describe);

                Assert.Equal("", string.Join(Environment.NewLine, cutOff));
            }
        }

        // Program uji biasanya memakai ukuran 100%, jadi ukurannya diatur sendiri di utas baru
        private static string FindOverlaps(int dpiMode, Func<Form> create)
        {
            List<string> result = new List<string>();
            Thread thread = new Thread(() =>
            {
                SetThreadDpiAwarenessContext(new IntPtr(dpiMode));

                using (Form window = create())
                {
                    Control[] controls = window.Controls.Cast<Control>().ToArray();

                    for (int i = 0; i < controls.Length; i++)
                    {
                        result.AddRange(
                            controls
                                .Skip(i + 1)
                                .Where(other => other.Bounds.IntersectsWith(controls[i].Bounds))
                                .Select(other =>
                                    Describe(controls[i]) + " menutupi " + Describe(other)
                                )
                        );
                    }
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            return string.Join(Environment.NewLine, result);
        }

        private static IEnumerable<Control> AllControls(Control parent)
        {
            return parent
                .Controls.Cast<Control>()
                .SelectMany(control => AllControls(control).Concat(new[] { control }));
        }

        private static string Describe(Control control)
        {
            return control.GetType().Name + " '" + control.Text + "' " + control.Bounds;
        }
    }
}
