using System;
using System.IO;
using System.Media;
using System.Windows.Forms;
using NAudio.Wave;

namespace PengingatSholat
{
    public class AdhanPlayer : IDisposable
    {
        private const int SilenceLimit = 30;

        private readonly Timer watchdog = new Timer { Interval = 1000 };
        private SoundSource source;
        private WaveOutEvent output;
        private TimeSpan lastPosition;
        private int silentSeconds;

        public event EventHandler Finished;

        public bool IsAudible
        {
            get { return source != null && !source.IsMuted; }
        }

        public AdhanPlayer()
        {
            watchdog.Tick += OnWatchdogTick;
        }

        public static string FilePath(Prayer prayer)
        {
            string name = prayer == Prayer.Subuh ? "adhan-subuh.mp3" : "adhan.mp3";

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", name);
        }

        public void Play(Prayer prayer, int volume)
        {
            Stop();

            try
            {
                source = new SoundSource(FilePath(prayer), volume);
            }
            catch (Exception e)
            {
                GiveUp("Suara adzan gagal dibuka: " + e.Message);
                return;
            }

            lastPosition = TimeSpan.Zero;
            silentSeconds = 0;
            Connect();
            watchdog.Start();
        }

        public void SetMuted(bool isMuted)
        {
            if (source != null)
            {
                source.IsMuted = isMuted;
            }
        }

        public void SetVolume(int volume)
        {
            source?.SetVolume(volume);
        }

        public void PlayShortSound()
        {
            SystemSounds.Exclamation.Play();
        }

        public void Stop()
        {
            watchdog.Stop();
            Disconnect();
            source?.Dispose();
            source = null;
        }

        public void Dispose()
        {
            Stop();
            watchdog.Dispose();
        }

        private void Connect()
        {
            Disconnect();

            try
            {
                output = new WaveOutEvent();
                output.PlaybackStopped += OnPlaybackStopped;
                output.Init(source, true);
                output.Play();
            }
            catch (Exception e)
            {
                Log.Write("Perangkat suara belum siap: " + e.Message);
                Disconnect();
            }
        }

        private void Disconnect()
        {
            WaveOutEvent oldOutput = output;
            output = null;
            oldOutput?.Dispose();
        }

        private void OnPlaybackStopped(object sender, StoppedEventArgs e)
        {
            if (sender != output)
            {
                return;
            }

            if (e.Exception == null)
            {
                Finish();
                return;
            }

            Log.Write("Perangkat suara terputus: " + e.Exception.Message);
            Disconnect();
        }

        private void OnWatchdogTick(object sender, EventArgs e)
        {
            TimeSpan position = source.Position;
            silentSeconds = position == lastPosition ? silentSeconds + 1 : 0;
            lastPosition = position;

            if (silentSeconds >= SilenceLimit)
            {
                GiveUp("Adzan dihentikan, tidak ada perangkat suara selama 30 detik");
            }
            else if (silentSeconds > 0 && silentSeconds % 3 == 0)
            {
                Connect();
            }
        }

        private void GiveUp(string reason)
        {
            Log.Write(reason);
            PlayShortSound();
            Finish();
        }

        private void Finish()
        {
            Stop();
            Finished?.Invoke(this, EventArgs.Empty);
        }
    }
}
