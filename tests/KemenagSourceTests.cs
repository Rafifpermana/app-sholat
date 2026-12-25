using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

// Folder catatan dipakai bersama, jadi uji dijalankan bergantian
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PengingatSholat.Tests
{
    public class KemenagSourceTests : IDisposable
    {
        private static readonly TimeSpan Wib = TimeSpan.FromHours(7);
        private static readonly DateTime January15 = new DateTime(2027, 1, 15);

        private readonly string sample = File.ReadAllText("Samples/jakarta-2027-01.json");
        private readonly string folder = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid());

        public KemenagSourceTests()
        {
            Log.Folder = folder;
        }

        public void Dispose()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Parse_FullMonth()
        {
            List<DaySchedule> result = KemenagSource.Parse(sample, 2027, 1, Wib);

            Assert.Equal(31, result.Count);
            Assert.Equal(new DateTime(2027, 1, 1), result[0].Date);
            Assert.Equal(new TimeSpan(4, 19, 0), result[0].Subuh);
            Assert.Equal(new TimeSpan(5, 38, 0), result[0].Sunrise);
            Assert.Equal(new TimeSpan(18, 13, 0), result[0].Maghrib);
        }

        [Theory]
        [InlineData("")]
        [InlineData("<html>Sedang perbaikan</html>")]
        [InlineData("{\"status\":false}")]
        public void Parse_BrokenResponse_IsRejected(string response)
        {
            Assert.Throws<FormatException>(() => KemenagSource.Parse(response, 2027, 1, Wib));
        }

        [Fact]
        public void Parse_OneDayMissing_IsRejected()
        {
            int secondDay = sample.IndexOf("{\"tanggal\":\"Sabtu, 02/01/2027\"");
            int thirdDay = sample.IndexOf("{\"tanggal\":\"Minggu, 03/01/2027\"");
            string incomplete = sample.Remove(secondDay, thirdDay - secondDay);

            Assert.Throws<FormatException>(() => KemenagSource.Parse(incomplete, 2027, 1, Wib));
        }

        [Fact]
        public async Task Fetch_Offline_UsesSavedFile()
        {
            KemenagSource online = new KemenagSource(folder, url =>
                Task.FromResult(url.EndsWith("/1301/2027/01") ? sample : "<html></html>")
            );
            await online.FetchAsync("1301", Wib, January15);

            KemenagSource offline = new KemenagSource(folder, url =>
                throw new InvalidOperationException("tidak ada internet")
            );
            List<DaySchedule> result = await offline.FetchAsync("1301", Wib, January15);

            Assert.Equal(31, result.Count);
        }

        [Fact]
        public async Task Fetch_ErrorPage_IsNotSaved()
        {
            KemenagSource source = new KemenagSource(folder, url =>
                Task.FromResult("<html>Sedang perbaikan</html>")
            );

            List<DaySchedule> result = await source.FetchAsync("1301", Wib, January15);

            Assert.Empty(result);
            Assert.Empty(Directory.GetFiles(folder, "jadwal-*"));
        }
    }
}
