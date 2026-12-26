# prayer-reminder-windows

Prayer Reminder is a small Windows app that shows the next prayer time at the top of your screen, in the style of Dynamic Island, and plays the adhan when the time comes. It is made for cities in Indonesia and uses the official Kemenag RI schedule. The app is in English, with Indonesian prayer and city names.

![Four views: next prayer, starting soon, adhan, and the schedule for the day](assets/island.png)

## Download and install

1. Download `PrayerReminder-Setup.exe` from the [Releases page](../../releases/latest).
2. Open the file. It is not digitally signed, so Windows may show a warning. If you trust the file, choose **More info**, then **Run anyway**.
3. Leave **Start with Windows** ticked if you want the app to start by itself, then click **Next**.

You need Windows 11, or Windows 10 version 1903 or later. Administrator rights are not needed.

## Features

- Shows the next prayer and the time remaining
- Reminds you 10 minutes before, then plays the adhan
- Finds your city from your laptop's location, or lets you choose from 517 cities and regencies in Indonesia
- Works offline with the saved schedule or its own calculation
- Lets you set each prayer to adhan, silent, or off, and adjust its time by up to 10 minutes
- Can be muted for 1 hour, 2 hours, or until tomorrow
- Hides the small view while another app is full screen

## How to use

The app has an icon near the clock. Left-click it to see the schedule for the day. Right-click it for the menu:

| Menu                  | What it does                                    |
| --------------------- | ----------------------------------------------- |
| Today's schedule      | Opens the schedule for the day                  |
| Test adhan            | Plays the adhan as a test                       |
| Mute                  | Mutes for 1 hour, 2 hours, or until tomorrow    |
| Unmute                | Turns the sound back on, shown only while muted |
| Always show on screen | Shows or hides the small view                   |
| Settings              | Opens the settings: city, prayers, and volume   |
| Exit                  | Closes the app                                  |

If the app cannot find your city, the settings window opens. Click **Change city** to choose it yourself.

To remove the app, close it with **Exit**, then uninstall it from the Windows Settings.

## Privacy

| Service                                      | What is sent                         | Why                           |
| -------------------------------------------- | ------------------------------------ | ----------------------------- |
| [myQuran](https://api.myquran.com)           | City number and month                | To get the Kemenag schedule   |
| [BigDataCloud](https://www.bigdatacloud.com) | Your position, rounded to about 1 km | To find the name of your city |

Your position is not sent if you turn off **Follow laptop location** in the settings. Settings, schedules, and the log are stored in `%LOCALAPPDATA%\PengingatSholat`, and stay there after you uninstall the app.

## Limitations

- The laptop must be awake. If it wakes up more than 5 minutes after a prayer time, you get a notification with a short sound instead of the adhan.
- Times the app calculates itself can differ from Kemenag by a few minutes.

## Build from source

You need the [.NET SDK 10](https://dotnet.microsoft.com/download), and [Inno Setup 7](https://jrsoftware.org/isdl.php) if you want to make the installer.

The adhan recordings are in `assets/sounds`. To use your own, replace them with MP3 files of the same names, each 1 to 4.5 minutes long:

| File                            | Used for                         |
| ------------------------------- | -------------------------------- |
| `assets/sounds/adhan-subuh.mp3` | Subuh                            |
| `assets/sounds/adhan.mp3`       | Dzuhur, Ashar, Maghrib, and Isya |

Run the app:

```bash
dotnet run
```

Run the tests:

```bash
dotnet test tests
```

To make the installer, build the app first:

```bash
dotnet build -c Release PengingatSholat.csproj
```

Then open `installer/PengingatSholat.iss` in Inno Setup and press **Ctrl+F9**. The result is `installer/Output/PrayerReminder-Setup.exe`.

### Folders

| Folder         | Contents                                            |
| -------------- | --------------------------------------------------- |
| `src/App`      | App startup, tray icon, and log                     |
| `src/Schedule` | Prayer schedule and the rules for playing the adhan |
| `src/Location` | City list and location search                       |
| `src/Settings` | Settings, their window, and starting with Windows   |
| `src/Island`   | The view at the top of the screen                   |
| `src/Sound`    | Adhan player                                        |
| `assets`       | Icon, city list, image, and adhan recordings        |
| `tests`        | All tests                                           |
| `installer`    | Installer script                                    |

## License

The code is under the [MIT license](LICENSE). The app uses [NAudio](https://github.com/naudio/NAudio) by Mark Heath, which is also under the MIT license.

The adhan recordings in `assets/sounds` are not covered by this license. The rights to them belong to their owners, so check before you reuse them.
