using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;
using Xunit;

namespace PengingatSholat.Tests
{
    public class SettingsFormTests : IDisposable
    {
        private const string Program = @"C:\Folder Uji\PengingatSholat.exe";

        private readonly string keyPath = @"Software\PengingatSholatUji-" + Guid.NewGuid();
        private readonly Settings settings = new Settings();
        private readonly AutoStart autoStart;
        private readonly SettingsForm window;
        private int changeCount;

        public SettingsFormTests()
        {
            autoStart = new AutoStart(keyPath, Program);
            window = new SettingsForm(settings, autoStart);
            window.Changed += (s, e) => changeCount++;
        }

        public void Dispose()
        {
            window.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
        }

        [Fact]
        public void AutoStart_CanBeTurnedOnAndOff()
        {
            Assert.False(autoStart.IsEnabled);

            autoStart.SetEnabled(true);
            Assert.True(autoStart.IsEnabled);
            Assert.False(new AutoStart(keyPath, @"C:\Lain\PengingatSholat.exe").IsEnabled);

            autoStart.SetEnabled(false);
            Assert.False(autoStart.IsEnabled);
        }

        [Fact]
        public void AutoStart_PathIsQuoted()
        {
            autoStart.SetEnabled(true);

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(keyPath))
            {
                Assert.Equal("\"" + Program + "\"", key.GetValue("PengingatSholat"));
            }
        }

        [Theory]
        [InlineData(0, 1, 1)]
        [InlineData(10, 1, 10)]
        [InlineData(-10, -1, -10)]
        public void ChangeAdjustment_AtMostTenMinutes(int initial, int change, int expected)
        {
            settings.Adjustment[Prayer.Maghrib] = initial;

            settings.ChangeAdjustment(Prayer.Maghrib, change);

            Assert.Equal(expected, settings.Adjustment[Prayer.Maghrib]);
        }

        [Fact]
        public void Open_ShowsSettingsWithoutChanges()
        {
            Assert.True(Find<RadioButton>("Isya Adzan").Checked);
            Assert.True(Find<CheckBox>("Selalu tampil di layar").Checked);
            Assert.False(Find<CheckBox>("Tampilkan jadwal saat mulai").Checked);
            Assert.False(Find<CheckBox>("Jalan saat Windows menyala").Checked);
            Assert.Equal(80, Find<TrackBar>("Volume adzan").Value);
            Assert.Equal(0, changeCount);
        }

        [Fact]
        public void ModeOption_ChangesOnlyThatPrayer()
        {
            Find<RadioButton>("Dzuhur Tanpa suara").Checked = true;

            Assert.Equal(PrayerMode.Silent, settings.Mode[Prayer.Dzuhur]);
            Assert.Equal(PrayerMode.Adhan, settings.Mode[Prayer.Ashar]);
            Assert.False(Find<RadioButton>("Dzuhur Adzan").Checked);
            Assert.Equal(1, changeCount);
        }

        [Fact]
        public void VolumeAndCheckBox_ChangeSettingsDirectly()
        {
            Find<TrackBar>("Volume adzan").Value = 35;
            Find<CheckBox>("Ingatkan 10 menit sebelumnya").Checked = false;
            Find<CheckBox>("Jalan saat Windows menyala").Checked = true;

            Assert.Equal(35, settings.Volume);
            Assert.False(settings.RemindBefore);
            Assert.True(autoStart.IsEnabled);
            Assert.Equal(3, changeCount);
        }

        [Fact]
        public void RefreshValues_FollowsTrayChanges()
        {
            settings.AlwaysVisible = false;

            window.RefreshValues();

            Assert.False(Find<CheckBox>("Selalu tampil di layar").Checked);
            Assert.Equal(0, changeCount);
        }

        [Fact]
        public void SetVolume_WorksWhilePlaying()
        {
            using (SoundSource source = new SoundSource(AdhanPlayer.FilePath(Prayer.Isya), 80))
            {
                float[] samples = new float[
                    source.WaveFormat.SampleRate * source.WaveFormat.Channels * 5
                ];
                source.SetVolume(0);
                source.Read(samples, 0, samples.Length);
                Assert.Equal(0f, samples.Max());

                source.IsMuted = true;
                source.SetVolume(100);
                source.Read(samples, 0, samples.Length);
                Assert.Equal(0f, samples.Max());

                source.IsMuted = false;
                source.Read(samples, 0, samples.Length);
                Assert.True(samples.Max() > 0.05f);
            }
        }

        [Fact]
        public void SettingsButton_IsInScheduleShape()
        {
            Assert.Equal(
                IslandButton.Settings,
                IslandLayout.ButtonAt(IslandShape.Schedule, new PointF(392, 272))
            );
            Assert.Equal(
                IslandButton.Close,
                IslandLayout.ButtonAt(IslandShape.Schedule, new PointF(494, 272))
            );
            Assert.False(IslandLayout.Settings.IntersectsWith(IslandLayout.Close));
        }

        private T Find<T>(string name)
            where T : Control
        {
            return AllControls(window).OfType<T>().Single(x => x.AccessibleName == name);
        }

        private static Control[] AllControls(Control parent)
        {
            return parent
                .Controls.Cast<Control>()
                .SelectMany(x => AllControls(x).Concat(new[] { x }))
                .ToArray();
        }
    }
}
