<p align="center">
  <img src="assets/logo.png" width="160" alt="PitchTap logo: a music note whose stem becomes a tuning fork">
</p>

<h1 align="center">PitchTap</h1>

<p align="center">
  <b>Change the pitch of any song on your Mac or Windows PC. Same tempo.</b><br>
  Live, for Spotify, Apple Music, YouTube, a video call, or your whole computer.<br>
  <a href="https://gkudva96.github.io/pitchtap/">Website</a> · <a href="https://github.com/gkudva96/pitchtap/releases/latest">Download for Mac</a> · <a href="https://github.com/gkudva96/pitchtap/releases/tag/win-v0.1.0">Download for Windows</a>
</p>

<p align="center">
  🔒 <b>Private by design.</b> Your audio is processed on your own computer as it plays.<br>
  Nothing is recorded, saved or sent anywhere. No account, no tracking.
</p>

---

## ✨ What it does

PitchTap is a free, open-source **pitch shifter and key changer for macOS and Windows**. It sits quietly in your menu bar (on Windows, the system tray): turn it on, pick what you want to hear, and slide the pitch up or down. The music stays at the same tempo; only the key changes.

- 🎤 **Sing along or karaoke in your range.** Drop a song two semitones so the chorus fits your voice.
- 🎸 **Play along with recordings.** Transpose a song to a key you know, or match it to your instrument's tuning.
- 🎧 **Just for fun.** Hear a song an octave lower, or retune to A = 432 Hz.

<p align="center">
  <img src="assets/menu.png" width="340" alt="PitchTap menu: switched on and shifting Spotify, key −3 (a minor 3rd down) with standard tuning, Original and Shifted buttons, and a settings gear">
</p>

> **What's a semitone?** It's one key on a piano. **+1** moves everything up one key, **+12** a whole octave. **Cents** are for fine tuning: 100 cents make one semitone.

**You need:** a Mac with Apple silicon (M1 or later) running macOS 14.4 (Sonoma) or newer, or a 64-bit PC with Windows 11. PitchTap works with any app that plays sound, browsers included.

---

## ⬇️ Download

### Mac

