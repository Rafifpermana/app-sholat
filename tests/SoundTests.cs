using System;
using System.Linq;
using Xunit;

namespace PengingatSholat.Tests
{
    public class SoundTests
    {
        [Theory]
        [InlineData(Prayer.Subuh, "adhan-subuh.mp3")]
        [InlineData(Prayer.Maghrib, "adhan.mp3")]
        public void FilePath_SubuhHasItsOwnAdhan(Prayer prayer, string expected)
        {
            Assert.EndsWith(expected, AdhanPlayer.FilePath(prayer));
        }

        [Theory]
        [InlineData(Prayer.Subuh)]
        [InlineData(Prayer.Isya)]
        public void Adhan_IsReadableWithNormalLength(Prayer prayer)
        {
            using (SoundSource source = new SoundSource(AdhanPlayer.FilePath(prayer), 80))
            {
                Assert.InRange(source.Duration, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(4.5));
                Assert.True(Loudest(source) > 0.05f);
                Assert.True(source.Position > TimeSpan.FromSeconds(9));
            }
        }

        [Fact]
        public void Volume_HalfMeansHalfAsLoud()
        {
            using (SoundSource full = new SoundSource(AdhanPlayer.FilePath(Prayer.Isya), 100))
            using (SoundSource half = new SoundSource(AdhanPlayer.FilePath(Prayer.Isya), 50))
            {
                Assert.Equal(Loudest(full) / 2, Loudest(half), 3);
            }
        }

        [Fact]
        public void Read_AfterDispose_IsSilent()
        {
            SoundSource source = new SoundSource(AdhanPlayer.FilePath(Prayer.Isya), 80);
            source.Dispose();

            Assert.Equal(0, source.Read(new float[1000], 0, 1000));
        }

        [Fact]
        public void Muted_AdhanKeepsRunningThenIsHeardAgain()
        {
            using (SoundSource source = new SoundSource(AdhanPlayer.FilePath(Prayer.Isya), 80))
            {
                source.IsMuted = true;
                Assert.Equal(0f, Loudest(source));
                Assert.True(source.Position > TimeSpan.FromSeconds(9));

                source.IsMuted = false;
                Assert.True(Loudest(source) > 0.05f);
            }
        }

        private static float Loudest(SoundSource source)
        {
            float[] tenSeconds = new float[
                source.WaveFormat.SampleRate * source.WaveFormat.Channels * 10
            ];
            source.Read(tenSeconds, 0, tenSeconds.Length);

            return tenSeconds.Max(x => Math.Abs(x));
        }
    }
}
