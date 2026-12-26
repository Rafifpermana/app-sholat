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

            Assert.Equal("Prayer Reminder", info.FileDescription);
            Assert.Equal("1.0.1.0", info.FileVersion);
        }

        [Fact]
        public void SettingsWindow_UsesAppNameAndIcon()
        {
            using (
                SettingsForm window = new SettingsForm(
                    new Settings(),
                    new AutoStart("Software", "uji")
                )
            )
            using (Bitmap image = window.Icon.ToBitmap())
            {
                Assert.Equal("Prayer Reminder Settings", window.Text);
                Assert.True(window.ShowIcon);
                Assert.Equal(
                    IslandPainter.ColorOf(Prayer.Isya).ToArgb(),
                    image.GetPixel(10, 16).ToArgb()
                );
            }
        }
    }
}
