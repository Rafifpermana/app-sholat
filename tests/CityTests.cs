using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace PengingatSholat.Tests
{
    public class CityTests
    {
        private const string LongName = "Kab. Kepulauan Siau Tagulandang Biaro";

        [Fact]
        public void CityList_CompleteWithoutDuplicates()
        {
            Assert.Equal(517, CityList.All.Count);
            Assert.Equal(517, CityList.All.Select(city => city.Id).Distinct().Count());
            Assert.All(CityList.All, city => Assert.InRange(city.UtcOffset.TotalHours, 7, 9));
            Assert.All(CityList.All, city => Assert.InRange(city.Latitude, -11.1, 6.1));
            Assert.All(CityList.All, city => Assert.InRange(city.Longitude, 95, 141.1));
        }

        [Theory]
        [InlineData("1301", "Kota Jakarta", "Jakarta", 7)]
        [InlineData("2622", "Kota Makassar", "Makassar", 8)]
        [InlineData("3329", "Kota Jayapura", "Jayapura", 9)]
        [InlineData("1204", "Kab. Bogor", "Kab. Bogor", 7)]
        public void Find_NameAndOffsetAreCorrect(
            string id,
            string name,
            string shortName,
            int hours
        )
        {
            City city = CityList.Find(id);

            Assert.Equal(name, city.Name);
            Assert.Equal(shortName, city.ShortName);
            Assert.Equal(TimeSpan.FromHours(hours), city.UtcOffset);
        }

        [Theory]
        [InlineData("ngawur")]
        [InlineData("")]
        [InlineData(null)]
        public void Find_UnknownId_UsesJakarta(string id)
        {
            Assert.Equal("1301", CityList.Find(id).Id);
        }

        [Fact]
        public void Search_IgnoresCaseAndSpaces()
        {
            IEnumerable<string> result = CityList.Search("  BANDUNG ").Select(city => city.Name);

            Assert.Equal(new[] { "Kab. Bandung", "Kota Bandung", "Kab. Bandung Barat" }, result);
            Assert.Equal(517, CityList.Search("").Count);
            Assert.Empty(CityList.Search("tidak ada"));
        }

        [Fact]
        public void Settings_SavesCity()
        {
            string path = Path.Combine(Path.GetTempPath(), "uji-" + Guid.NewGuid() + ".txt");
            Assert.Equal("Jakarta", new Settings().City.ShortName);

            new Settings { CityId = "2622" }.Save(path);
            Settings result = Settings.Load(path);
            File.Delete(path);

            Assert.Equal("Makassar", result.City.ShortName);
        }

        [Fact]
        public void CityPicker_ListNarrowsWhileTyping()
        {
            using (CityPickerForm window = new CityPickerForm(CityList.Find("2622")))
            {
                Assert.Equal("Kota Makassar", window.SelectedCity.Name);

                window.Filter("surabaya");
                Assert.Equal("Kota Surabaya", window.SelectedCity.Name);

                window.Filter("tidak ada");
                Assert.Null(window.SelectedCity);
            }
        }

        [Fact]
        public void CityPicker_ListShowsCityNames()
        {
            using (CityPickerForm window = new CityPickerForm(CityList.Find("2622")))
            {
                ListBox list = window
                    .Controls.OfType<Panel>()
                    .Single()
                    .Controls.OfType<ListBox>()
                    .Single();

                Assert.Equal("Kota Makassar", list.GetItemText(list.SelectedItem));
            }
        }

        [Fact]
        public void LongCityName_DoesNotTouchWave()
        {
            IslandContent content = CreateContent(IslandShape.Adhan);

            using (Bitmap image = IslandPainter.DrawContent(content, 1))
            {
                Assert.True(IsEmpty(image, new Rectangle(326, 60, 50, 26)));
                Assert.False(IsEmpty(image, new Rectangle(96, 60, 200, 26)));
            }
        }

        [Fact]
        public void LongCityName_DoesNotTouchRemainingTime()
        {
            using (Bitmap image = IslandPainter.DrawContent(CreateContent(IslandShape.Schedule), 1))
            {
                Assert.True(IsEmpty(image, new Rectangle(270, 28, 60, 24)));
            }
        }

        private static IslandContent CreateContent(IslandShape shape)
        {
            DaySchedule day = LocalCalculator.Calculate(
                new DateTime(2026, 12, 25),
                2.7,
                125.4,
                TimeSpan.FromHours(8)
            );
            PrayerTime maghrib = new PrayerTime
            {
                Prayer = Prayer.Maghrib,
                Time = day.TimeOf(Prayer.Maghrib),
                Day = day,
            };

            return new IslandContent
            {
                Shape = shape,
                Next = maghrib,
                Target = maghrib,
                Now = maghrib.Time.AddMinutes(-5),
                City = LongName,
            };
        }

        private static bool IsEmpty(Bitmap image, Rectangle area)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top; y < area.Bottom; y++)
                {
                    if (image.GetPixel(x, y).A > 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
