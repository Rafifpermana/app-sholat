using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace PengingatSholat.Tests
{
    public class LocationFinderTests : IDisposable
    {
        private static readonly GeoCoordinate Home = new GeoCoordinate(-6.3512, 107.0398);

        private readonly Settings settings = new Settings { CityId = "1301" };
        private readonly List<string> urls = new List<string>();
        private readonly string folder = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid());
        private readonly LocationFinder finder;
        private Func<Task<string>> respond;
        private int foundCount;
        private int failedCount;

        public LocationFinderTests()
        {
            Log.Folder = folder;
            finder = new LocationFinder(settings, url =>
            {
                urls.Add(url);
                return respond();
            });
            finder.CityFound += (s, e) => foundCount++;
            finder.Failed += (s, e) => failedCount++;
        }

        public void Dispose()
        {
            finder.Dispose();

            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Theory]
        [InlineData("Kab. Bekasi", "Setu")]
        [InlineData("Kab. Bogor", "Bogor")]
        [InlineData("Kota Bogor", "Bogor")]
        [InlineData("Kota Tangerang Selatan", "Tangerang Selatan")]
        [InlineData("Kota Jakarta", "Jakarta")]
        public void MatchCity_UsesIdNotName(string expected, string serviceName)
        {
            string json = CreateJson("ID", serviceName, WikidataIdOf(expected));

            Assert.Equal(expected, LocationFinder.MatchCity(json).Name);
        }

        [Fact]
        public void MatchCity_TwoAreas_PicksMostSpecific()
        {
            string json = CreateJson(
                "ID",
                "Yogyakarta",
                WikidataIdOf("Kota Yogyakarta"),
                WikidataIdOf("Kab. Sleman")
            );

            Assert.Equal("Kab. Sleman", LocationFinder.MatchCity(json).Name);
        }

        [Fact]
        public void MatchCity_UnknownId_UsesCityName()
        {
            Assert.Equal(
                "Kota Palangka Raya",
                LocationFinder.MatchCity(CreateJson("ID", "Palangka Raya", "Q3891")).Name
            );
        }

        [Theory]
        [InlineData("SG", "Singapura")]
        [InlineData("MY", "Bogor")]
        [InlineData("ID", "")]
        [InlineData("ID", "Setu")]
        public void MatchCity_NotInList_ReturnsNull(string country, string name)
        {
            Assert.Null(LocationFinder.MatchCity(CreateJson(country, name, "Q1")));
        }

        [Fact]
        public void BuildUrl_TwoDecimalsWithDot()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("id-ID");
            string result = LocationFinder.BuildUrl(new GeoCoordinate(-6.28765, 106.71832));
            CultureInfo.CurrentCulture = original;

            Assert.Contains("latitude=-6.29&longitude=106.72&", result);
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(5000, true)]
        [InlineData(25000, false)]
        public void IsPreciseEnough_RejectsRoughGuess(double accuracy, bool expected)
        {
            GeoCoordinate place = new GeoCoordinate(-6.2, 106.8) { HorizontalAccuracy = accuracy };

            Assert.Equal(expected, LocationFinder.IsPreciseEnough(place));
        }

        [Fact]
        public async Task HandlePlace_FarMoveChangesCity_NearMoveDoesNotAskAgain()
        {
            respond = () => Task.FromResult(CreateJson("ID", "Setu", WikidataIdOf("Kab. Bekasi")));
            await finder.HandlePlaceAsync(Home);

            Assert.Equal("Kab. Bekasi", settings.City.Name);
            Assert.Equal(1, foundCount);

            await finder.HandlePlaceAsync(new GeoCoordinate(-6.3812, 107.0398));
            Assert.Single(urls);

            respond = () =>
                Task.FromResult(CreateJson("ID", "Makassar", WikidataIdOf("Kota Makassar")));
            await finder.HandlePlaceAsync(new GeoCoordinate(-5.14, 119.43));
            Assert.Equal(2, urls.Count);
            Assert.Equal("Makassar", settings.City.ShortName);
        }

        [Fact]
        public async Task HandlePlace_Offline_KeepsCityThenRetries()
        {
            respond = () => Task.FromException<string>(new Exception("tidak ada internet"));
            await finder.HandlePlaceAsync(Home);

            Assert.Equal("1301", settings.CityId);
            Assert.Equal(1, failedCount);

            respond = () => Task.FromResult(CreateJson("ID", "Setu", WikidataIdOf("Kab. Bekasi")));
            await finder.HandlePlaceAsync(Home);
            Assert.Equal("Kab. Bekasi", settings.City.Name);
        }

        [Fact]
        public async Task HandlePlace_CityChosenWhileWaiting_KeepsThatChoice()
        {
            TaskCompletionSource<string> pending = new TaskCompletionSource<string>();
            respond = () => pending.Task;
            Task task = finder.HandlePlaceAsync(Home);

            settings.CityId = "2622";
            settings.AutoLocation = false;
            pending.SetResult(CreateJson("ID", "Setu", WikidataIdOf("Kab. Bekasi")));
            await task;

            Assert.Equal("2622", settings.CityId);
            Assert.Equal(0, foundCount);
        }

        [Fact]
        public void Settings_SavesAutoLocation()
        {
            string path = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid() + ".txt");
            Assert.True(new Settings().AutoLocation);
            Assert.False(new Settings().IsCityKnown);

            new Settings { CityId = "2622", AutoLocation = false }.Save(path);
            Settings result = Settings.Load(path);
            File.Delete(path);

            Assert.False(result.AutoLocation);
            Assert.True(result.IsCityKnown);
        }

        private static string WikidataIdOf(string name)
        {
            return CityList.All.Single(city => city.Name == name).WikidataId;
        }

        private static string CreateJson(string country, string name, params string[] ids)
        {
            IEnumerable<string> areas = ids.Select(
                (n, i) => "{\"wikidataId\":\"" + n + "\",\"order\":" + (i + 8) + "}"
            );

            return "{\"countryCode\":\""
                + country
                + "\",\"city\":\""
                + name
                + "\",\"localityInfo\":{\"administrative\":["
                + string.Join(",", areas.Reverse())
                + "]}}";
        }
    }
}
