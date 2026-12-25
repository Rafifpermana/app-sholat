using System;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class IslandEventsTests
    {
        [Theory]
        [InlineData(IslandShape.Adhan, 434, 54, IslandButton.Stop)]
        [InlineData(IslandShape.Adhan, 100, 54, IslandButton.None)]
        [InlineData(IslandShape.Missed, 394, 42, IslandButton.Ok)]
        [InlineData(IslandShape.Missed, 100, 42, IslandButton.None)]
        [InlineData(IslandShape.Soon, 174, 30, IslandButton.None)]
        public void ButtonAt_MatchesShape(
            IslandShape shape,
            float x,
            float y,
            IslandButton expected
        )
        {
            Assert.Equal(expected, IslandLayout.ButtonAt(shape, new PointF(x, y)));
        }

        [Theory]
        [InlineData(IslandShape.Compact, false, true)]
        [InlineData(IslandShape.Compact, true, false)]
        [InlineData(IslandShape.Adhan, true, true)]
        public void IsVisible_OnlyCompactHidesInFullScreen(
            IslandShape shape,
            bool fullScreen,
            bool expected
        )
        {
            Assert.Equal(expected, IslandLayout.IsVisible(shape, fullScreen));
        }

        [Theory]
        [InlineData(600, "10:00")]
        [InlineData(582, "9:42")]
        [InlineData(4.2, "0:05")]
        public void CountdownText_MinutesAndSeconds(double seconds, string expected)
        {
            Assert.Equal(expected, PrayerClock.CountdownText(TimeSpan.FromSeconds(seconds)));
        }

        [Theory]
        [InlineData(4250, 250)]
        [InlineData(5000, 1000)]
        public void CountdownDelay_UntilNumberChanges(int milliseconds, int expected)
        {
            Assert.Equal(
                expected,
                PrayerClock
                    .CountdownDelay(TimeSpan.FromMilliseconds(milliseconds))
                    .TotalMilliseconds,
                3
            );
        }

        [Fact]
        public void MissedText_MinutesRoundedDown()
        {
            PrayerTime dzuhur = new PrayerTime { Prayer = Prayer.Dzuhur, Time = At(11, 56, 0) };

            Assert.Equal(
                "Sejak 11:56, 25 menit lalu",
                PrayerClock.MissedText(dzuhur, At(12, 21, 40))
            );
        }

        [Fact]
        public void Wave_EachBarMovesByItself()
        {
            for (float seconds = 0; seconds < 3; seconds += 0.1f)
            {
                Assert.InRange(Animation.Wave(0, seconds), 0.35f, 1f);
            }

            Assert.NotEqual(Animation.Wave(0, 1), Animation.Wave(1, 1));
            Assert.NotEqual(Animation.Wave(0, 1), Animation.Wave(0, 1.2f));
        }

        private static DateTimeOffset At(int hour, int minute, int second)
        {
            return new DateTimeOffset(2026, 12, 25, hour, minute, second, TimeSpan.FromHours(7));
        }
    }
}
