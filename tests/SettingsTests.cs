using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class SettingsTests : IDisposable
    {
        private static readonly List<DaySchedule> Schedule = new List<DaySchedule>
        {
            CreateDay(25),
            CreateDay(26),
        };
        private readonly string path = Path.Combine(
            Path.GetTempPath(),
            "uji-" + Guid.NewGuid() + ".txt"
        );

        public void Dispose()
        {
            File.Delete(path);
        }

        [Fact]
        public void Load_MissingFile_UsesDefaults()
        {
            Settings result = Settings.Load(path);

            Assert.Equal(80, result.Volume);
            Assert.True(result.AlwaysVisible);
            Assert.True(result.RemindBefore);
            Assert.False(result.ShowScheduleAtStart);
            Assert.Null(result.MutedUntil);
            Assert.Equal(PrayerMode.Adhan, result.Mode[Prayer.Isya]);
            Assert.Equal(0, result.Adjustment[Prayer.Subuh]);
        }

        [Fact]
        public void SaveThenLoad_SameValues()
        {
            Settings original = new Settings
            {
                Volume = 35,
                AlwaysVisible = false,
                RemindBefore = false,
                ShowScheduleAtStart = true,
                MutedUntil = At("25 17:50"),
            };
            original.Mode[Prayer.Dzuhur] = PrayerMode.Silent;
            original.Adjustment[Prayer.Maghrib] = -3;

            original.Save(path);
            Settings result = Settings.Load(path);

            Assert.Equal(35, result.Volume);
            Assert.False(result.AlwaysVisible);
            Assert.False(result.RemindBefore);
            Assert.True(result.ShowScheduleAtStart);
            Assert.Equal(At("25 17:50"), result.MutedUntil);
            Assert.Equal(PrayerMode.Silent, result.Mode[Prayer.Dzuhur]);
            Assert.Equal(-3, result.Adjustment[Prayer.Maghrib]);
        }

        // Berkas milik pengguna lama harus tetap terbaca, apa pun nama di kodenya
        [Fact]
        public void FileFormat_DoesNotChange()
        {
            string[] lines =
            {
                "Kota=2622",
                "LokasiOtomatis=False",
                "Volume=35",
                "SelaluTampil=False",
                "Ingatkan=False",
                "JadwalSaatMulai=True",
                "SenyapSampai=2026-12-25T17:50:00.0000000+07:00",
                "ModeSubuh=Adzan",
                "KoreksiSubuh=2",
                "ModeDzuhur=TanpaSuara",
                "KoreksiDzuhur=0",
                "ModeAshar=Mati",
                "KoreksiAshar=0",
                "ModeMaghrib=Adzan",
                "KoreksiMaghrib=-3",
                "ModeIsya=Adzan",
                "KoreksiIsya=0",
            };
            File.WriteAllLines(path, lines);

            Settings result = Settings.Load(path);
            Assert.Equal(PrayerMode.Silent, result.Mode[Prayer.Dzuhur]);
            Assert.Equal(PrayerMode.Off, result.Mode[Prayer.Ashar]);

            result.Save(path);
            Assert.Equal(lines, File.ReadAllLines(path));
        }

        [Fact]
        public void Load_BrokenLinesSkippedAndNumbersLimited()
        {
            File.WriteAllLines(
                path,
                new[]
                {
                    "ngawur",
                    "Volume=abc",
                    "SelaluTampil=mungkin",
                    "ModeIsya=99",
                    "KoreksiSubuh=15",
                    "Ingatkan=False",
                }
            );

            Settings result = Settings.Load(path);

            Assert.Equal(80, result.Volume);
            Assert.True(result.AlwaysVisible);
            Assert.Equal(PrayerMode.Adhan, result.Mode[Prayer.Isya]);
            Assert.Equal(10, result.Adjustment[Prayer.Subuh]);
            Assert.False(result.RemindBefore);
        }

        [Theory]
        [InlineData("25 18:10", IslandShape.Adhan)]
        [InlineData("25 18:20", IslandShape.Missed)]
        public void Decide_Muted_AppearsWithoutSound(string now, IslandShape shape)
        {
            Settings settings = new Settings { MutedUntil = At("25 19:00") };

            Decision result = Decide(now, settings);

            Assert.Equal(shape, result.Shape);
            Assert.Equal(Sound.None, result.Sound);
        }

        [Fact]
        public void SilentMode_OnlyForThatPrayer()
        {
            Settings settings = new Settings();
            settings.Mode[Prayer.Maghrib] = PrayerMode.Silent;

            Assert.Equal(IslandShape.Adhan, Decide("25 18:10", settings).Shape);
            Assert.Equal(Sound.None, Decide("25 18:10", settings).Sound);
            Assert.Equal(Sound.Adhan, Decide("25 19:26", settings).Sound);
        }

        [Theory]
        [InlineData("25 18:00")]
        [InlineData("25 18:10")]
        [InlineData("25 18:20")]
        public void OffMode_NeverAppears(string now)
        {
            Settings settings = new Settings();
            settings.Mode[Prayer.Maghrib] = PrayerMode.Off;

            Assert.Equal(IslandShape.Compact, Decide(now, settings).Shape);
            Assert.Equal(Sound.None, Decide(now, settings).Sound);
        }

        [Fact]
        public void RemindBeforeOff_NoCountdown()
        {
            Assert.Equal(
                IslandShape.Compact,
                Decide("25 18:00", new Settings { RemindBefore = false }).Shape
            );
        }

        [Theory]
        [InlineData("25 14:00", true)]
        [InlineData("25 12:00", false)]
        [InlineData("28 13:00", false)]
        public void IsMuted_AtMostOneDay(string until, bool expected)
        {
            Settings settings = new Settings { MutedUntil = At(until) };

            Assert.Equal(expected, settings.IsMuted(At("25 13:00")));
        }

        [Fact]
        public void Apply_ShiftsOnlyThatPrayerAndKeepsOriginal()
        {
            Settings settings = new Settings();
            settings.Adjustment[Prayer.Maghrib] = 3;

            DaySchedule result = settings.Apply(Schedule)[0];

            Assert.Equal(At("25 18:13"), result.TimeOf(Prayer.Maghrib));
            Assert.Equal(At("25 15:22"), result.TimeOf(Prayer.Ashar));
            Assert.Equal(Schedule[0].Sunrise, result.Sunrise);
            Assert.Equal(At("25 18:10"), Schedule[0].TimeOf(Prayer.Maghrib));
        }

        [Theory]
        [InlineData("25 17:50", "Senyap sampai 17:50")]
        [InlineData("26 00:00", "Senyap sampai besok")]
        public void MuteText_TimeOrTomorrow(string until, string expected)
        {
            Assert.Equal(expected, PrayerClock.MuteText(At(until)));
        }

        private static Decision Decide(string now, Settings settings)
        {
            return AdhanRules.Decide(At(now), At("25 15:22"), Schedule, settings);
        }

        private static DateTimeOffset At(string dayAndTime)
        {
            string[] parts = dayAndTime.Split(' ');
            DateTime date = new DateTime(2026, 12, int.Parse(parts[0]));

            return new DateTimeOffset(date + TimeSpan.Parse(parts[1]), TimeSpan.FromHours(7));
        }

        private static DaySchedule CreateDay(int date)
        {
            return new DaySchedule
            {
                Date = new DateTime(2026, 12, date),
                UtcOffset = TimeSpan.FromHours(7),
                Subuh = new TimeSpan(4, 15, 0),
                Sunrise = new TimeSpan(5, 35, 0),
                Dzuhur = new TimeSpan(11, 56, 0),
                Ashar = new TimeSpan(15, 22, 0),
                Maghrib = new TimeSpan(18, 10, 0),
                Isya = new TimeSpan(19, 26, 0),
            };
        }
    }
}
