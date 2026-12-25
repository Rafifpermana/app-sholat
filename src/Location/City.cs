using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PengingatSholat
{
    public class City
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string WikidataId { get; set; }
        public TimeSpan UtcOffset { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public string ShortName
        {
            get { return Name.StartsWith("Kota ") ? Name.Substring(5) : Name; }
        }
    }

    public static class CityList
    {
        private const string JakartaId = "1301";

        public static readonly IReadOnlyList<City> All = Read();

        public static City Find(string id)
        {
            return All.FirstOrDefault(city => city.Id == id)
                ?? All.First(city => city.Id == JakartaId);
        }

        public static List<City> Search(string text)
        {
            string keyword = text.Trim();

            return All.Where(city =>
                    city.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                )
                .ToList();
        }

        private static List<City> Read()
        {
            List<City> result = new List<City>();

            using (
                Stream stream = typeof(CityList).Assembly.GetManifestResourceStream("cities.txt")
            )
            using (StreamReader reader = new StreamReader(stream))
            {
                while (!reader.EndOfStream)
                {
                    string[] parts = reader.ReadLine().Split(';');

                    result.Add(
                        new City
                        {
                            Id = parts[0],
                            Name = parts[1],
                            WikidataId = parts[5],
                            UtcOffset = TimeSpan.FromHours(int.Parse(parts[2])),
                            Latitude = double.Parse(parts[3], CultureInfo.InvariantCulture),
                            Longitude = double.Parse(parts[4], CultureInfo.InvariantCulture),
                        }
                    );
                }
            }

            return result;
        }
    }
}
