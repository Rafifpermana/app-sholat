using System;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace PengingatSholat
{
    public class ReminderApp : ApplicationContext
    {
        private readonly string settingsPath = Path.Combine(Log.Folder, "pengaturan.txt");
        private readonly Settings settings;
        private readonly KemenagSource source = new KemenagSource();
        private readonly History history = new History();
        private readonly IslandForm island = new IslandForm();
        private readonly TrayIcon tray = new TrayIcon();
        private readonly AdhanPlayer player = new AdhanPlayer();
        private readonly LocationFinder locationFinder;
        private readonly Timer timer = new Timer();
        private readonly Timer networkDelay = new Timer { Interval = 2000 };
        private readonly Timer closeDelay = new Timer();
        private readonly SynchronizationContext uiContext;

        private List<DaySchedule> schedule = new List<DaySchedule>();
        private DateTimeOffset lastLoad = DateTimeOffset.MinValue;
        private bool isLoading;
        private City scheduleCity;
        private bool alreadyAsked;
        private SettingsForm settingsWindow;
        private IslandShape shape;
        private PrayerTime target;
        private DateTimeOffset lastHandled;

        private City City
        {
            get { return settings.City; }
        }

        private TimeSpan UtcOffset
        {
            get { return City.UtcOffset; }
        }

        public ReminderApp()
        {
            settings = Settings.Load(settingsPath);
            shape = settings.ShowScheduleAtStart ? IslandShape.Schedule : IslandShape.Compact;

            locationFinder = new LocationFinder(settings);
            locationFinder.CityFound += OnCityFound;
            locationFinder.Failed += OnLocationFailed;
            tray.Clicked += OnTrayClicked;
            tray.CommandSelected += OnCommandSelected;
            island.ButtonClicked += OnButtonClicked;
            player.Finished += OnSoundFinished;
            timer.Tick += OnCheckNeeded;
            closeDelay.Tick += OnCloseDelayPassed;
            networkDelay.Tick += OnNetworkReady;

            uiContext = SynchronizationContext.Current;
            NetworkChange.NetworkAddressChanged += OnNetworkChanged;
            SystemEvents.PowerModeChanged += OnCheckNeeded;
            SystemEvents.SessionSwitch += OnCheckNeeded;
            SystemEvents.TimeChanged += OnCheckNeeded;

            lastHandled = history.Load() ?? AdhanRules.InitialLastHandled(DateTimeOffset.Now);
            Refresh();
        }

        private void Refresh()
        {
            DateTimeOffset now = DateTimeOffset.Now;
            ResetScheduleIfCityChanged();
            locationFinder.Check(now);

            if (!isLoading && PrayerClock.NeedsReload(now, lastLoad, schedule))
            {
                LoadSchedule(now);
            }

            DateTime today = now.ToOffset(UtcOffset).Date;
            List<DaySchedule> fullSchedule = settings.Apply(
                LocalCalculator.FillMissing(
                    schedule,
                    today,
                    City.Latitude,
                    City.Longitude,
                    UtcOffset
                )
            );
            PrayerTime next = PrayerClock.FindNext(now, fullSchedule);

            bool isMuted = settings.IsMuted(now);

            ApplyRules(now, fullSchedule);

            island.UpdateContent(
                new IslandContent
                {
                    Shape = shape,
                    Next = next,
                    Target = target,
                    Now = now,
                    City = City.ShortName,
                    IsAudible = player.IsAudible,
                    AlwaysVisible = settings.AlwaysVisible,
                    MutedUntil = isMuted ? settings.MutedUntil : null,
                }
            );
            tray.SetPrayer(
                next.Prayer,
                PrayerClock.TrayText(next, now) + (isMuted ? " (senyap)" : "")
            );
            tray.UpdateMenu(isMuted, settings.AlwaysVisible);

            TimeSpan interval =
                shape == IslandShape.Soon
                    ? PrayerClock.CountdownDelay(target.Time - now)
                    : PrayerClock.DelayToNextMinute(now);
            timer.Interval = (int)interval.TotalMilliseconds + 50;
            timer.Start();
        }

        private void ApplyRules(DateTimeOffset now, List<DaySchedule> fullSchedule)
        {
            lastHandled = AdhanRules.FixLastHandled(lastHandled, now);
            Decision decision = AdhanRules.Decide(now, lastHandled, fullSchedule, settings);

            if (decision.Shape == IslandShape.Adhan || decision.Shape == IslandShape.Missed)
            {
                lastHandled = decision.Target.Time;
                history.Save(lastHandled);
                Log.Write(PrayerClock.LogText(decision));
            }

            if (!AdhanRules.ShouldStay(shape, target, decision, now))
            {
                SetShape(decision.Shape, decision.Target);
            }

            if (decision.Sound == Sound.Adhan)
            {
                player.Play(decision.Target.Prayer, settings.Volume);
            }
            else if (decision.Sound == Sound.Short)
            {
                player.PlayShortSound();
            }
            else if (decision.Shape == IslandShape.Adhan)
            {
                CloseAfter(60);
            }
        }

        private void SetShape(IslandShape newShape, PrayerTime newTarget)
        {
            shape = newShape;
            target = newTarget;
            closeDelay.Stop();

            if (newShape != IslandShape.Adhan)
            {
                player.Stop();
            }
        }

        private void CloseAfter(int seconds)
        {
            closeDelay.Interval = seconds * 1000;
            closeDelay.Start();
        }

        private void ResetScheduleIfCityChanged()
        {
            if (scheduleCity != City)
            {
                scheduleCity = City;
                schedule = new List<DaySchedule>();
                lastLoad = DateTimeOffset.MinValue;
            }
        }

        private async void LoadSchedule(DateTimeOffset now)
        {
            isLoading = true;
            lastLoad = now;
            City requestedCity = City;
            DateTime today = now.ToOffset(requestedCity.UtcOffset).Date;
            List<DaySchedule> days = await source.FetchAsync(
                requestedCity.Id,
                requestedCity.UtcOffset,
                today
            );
            isLoading = false;

            if (requestedCity != City)
            {
                Refresh();
            }
            else if (days.Count > 0)
            {
                schedule = days;
                Refresh();
            }
        }

        private void SwitchTo(IslandShape newShape)
        {
            SetShape(newShape, target);
            Refresh();
        }

        private void TestAdhan()
        {
            SetShape(
                IslandShape.Adhan,
                new PrayerTime
                {
                    Prayer = Prayer.Maghrib,
                    Time = DateTimeOffset.Now.ToOffset(UtcOffset),
                }
            );
            player.Play(Prayer.Maghrib, settings.Volume);
            Refresh();
        }

        private void MuteUntil(DateTimeOffset? until)
        {
            settings.MutedUntil = until;
            settings.Save(settingsPath);
            player.SetMuted(until != null);
            Refresh();
        }

        private void OnCommandSelected(object sender, TrayCommand command)
        {
            DateTimeOffset now = DateTimeOffset.Now.ToOffset(UtcOffset);

            switch (command)
            {
                case TrayCommand.OpenSchedule:
                    SwitchTo(IslandShape.Schedule);
                    break;
                case TrayCommand.TestAdhan:
                    TestAdhan();
                    break;
                case TrayCommand.MuteOneHour:
                    MuteUntil(now.AddHours(1));
                    break;
                case TrayCommand.MuteTwoHours:
                    MuteUntil(now.AddHours(2));
                    break;
                case TrayCommand.MuteUntilTomorrow:
                    MuteUntil(new DateTimeOffset(now.Date.AddDays(1), UtcOffset));
                    break;
                case TrayCommand.Unmute:
                    MuteUntil(null);
                    break;
                case TrayCommand.AlwaysVisible:
                    settings.AlwaysVisible = !settings.AlwaysVisible;
                    settingsWindow?.RefreshValues();
                    settings.Save(settingsPath);
                    Refresh();
                    break;
                case TrayCommand.OpenSettings:
                    OpenSettings();
                    break;
                case TrayCommand.Exit:
                    ExitThread();
                    break;
            }
        }

        private void OpenSettings()
        {
            if (settingsWindow == null)
            {
                settingsWindow = new SettingsForm(settings, new AutoStart());
                settingsWindow.Changed += OnSettingsChanged;
                settingsWindow.TestClicked += (s, e) => TestAdhan();
                settingsWindow.FormClosed += (s, e) => settingsWindow = null;
                settingsWindow.Show();
            }

            settingsWindow.WindowState = FormWindowState.Normal;
            settingsWindow.Activate();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            settings.Save(settingsPath);
            player.SetVolume(settings.Volume);
            Refresh();
        }

        private void OnSoundFinished(object sender, EventArgs e)
        {
            CloseAfter(10);
            Refresh();
        }

        private void OnCloseDelayPassed(object sender, EventArgs e)
        {
            SwitchTo(IslandShape.Compact);
        }

        private void OnButtonClicked(object sender, IslandButton button)
        {
            SwitchTo(button == IslandButton.Open ? IslandShape.Schedule : IslandShape.Compact);

            if (button == IslandButton.Settings)
            {
                OpenSettings();
            }
        }

        private void OnTrayClicked(object sender, EventArgs e)
        {
            bool isLarge = shape == IslandShape.Schedule || shape == IslandShape.Adhan;
            SwitchTo(isLarge ? IslandShape.Compact : IslandShape.Schedule);
        }

        private void OnCheckNeeded(object sender, EventArgs e)
        {
            Refresh();
        }

        private void OnCityFound(object sender, EventArgs e)
        {
            settings.Save(settingsPath);
            settingsWindow?.RefreshValues();
            Refresh();
        }

        private void OnLocationFailed(object sender, EventArgs e)
        {
            if (!settings.IsCityKnown && !alreadyAsked)
            {
                alreadyAsked = true;
                OpenSettings();
            }
        }

        private void OnNetworkChanged(object sender, EventArgs e)
        {
            uiContext.Post(_ => StartNetworkDelay(), null);
        }

        private void StartNetworkDelay()
        {
            networkDelay.Stop();
            locationFinder.CheckAgain();
            networkDelay.Start();
        }

        private void OnNetworkReady(object sender, EventArgs e)
        {
            networkDelay.Stop();
            lastLoad = DateTimeOffset.MinValue;
            Refresh();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
                SystemEvents.PowerModeChanged -= OnCheckNeeded;
                SystemEvents.SessionSwitch -= OnCheckNeeded;
                SystemEvents.TimeChanged -= OnCheckNeeded;
                networkDelay.Dispose();
                closeDelay.Dispose();
                locationFinder.Dispose();
                settingsWindow?.Dispose();
                player.Dispose();
                timer.Dispose();
                tray.Dispose();
                island.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
