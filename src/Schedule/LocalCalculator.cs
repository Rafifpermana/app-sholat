using System;
using System.Collections.Generic;

namespace PengingatSholat
{
    public static class LocalCalculator
    {
        public static List<DaySchedule> FillMissing(
            IReadOnlyList<DaySchedule> officialDays,
            DateTime today,
            double latitude,
            double longitude,
            TimeSpan utcOffset
        )
        {
            List<DaySchedule> result = new List<DaySchedule>(officialDays);

            foreach (DateTime date in new[] { today.Date, today.Date.AddDays(1) })
            {
                if (!result.Exists(day => day.Date.Date == date))
                {
                    result.Add(Calculate(date, latitude, longitude, utcOffset));
                }
            }

            return result;
        }

        public static DaySchedule Calculate(
            DateTime date,
            double latitude,
            double longitude,
            TimeSpan utcOffset
        )
        {
            // Posisi matahari pada tanggal itu (rumus astronomi umum, dalam derajat)
            double days =
                (date.Date - new DateTime(2000, 1, 1)).TotalDays - utcOffset.TotalHours / 24;
            double anomaly = 357.529 + 0.98560028 * days;
            double meanLongitude = 280.459 + 0.98564736 * days;
            double sunLongitude = meanLongitude + 1.915 * Sin(anomaly) + 0.020 * Sin(2 * anomaly);
            double tilt = 23.439 - 0.00000036 * days;

            double declination = ToDegrees(Math.Asin(Sin(tilt) * Sin(sunLongitude)));
            double rightAscension = ToDegrees(
                Math.Atan2(Cos(tilt) * Sin(sunLongitude), Cos(sunLongitude))
            );
            double timeDifference = Math.IEEERemainder((meanLongitude - rightAscension) / 15, 24);

            // Jam saat matahari tepat di titik tertinggi
            double noon = 12 + utcOffset.TotalHours - longitude / 15 - timeDifference;
            double asharAltitude = ToDegrees(
                Math.Atan(1 / (1 + Math.Tan(ToRadians(Math.Abs(latitude - declination)))))
            );

            return new DaySchedule
            {
                Date = date.Date,
                UtcOffset = utcOffset,
                IsEstimate = true,
                Subuh = RoundUp(noon - HoursFromNoon(-20, latitude, declination), 2),
                Sunrise = RoundUp(noon - HoursFromNoon(-0.833, latitude, declination), -4),
                Dzuhur = RoundUp(noon, 3),
                Ashar = RoundUp(noon + HoursFromNoon(asharAltitude, latitude, declination), 2),
                Maghrib = RoundUp(noon + HoursFromNoon(-0.833, latitude, declination), 3 + 5),
                Isya = RoundUp(noon + HoursFromNoon(-18, latitude, declination), 2),
            };
        }

        // Berapa jam dari tengah hari sampai matahari berada di ketinggian tertentu
        private static double HoursFromNoon(double altitude, double latitude, double declination)
        {
            double numerator = Sin(altitude) - Sin(latitude) * Sin(declination);
            double denominator = Cos(latitude) * Cos(declination);

            return ToDegrees(Math.Acos(numerator / denominator)) / 15;
        }

        private static TimeSpan RoundUp(double hours, int safetyMinutes)
        {
            return TimeSpan.FromMinutes(Math.Ceiling(hours * 60) + safetyMinutes);
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        private static double ToDegrees(double radians)
        {
            return radians * 180 / Math.PI;
        }

        private static double Sin(double degrees)
        {
            return Math.Sin(ToRadians(degrees));
        }

        private static double Cos(double degrees)
        {
            return Math.Cos(ToRadians(degrees));
        }
    }
}
