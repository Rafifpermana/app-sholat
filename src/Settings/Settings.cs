using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public enum PrayerMode
    {
        Adhan,
        Silent,
        Off,
    }

    public class Settings
    {
        // Tulisan di pengaturan.txt. Jangan diubah, supaya pengaturan lama tetap terbaca
        private static readonly Dictionary<PrayerMode, string> ModeNames = new Dictionary<
            PrayerMode,
            string
        >
        {
            { PrayerMode.Adhan, "Adzan" },
            { PrayerMode.Silent, "TanpaSuara" },
            { PrayerMode.Off, "Mati" },
        };

        public int Volume { get; set; } = 80;
        public bool AlwaysVisible { get; set; } = true;
        public bool RemindBefore { get; set; } = true;
        public bool ShowScheduleAtStart { get; set; }
        public DateTimeOffset? MutedUntil { get; set; }
        public string CityId { get; set; }
        public bool AutoLocation { get; set; } = true;

        public bool IsCityKnown
        {
            get { return !string.IsNullOrEmpty(CityId); }
        }

        public City City
        {
            get { return CityList.Find(CityId); }
        }

        public Dictionary<Prayer, PrayerMode> Mode { get; } = new Dictionary<Prayer, PrayerMode>();
        public Dictionary<Prayer, int> Adjustment { get; } = new Dictionary<Prayer, int>();

        public Settings()
        {
            foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
            {
                Mode[prayer] = PrayerMode.Adhan;
                Adjustment[prayer] = 0;
            }
        }

        public static Settings Load(string path)
        {
            Settings result = new Settings();

            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] parts = line.Split(new[] { '=' }, 2);

                    if (parts.Length == 2)
                    {
                        result.SetValue(parts[0].Trim(), parts[1].Trim());
                    }
                }
            }
            catch (Exception)
            {
                // Berkas belum ada atau tidak bisa dibaca: pakai nilai bawaan
            }

            return result;
        }

        public void Save(string path)
        {
            List<string> lines = new List<string>
            {
                "Kota=" + CityId,
                "LokasiOtomatis=" + AutoLocation,
                "Volume=" + Volume,
                "SelaluTampil=" + AlwaysVisible,
                "Ingatkan=" + RemindBefore,
                "JadwalSaatMulai=" + ShowScheduleAtStart,
            };

            if (MutedUntil != null)
            {
                lines.Add(
                    "SenyapSampai=" + MutedUntil.Value.ToString("o", CultureInfo.InvariantCulture)
                );
            }

            foreach (Prayer prayer in Mode.Keys)
            {
                lines.Add("Mode" + prayer + "=" + ModeNames[Mode[prayer]]);
                lines.Add("Koreksi" + prayer + "=" + Adjustment[prayer]);
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, lines);
            }
            catch (Exception e)
            {
                Log.Write("Gagal menyimpan pengaturan: " + e.Message);
            }
        }

        public bool IsMuted(DateTimeOffset now)
        {
            return MutedUntil > now && MutedUntil <= now.AddDays(1);
        }

        public List<DaySchedule> Apply(IReadOnlyList<DaySchedule> schedule)
        {
            List<DaySchedule> result = new List<DaySchedule>();

            foreach (DaySchedule day in schedule)
            {
                result.Add(
                    new DaySchedule
                    {
                        Date = day.Date,
                        UtcOffset = day.UtcOffset,
                        IsEstimate = day.IsEstimate,
                        Sunrise = day.Sunrise,
                        Subuh = day.Subuh + Shift(Prayer.Subuh),
                        Dzuhur = day.Dzuhur + Shift(Prayer.Dzuhur),
                        Ashar = day.Ashar + Shift(Prayer.Ashar),
                        Maghrib = day.Maghrib + Shift(Prayer.Maghrib),
                        Isya = day.Isya + Shift(Prayer.Isya),
                    }
                );
            }

            return result;
        }

        public void ChangeAdjustment(Prayer prayer, int change)
        {
            Adjustment[prayer] = Math.Max(-10, Math.Min(10, Adjustment[prayer] + change));
        }

        private TimeSpan Shift(Prayer prayer)
        {
            return TimeSpan.FromMinutes(Adjustment[prayer]);
        }

        private void SetValue(string name, string value)
        {
            switch (name)
            {
                case "LokasiOtomatis":
                    AutoLocation = ParseBool(value, AutoLocation);
                    break;
                case "Kota":
                    CityId = value;
                    break;
                case "Volume":
                    Volume = ParseNumber(value, 0, 100, Volume);
                    break;
                case "SelaluTampil":
                    AlwaysVisible = ParseBool(value, AlwaysVisible);
                    break;
                case "Ingatkan":
                    RemindBefore = ParseBool(value, RemindBefore);
                    break;
                case "JadwalSaatMulai":
                    ShowScheduleAtStart = ParseBool(value, ShowScheduleAtStart);
                    break;
                case "SenyapSampai":
                    MutedUntil = ParseTime(value);
                    break;
            }

            foreach (Prayer prayer in Enum.GetValues(typeof(Prayer)))
            {
                if (name == "Koreksi" + prayer)
                {
                    Adjustment[prayer] = ParseNumber(value, -10, 10, 0);
                }

                foreach (PrayerMode mode in ModeNames.Keys)
                {
                    if (name == "Mode" + prayer && value == ModeNames[mode])
                    {
                        Mode[prayer] = mode;
                    }
                }
            }
        }

        private static int ParseNumber(string value, int min, int max, int fallback)
        {
            int number;

            return int.TryParse(value, out number)
                ? Math.Max(min, Math.Min(max, number))
                : fallback;
        }

        private static bool ParseBool(string value, bool fallback)
        {
            bool result;

            return bool.TryParse(value, out result) ? result : fallback;
        }

        private static DateTimeOffset? ParseTime(string value)
        {
            DateTimeOffset time;
            bool isValid = DateTimeOffset.TryParseExact(
                value,
                "o",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out time
            );

            return isValid ? time : (DateTimeOffset?)null;
        }
    }
}
