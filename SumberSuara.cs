using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace PengingatSholat
{
    public class SumberSuara : ISampleProvider, IDisposable
    {
        private readonly object kunci = new object();
        private readonly Mp3FileReaderBase pembaca;
        private readonly VolumeSampleProvider suara;
        private float keras;
        private bool senyap;
        private bool ditutup;

        public SumberSuara(string berkas, int volume)
        {
            pembaca = new Mp3FileReaderBase(berkas, format => new AcmMp3FrameDecompressor(format));
            keras = volume / 100f;
            suara = new VolumeSampleProvider(pembaca.ToSampleProvider()) { Volume = keras };
            Panjang = pembaca.TotalTime;
        }

        public TimeSpan Panjang { get; }

        public bool Senyap
        {
            get { return senyap; }
            set
            {
                senyap = value;
                suara.Volume = senyap ? 0 : keras;
            }
        }

        public void AturVolume(int volume)
        {
            keras = volume / 100f;
            suara.Volume = senyap ? 0 : keras;
        }

        public WaveFormat WaveFormat
        {
            get { return suara.WaveFormat; }
        }

        public TimeSpan Posisi
        {
            get
            {
                lock (kunci)
                {
                    return ditutup ? TimeSpan.Zero : pembaca.CurrentTime;
                }
            }
        }

        public int Read(float[] wadah, int mulai, int jumlah)
        {
            lock (kunci)
            {
                return ditutup ? 0 : suara.Read(wadah, mulai, jumlah);
            }
        }

        public void Dispose()
        {
            lock (kunci)
            {
                ditutup = true;
                pembaca.Dispose();
            }
        }
    }
}
