using System.Diagnostics;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class AppInfoTests
    {
        private static readonly string Program = typeof(ReminderApp).Assembly.Location;

        [Fact]
        public void Program_HasNameAndVersion()
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(Program);

            Assert.Equal("Pengingat Sholat", info.FileDescription);
            Assert.Equal("1.0.0.0", info.FileVersion);
        }

        [Fact]
        public void SettingsWindow_UsesAppIcon()
        {
            using (
                SettingsForm window = new SettingsForm(
                    new Settings(),
                    new AutoStart("Software", "uji")
                )
            )
            using (Bitmap image = window.Icon.ToBitmap())
            {
                Assert.True(window.ShowIcon);
                Assert.Equal(
                    IslandPainter.ColorOf(Prayer.Isya).ToArgb(),
                    image.GetPixel(10, 16).ToArgb()
                );
            }
        }
    }
}