1. Download **PitchTap.zip** from the [latest release](https://github.com/gkudva96/pitchtap/releases/latest), open it, and drag **PitchTap** into your Applications folder.
2. Double-click PitchTap. Because it isn't signed with a paid Apple developer certificate, macOS says it can't verify it. This is expected: click **Done**, not Move to Trash.

   <img src="assets/gatekeeper-warning.png" width="260" alt="macOS warning: “PitchTap” Not Opened. Apple could not verify “PitchTap” is free of malware. Buttons: Move to Trash, Done">

3. Open System Settings › **Privacy & Security** and scroll down to **Security**. Next to *“PitchTap” was blocked to protect your Mac*, click **Open Anyway**. Confirm with your password or Touch ID, then click **Open Anyway** again. You only do this once.

**Updates install themselves (from 0.4.0 on).** PitchTap checks once a day. When a new version is out, it shows what's new with an **Install Update** button, and you don't repeat the steps above. You can also choose **Check for Updates…** from the ⚙︎ menu. Coming from 0.3.0 or earlier? Download 0.4.0 once by hand; macOS will ask for the audio permission one more time.

### Windows

1. Download **PitchTap-Setup.exe** from the [Windows release](https://github.com/gkudva96/pitchtap/releases/tag/win-v0.1.0) and open it.
2. Because it isn't signed with a paid certificate, Windows may say *Windows protected your PC*. This is expected: click **More info**, then **Run anyway**.
3. Follow the installer. It doesn't need an administrator password, and PitchTap opens when it's done.

**Updates:** PitchTap checks once a day and offers to install a new version. You can also choose **Check for updates…** from the ⚙ menu.

Prefer to build it yourself? See [For developers](#-for-developers).

---

## 🚀 Get started

### Mac

1. **Find it in your menu bar.** PitchTap has no Dock icon; the first time you open it, a welcome window shows where to look. It lives at the top-right of your screen:

   <p>
     <picture>
       <source media="(prefers-color-scheme: dark)" srcset="assets/menubar-dark.png">
       <img src="assets/menubar-light.png" width="240" alt="Menu bar icon: off, and on at +3 semitones">
     </picture>
   </p>

   | Icon | Meaning |
   |---|---|
   | Note and fork | PitchTap is **off**; audio plays normally |
   | With little sound waves | PitchTap is **on** and shifting |
   | `+3`, `−2`, `+0.25`… | How far the pitch is shifted, in semitones |

2. **Allow audio access once.** The first time you switch PitchTap on, macOS asks whether PitchTap may record system audio. Click **Allow**. "Recording" is just Apple's name for letting one app hear another app's sound; PitchTap uses it only to tap the audio and shift its pitch as it plays. Nothing is recorded, saved or sent anywhere.

### Windows

Look for the gold note in the system tray, at the bottom-right of your screen. It may be behind the **^** arrow; drag it onto the taskbar to keep it in view. Click it to open the controls. Windows doesn't ask for any permission.

---

## 🎚️ Using PitchTap

Click the menu-bar or tray icon to open the controls. They're nearly the same on both; the table describes the Mac app.

| Control | What it does |
|---|---|
| **Switch** (top right) | Turns PitchTap on or off. Off means everything sounds normal again, instantly. The coloured dot shows the status: green shifting, orange waiting, grey off. |
| **Source** | What to shift: **All system audio**, or a single app, shown with its icon. The list fills in by itself with every app currently using sound, and **♪** marks the ones playing right now. |
| **Key** | **−** / **+** or the slider: −12 to +12 semitones, each one piano key. Underneath, the change in musical terms (*Whole step down*); click the **ⓘ** for the capo fret (or retuning) that lets guitar, ukulele and other fretted players use the original chord shapes. **↺** resets to the original key. |
| **Original \| Shifted** | Flip to the original key and back, instantly, for a quick before/after. |
| **Tuning** | **Standard (A = 440 Hz)**, **A = 432 Hz**, or **From A = 442 Hz to 440** for recordings tuned a little sharp. Shows *Custom* when you set Fine tune yourself. |
| **▸ Fine tune** | Opens a −50 to +50 cents slider, for in-between tunings. |
| **⚙︎ menu** | Launch at login, Check for Updates…, Keyboard Shortcuts, Show Welcome and Quit. |

### ⌨️ Shortcuts (work from any app)

| Mac | Windows | Action |
|---|---|---|
| <kbd>⌃ Control</kbd> <kbd>⌥ Option</kbd> <kbd>↑</kbd> | <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd> | Up one semitone (also turns PitchTap on) |
| <kbd>⌃ Control</kbd> <kbd>⌥ Option</kbd> <kbd>↓</kbd> | <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↓</kbd> | Down one semitone |
| <kbd>⌃ Control</kbd> <kbd>⌥ Option</kbd> <kbd>B</kbd> | <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>B</kbd> | Original / Shifted |
| <kbd>⌃ Control</kbd> <kbd>⌥ Option</kbd> <kbd>0</kbd> | <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>Home</kbd> | Reset to normal pitch |

### 🎯 Handy settings

| I want to… | Key | Fine tune |
|---|---|---|
| Make a song easier to sing (lower) | −1 to −3 | 0 |
| Hear it an octave down / up | −12 / +12 | 0 |
| Retune to A = 432 Hz | 0 | Tuning › A = 432 Hz |
| Match a guitar tuned half a step down | −1 | 0 |

### 🎛️ Choosing a source

- **One app** (e.g. *Spotify*) shifts only that app. Everything else, like notifications or a video call, sounds normal. PitchTap remembers your choice: if the app is closed, it waits and starts shifting the moment the app plays again.
- **All system audio** shifts everything your computer plays. On a Mac that includes alert sounds; on Windows, system sounds stay as they are.
- Browsers show up as one entry (e.g. *Safari*) even though they use several background processes for sound.

### 💬 What the status line means

| Message | What's going on |
|---|---|
| *Off — audio plays normally* | PitchTap isn't touching anything. |
| *Shifting Spotify → MacBook Pro Speakers* | All good: that source is being shifted and played on that device. |
| *Waiting for Spotify to play audio…* | The chosen app is closed or hasn't made a sound yet. Press play. |
| *Nothing playing from …* | PitchTap is ready, but no sound is coming in. See troubleshooting below. |

If you enjoy PitchTap, a ⭐ on GitHub helps other people find it.

---

## ❓ FAQ

<details>
<summary><b>How do I change the pitch of a song on Spotify?</b></summary>

Open PitchTap from the menu bar or system tray, choose **Spotify** as the source, and press **−** or **+**. Each step is one semitone (musicians: that changes the key), and Spotify keeps playing at its normal speed. The same works for Apple Music, YouTube in any browser, or any other app.
</details>

<details>
<summary><b>Can I change the pitch without changing the tempo?</b></summary>

Yes, that's all PitchTap does: up to an octave either way (±12 semitones, plus ±50 cents for fine tuning), with the speed unchanged.
</details>

<details>
<summary><b>Which apps does it work with?</b></summary>

Any app that plays sound, or all system audio at once. See [Choosing a source](#%EF%B8%8F-choosing-a-source).
</details>

<details>
<summary><b>Which computers does it run on?</b></summary>

**Mac:** Macs with Apple silicon (M1 or newer) on macOS 14.4 or later. 14.4 is the version that added the audio taps PitchTap is built on. Intel Macs aren't supported yet.

**Windows:** 64-bit PCs with Windows 11.
</details>

<details>
<summary><b>Does it record or upload my audio?</b></summary>

No. macOS calls the permission "audio recording" because that's how Apple names access to another app's sound, but PitchTap uses it only to tap the audio: the sound goes in, is shifted on your computer, and plays straight back out. It's never saved to disk or sent to any server. The only thing PitchTap fetches from the internet is its update check.
</details>

<details>
<summary><b>Is it free?</b></summary>

Yes. PitchTap is open source under the [GPL-3.0](LICENSE), with no ads, account or in-app purchases, and it [updates itself](#%EF%B8%8F-download).
</details>

---

## 🛠️ Troubleshooting

<details>
<summary><b>I don't see "Open Anyway"</b></summary>

macOS only shows it for about an hour after the warning. Double-click PitchTap again, click **Done**, then go back to System Settings › Privacy & Security.
</details>

<details>
<summary><b>Windows won't let me open the installer</b></summary>

If there's no **Run anyway** button, Smart App Control may be blocking it, as it does with many apps that aren't signed. It has no exception for a single app, so PitchTap can't be installed while it's on.
</details>

<details>
<summary><b>I switched it on but hear nothing</b></summary>

**On a Mac:** open System Settings › Privacy & Security › **Screen & System Audio Recording**, make sure **PitchTap** is switched on, then switch PitchTap off and on again from its menu.

**On Windows:** check that the right app is chosen under **Source**, then switch PitchTap off and on again.
</details>

<details>
<summary><b>macOS asks for audio permission again after I rebuilt the app</b></summary>

That's expected. Each build gets a new local signature, so macOS treats it as a new app. Click **Allow** again. If PitchTap still hears nothing, remove the old **PitchTap** entry in System Settings › Privacy & Security › **Screen & System Audio Recording**, then switch PitchTap on again.
</details>

<details>
<summary><b>My app isn't in the Source list</b></summary>

Apps appear once they start using sound. Press play in the app, then reopen the menu.
</details>

<details>
<summary><b>I switched from speakers to headphones</b></summary>

Nothing to do. PitchTap follows your current output device automatically.
</details>

<details>
<summary><b>The sound is slightly behind the picture in videos</b></summary>

PitchTap needs about 0.15 s to shift the sound on a Mac, and about 0.2 s on Windows. It's unnoticeable for music, but you may spot it as lip-sync on close-ups.
</details>

<details>
<summary><b>How do I get normal sound back?</b></summary>

Flip the **Pitch shift** switch off, press <kbd>⌃</kbd><kbd>⌥</kbd><kbd>0</kbd> (Windows: <kbd>Ctrl</kbd><kbd>Alt</kbd><kbd>Home</kbd>) for zero shift, or quit PitchTap. If PitchTap ever crashes, the original audio comes back automatically. If a Windows PC loses power while PitchTap is shifting, the app may stay silent until you open PitchTap again.
</details>

<details>
<summary><b>Does it work with Spotify's encrypted music?</b></summary>

Yes. PitchTap never touches the music files. It only adjusts the sound after the app has already played it, the same sound your speakers would get.
</details>

---

## 🔍 How it works

```
 Your app ──sound──▶ PitchTap ──shifted sound──▶ speakers / headphones
   (its direct sound is muted while PitchTap is on)
```

1. **Listen in.** PitchTap takes a copy of one app's audio (or all audio). The original is muted (on Windows, turned down until you can't hear it), so you don't hear it twice.
2. **Shift.** The audio is cut into tiny overlapping slices, each slice is moved up or down in pitch, and they're blended back together. The notes change; the tempo doesn't.
3. **Play.** The result goes straight to your speakers, about 0.15 s behind the original (0.2 s on Windows).

---

## 👩‍💻 For developers

**Windows:** see [windows/README.md](windows/README.md). The rest of this section is about the Mac app.

**Build from source:** install Apple's free command-line tools once (`xcode-select --install`), then run `mac/build-app.sh`. It creates `mac/.build/PitchTap.app` (a hidden folder; `open mac/.build` shows it in Finder), which you can drag into Applications. Apps you build yourself open without the "Open Anyway" step.

```
pitchtap/
├── mac/      PitchTap menu-bar app (Swift + C/C++, SwiftPM; no Xcode project needed)
├── windows/  PitchTap tray app (C# + C++; no Visual Studio needed)
├── design/   Logo sources and the icon build script
└── assets/   Images used in this README
```

| Task | Command |
|---|---|
| Build the app | `mac/build-app.sh` |
| Offline DSP self-test (pitch, tempo, delay) | `mac/.build/PitchTap.app/Contents/MacOS/PitchTap --selftest` |
| Live capture probe | `open -W mac/.build/PitchTap.app --args --probe 8 /tmp/probe.txt system` (or a bundle ID such as `com.spotify.client`) |
| Make a release zip and its appcast entry | `mac/release.sh` (needs the signing certificate and Sparkle key) |
| Regenerate icons from the logo | `design/build-icons.sh`, then `mac/build-app.sh` |

**Under the hood**
- **Capture:** a Core Audio process tap (macOS 14.4+) on one app or all system audio, excluding PitchTap's own output.
- **Pitch shifting:** [Signalsmith Stretch](https://signalsmith-audio.co.uk/code/stretch/) (MIT), vendored in `mac/Sources/CStretch`.
- **Updates:** [Sparkle](https://sparkle-project.org) (MIT) reads `appcast.xml` in this repo; each zip is checked against an EdDSA signature.
- **Menu-bar icon:** drawn in code, in `mac/Sources/PitchTap/MenuBarIcon.swift`.

---

## 📄 Licence

PitchTap is free software under the [GNU General Public License v3.0](LICENSE): you can use, study, change and share it, and anything you share that's built on it must also be under GPL-3.0. The bundled Signalsmith Stretch library (`mac/Sources/CStretch/vendor`) and the Sparkle and WinSparkle update frameworks keep their own MIT licences.
