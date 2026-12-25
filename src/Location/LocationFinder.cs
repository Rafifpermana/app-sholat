using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PengingatSholat
{
    public class LocationFinder : IDisposable
    {
        private const string ServiceUrl =
            "https://api.bigdatacloud.net/data/reverse-geocode-client";
        private const double FiveKilometers = 5000;
        private static readonly TimeSpan NormalInterval = TimeSpan.FromHours(3);
        private static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(10);
        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20),
        };

        private readonly Settings settings;
        private readonly Func<string, Task<string>> download;
        private readonly Timer timeout = new Timer { Interval = 60000 };
        private GeoCoordinateWatcher watcher;
        private GeoCoordinate lastPlace;
        private DateTimeOffset lastCheck = DateTimeOffset.MinValue;
        private TimeSpan interval = RetryInterval;
        private string lastMessage;

        public event EventHandler CityFound;
        public event EventHandler Failed;

        public LocationFinder(Settings settings)
            : this(settings, Http.GetStringAsync) { }

        public LocationFinder(Settings settings, Func<string, Task<string>> download)
        {
            this.settings = settings;
            this.download = download;
            timeout.Tick += OnTimeout;
        }

        public void Check(DateTimeOffset now)
        {
            if (!settings.AutoLocation)
            {
                StopWatching();
                lastPlace = null;
                CheckAgain();
            }
            else if (watcher == null && (now - lastCheck).Duration() >= interval)
            {
                lastCheck = now;
                StartWatching();
            }
        }

        public void CheckAgain()
        {
            lastCheck = DateTimeOffset.MinValue;
        }

        public async Task HandlePlaceAsync(GeoCoordinate place)
        {
            if (lastPlace != null && place.GetDistanceTo(lastPlace) <= FiveKilometers)
            {
                interval = NormalInterval;
                return;
            }

            try
            {
                City city = MatchCity(await download(BuildUrl(place)));

                if (!settings.AutoLocation)
                {
                    return;
                }

                lastPlace = place;
                interval = NormalInterval;

                if (city == null)
                {
                    ReportFailure("Lokasi di luar daftar kota Kemenag");
                    return;
                }

                settings.CityId = city.Id;
                LogOnce("Lokasi: " + city.Name);
                CityFound?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception e)
            {
                interval = RetryInterval;
                ReportFailure("Nama kota gagal dicari: " + e.Message);
            }
        }

        public static string BuildUrl(GeoCoordinate place)
        {
            // Dua desimal kira-kira 1 km, jadi posisi persis tidak terkirim
            string latitude = place.Latitude.ToString("0.00", CultureInfo.InvariantCulture);
            string longitude = place.Longitude.ToString("0.00", CultureInfo.InvariantCulture);

            return ServiceUrl
                + "?latitude="
                + latitude
                + "&longitude="
                + longitude
                + "&localityLanguage=id";
        }

        public static bool IsPreciseEnough(GeoCoordinate place)
        {
            return !place.IsUnknown && !(place.HorizontalAccuracy > FiveKilometers);
        }

        public static City MatchCity(string json)
        {
            Response response = Deserialize(json);

            if (response.Country != "ID")
            {
                return null;
            }

            foreach (Area area in response.LocalityInfo.Areas.OrderByDescending(d => d.Order))
            {
                City city = CityList.All.FirstOrDefault(k => k.WikidataId == area.WikidataId);

                if (city != null && city.WikidataId != "")
                {
                    return city;
                }
            }

            return CityList.All.FirstOrDefault(city => city.Name == "Kota " + response.City);
        }

        public void Dispose()
        {
            StopWatching();
            timeout.Dispose();
        }

        private void StartWatching()
        {
            watcher = new GeoCoordinateWatcher(GeoPositionAccuracy.Default);
            watcher.PositionChanged += OnPositionChanged;
            timeout.Start();
            watcher.Start();
        }

        private void StopWatching()
        {
            timeout.Stop();
            watcher?.Dispose();
            watcher = null;
        }

        private async void OnPositionChanged(
            object sender,
            GeoPositionChangedEventArgs<GeoCoordinate> e
        )
        {
            if (sender == watcher && IsPreciseEnough(e.Position.Location))
            {
                StopWatching();
                await HandlePlaceAsync(e.Position.Location);
            }
        }

        private void OnTimeout(object sender, EventArgs e)
        {
            StopWatching();
            interval = RetryInterval;
            ReportFailure("Lokasi laptop tidak didapat dalam 60 detik");
        }

        private void ReportFailure(string reason)
        {
            LogOnce(reason);
            Failed?.Invoke(this, EventArgs.Empty);
        }

        private void LogOnce(string message)
        {
            if (message != lastMessage)
            {
                Log.Write(message);
                lastMessage = message;
            }
        }

        private static Response Deserialize(string json)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(
                typeof(Response)
            );

            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (Response)serializer.ReadObject(stream);
            }
        }

        [DataContract]
        private class Response
        {
            [DataMember(Name = "countryCode")]
            public string Country { get; set; }

            [DataMember(Name = "city")]
            public string City { get; set; }

            [DataMember(Name = "localityInfo")]
            public LocalityInfo LocalityInfo { get; set; }
        }

        [DataContract]
        private class LocalityInfo
        {
            [DataMember(Name = "administrative")]
            public List<Area> Areas { get; set; }
        }

        [DataContract]
        private class Area
        {
            [DataMember(Name = "wikidataId")]
            public string WikidataId { get; set; }

            [DataMember(Name = "order")]
            public int Order { get; set; }
        }
    }
}
