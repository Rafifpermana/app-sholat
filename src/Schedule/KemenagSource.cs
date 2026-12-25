using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace PengingatSholat
{
    public class KemenagSource
    {
        private const string BaseUrl = "https://api.myquran.com/v2/sholat/jadwal/";
        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20),
        };

        private readonly string folder;
        private readonly Func<string, Task<string>> download;

        public KemenagSource()
            : this(Log.Folder, Http.GetStringAsync) { }

        public KemenagSource(string folder, Func<string, Task<string>> download)
        {
            this.folder = folder;
            this.download = download;
        }

        public async Task<List<DaySchedule>> FetchAsync(
            string cityId,
            TimeSpan utcOffset,
            DateTime today
        )
        {
            DateTime thisMonth = new DateTime(today.Year, today.Month, 1);
            List<DaySchedule> result = new List<DaySchedule>();

            result.AddRange(await FetchMonthAsync(cityId, utcOffset, thisMonth));
            result.AddRange(await FetchMonthAsync(cityId, utcOffset, thisMonth.AddMonths(1)));

            return result;
        }

        public static List<DaySchedule> Parse(string json, int year, int month, TimeSpan utcOffset)
        {
            Response response = Deserialize(json);

            if (response?.Data?.Schedule == null)
            {
                throw new FormatException("Balasan layanan jadwal tidak dikenali");
            }

            List<DaySchedule> result = new List<DaySchedule>();

            foreach (KemenagDay day in response.Data.Schedule)
            {
                DateTime expected = new DateTime(year, month, 1).AddDays(result.Count);

                if (day.Date != expected.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                {
                    throw new FormatException("Tanggal jadwal tidak urut: " + day.Date);
                }

                result.Add(
                    new DaySchedule
                    {
                        Date = expected,
                        UtcOffset = utcOffset,
                        Subuh = ParseTime(day.Subuh),
                        Sunrise = ParseTime(day.Sunrise),
                        Dzuhur = ParseTime(day.Dzuhur),
                        Ashar = ParseTime(day.Ashar),
                        Maghrib = ParseTime(day.Maghrib),
                        Isya = ParseTime(day.Isya),
                    }
                );
            }

            if (result.Count != DateTime.DaysInMonth(year, month))
            {
                throw new FormatException(
                    "Jadwal sebulan tidak lengkap: " + result.Count + " hari"
                );
            }

            return result;
        }

        private async Task<List<DaySchedule>> FetchMonthAsync(
            string cityId,
            TimeSpan utcOffset,
            DateTime month
        )
        {
            string monthCode = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            string path = Path.Combine(folder, "jadwal-" + cityId + "-" + monthCode + ".json");

            try
            {
                if (File.Exists(path))
                {
                    return Parse(File.ReadAllText(path), month.Year, month.Month, utcOffset);
                }
            }
            catch (Exception e)
            {
                Log.Write("Simpanan jadwal " + monthCode + " rusak, diunduh ulang: " + e.Message);
            }

            try
            {
                string json = await download(BaseUrl + cityId + "/" + monthCode.Replace('-', '/'));
                List<DaySchedule> result = Parse(json, month.Year, month.Month, utcOffset);

                Save(path, json);
                Log.Write("Jadwal " + monthCode + " berhasil diunduh");

                return result;
            }
            catch (Exception e)
            {
                Log.Write("Gagal mengambil jadwal " + monthCode + ": " + e.Message);

                return new List<DaySchedule>();
            }
        }

        private static void Save(string path, string json)
        {
            string temporaryPath = path + ".baru";

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temporaryPath, json);
            File.Delete(path);
            File.Move(temporaryPath, path);
        }

        private static Response Deserialize(string json)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(
                typeof(Response)
            );

            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                try
                {
                    return (Response)serializer.ReadObject(stream);
                }
                catch (SerializationException e)
                {
                    throw new FormatException("Balasan bukan JSON", e);
                }
            }
        }

        private static TimeSpan ParseTime(string text)
        {
            if (
                !TimeSpan.TryParseExact(
                    text,
                    @"hh\:mm",
                    CultureInfo.InvariantCulture,
                    out TimeSpan time
                )
            )
            {
                throw new FormatException("Jam tidak dikenali: " + text);
            }

            return time;
        }

        [DataContract]
        private class Response
        {
            [DataMember(Name = "data")]
            public CityData Data { get; set; }
        }

        [DataContract]
        private class CityData
        {
            [DataMember(Name = "jadwal")]
            public List<KemenagDay> Schedule { get; set; }
        }

        [DataContract]
        private class KemenagDay
        {
            [DataMember(Name = "date")]
            public string Date { get; set; }

            [DataMember(Name = "subuh")]
            public string Subuh { get; set; }

            [DataMember(Name = "terbit")]
            public string Sunrise { get; set; }

            [DataMember(Name = "dzuhur")]
            public string Dzuhur { get; set; }

            [DataMember(Name = "ashar")]
            public string Ashar { get; set; }

            [DataMember(Name = "maghrib")]
            public string Maghrib { get; set; }

            [DataMember(Name = "isya")]
            public string Isya { get; set; }
        }
    }
}
