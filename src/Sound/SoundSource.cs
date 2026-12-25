using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace PengingatSholat
{
    public class SoundSource : ISampleProvider, IDisposable
    {
        private readonly object gate = new object();
        private readonly Mp3FileReaderBase reader;
        private readonly VolumeSampleProvider output;
        private float level;
        private bool isMuted;
        private bool isClosed;

        public SoundSource(string path, int volume)
        {
            reader = new Mp3FileReaderBase(path, format => new AcmMp3FrameDecompressor(format));
            level = volume / 100f;
            output = new VolumeSampleProvider(reader.ToSampleProvider()) { Volume = level };
            Duration = reader.TotalTime;
        }

        public TimeSpan Duration { get; }

        public bool IsMuted
        {
            get { return isMuted; }
            set
            {
                isMuted = value;
                output.Volume = isMuted ? 0 : level;
            }
        }

        public void SetVolume(int volume)
        {
            level = volume / 100f;
            output.Volume = isMuted ? 0 : level;
        }

        public WaveFormat WaveFormat
        {
            get { return output.WaveFormat; }
        }

        public TimeSpan Position
        {
            get
            {
                lock (gate)
                {
                    return isClosed ? TimeSpan.Zero : reader.CurrentTime;
                }
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            lock (gate)
            {
                return isClosed ? 0 : output.Read(buffer, offset, count);
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                isClosed = true;
                reader.Dispose();
            }
        }
    }
}
