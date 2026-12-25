using System;
using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace PengingatSholat.Tests
{
    public class IslandTests
    {
        private static readonly DaySchedule Friday = CreateDay(25);
        private static readonly DaySchedule Saturday = CreateDay(26);

        [Fact]
        public void Compact_ClickAnywhere_OpensSchedule()
        {
            Assert.Equal(
                IslandButton.Open,
                IslandLayout.ButtonAt(IslandShape.Compact, new PointF(143, 19))
            );
        }

        [Theory]
        [InlineData(494, 272, IslandButton.Close)]
        [InlineData(280, 100, IslandButton.None)]
        public void Schedule_OnlyCloseButtonIsClickable(float x, float y, IslandButton expected)
        {
            Assert.Equal(expected, IslandLayout.ButtonAt(IslandShape.Schedule, new PointF(x, y)));
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(11, 56, 151)]
        [InlineData(16, 46, 302.5)]
        [InlineData(19, 26, 454)]
        public void SunPosition_FollowsPrayerTimes(int hour, int minute, float expected)
        {
            Assert.Equal(expected, IslandLayout.SunPosition(Friday, At(25, hour, minute)), 1);
        }

        [Fact]
        public void SunPosition_TomorrowSchedule_WaitsAtLeft()
        {
            Assert.Equal(0f, IslandLayout.SunPosition(Saturday, At(25, 20, 0)));
        }

        [Fact]
        public void EaseOut_StartsAtZeroOvershootsThenSettles()
        {
            Assert.Equal(0f, Animation.EaseOut(0), 3);
            Assert.InRange(Animation.EaseOut(0.7f), 1.01f, 1.05f);
            Assert.Equal(1f, Animation.EaseOut(1), 3);
        }

        [Fact]
        public void Interpolate_Halfway()
        {
            Assert.Equal(423f, Animation.Interpolate(286, 560, 0.5f));
        }

        [Fact]
        public void FindNext_AfterIsya_CarriesTomorrowSchedule()
        {
            PrayerTime result = PrayerClock.FindNext(
                At(25, 20, 0),
                new List<DaySchedule> { Friday, Saturday }
            );

            Assert.Same(Saturday, result.Day);
        }

        [Theory]
        [InlineData(16, "Friday, 25 December")]
        [InlineData(20, "Tomorrow, 26 December")]
        public void DateText_DayOrTomorrow(int hour, string expected)
        {
            DaySchedule day = hour < 19 ? Friday : Saturday;

            Assert.Equal(expected, PrayerClock.DateText(day, At(25, hour, 0)));
        }

        private static DateTimeOffset At(int date, int hour, int minute)
        {
            return new DateTimeOffset(2026, 12, date, hour, minute, 0, TimeSpan.FromHours(7));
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
