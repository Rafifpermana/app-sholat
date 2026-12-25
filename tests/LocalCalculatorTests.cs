using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PengingatSholat.Tests
{
    public class LocalCalculatorTests
    {
        private const double Latitude = -6.2;
        private const double Longitude = 106.8167;
        private static readonly TimeSpan Wib = TimeSpan.FromHours(7);
        private static readonly DateTime Today = new DateTime(2027, 1, 15);

        [Theory]
        [InlineData("jakarta-2027-01.json", 2027, 1, -6.2, 106.8167)]
        [InlineData("bandung-2026-12.json", 2026, 12, -6.9175, 107.6191)]
        public void Calculate_CloseToKemenag(
            string file,
            int year,
            int month,
            double latitude,
            double longitude
        )
        {
            string json = File.ReadAllText("Samples/" + file);

            foreach (DaySchedule official in KemenagSource.Parse(json, year, month, Wib))
            {
                DaySchedule calculated = LocalCalculator.Calculate(
                    official.Date,
                    latitude,
                    longitude,
                    Wib
                );

                foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
                {
                    double difference = (
                        calculated.TimeOf(prayer) - official.TimeOf(prayer)
                    ).TotalMinutes;

                    if (prayer == Prayer.Maghrib)
                    {
                        Assert.InRange(difference, 0, 6);
                    }
                    else
                    {
                        Assert.InRange(difference, -1, 1);
                    }
                }
            }
        }

        [Fact]
        public void FillMissing_EmptySchedule_AddsTodayAndTomorrow()
        {
            List<DaySchedule> result = LocalCalculator.FillMissing(
                new List<DaySchedule>(),
                Today,
                Latitude,
                Longitude,
                Wib
            );

            Assert.Equal(2, result.Count);
            Assert.Equal(Today, result[0].Date);
            Assert.Equal(Today.AddDays(1), result[1].Date);
            Assert.True(result[0].IsEstimate);
        }

        [Fact]
        public void FillMissing_OfficialSchedule_Unchanged()
        {
            string json = File.ReadAllText("Samples/jakarta-2027-01.json");
            List<DaySchedule> officialDays = KemenagSource.Parse(json, 2027, 1, Wib);

            List<DaySchedule> result = LocalCalculator.FillMissing(
                officialDays,
                Today,
                Latitude,
                Longitude,
                Wib
            );

            Assert.Equal(officialDays, result);
        }

        [Theory]
        [InlineData(true, "Perkiraan 1 jam 20 menit")]
        [InlineData(false, "1 jam 20 menit lagi")]
        public void IslandText_MarksEstimate(bool isEstimate, string expected)
        {
            DateTimeOffset now = new DateTimeOffset(2027, 1, 15, 16, 50, 0, Wib);
            DaySchedule day = new DaySchedule
            {
                Date = Today,
                UtcOffset = Wib,
                IsEstimate = isEstimate,
                Maghrib = new TimeSpan(18, 10, 0),
            };

            PrayerTime next = PrayerClock.FindNext(now, new List<DaySchedule> { day });

            Assert.Equal(expected, PrayerClock.IslandText(next, now));
        }
    }
}
