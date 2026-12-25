# PitchTap for Windows

A tray app that shifts the pitch of one app's audio, or all of it, without changing the tempo. No driver, no virtual audio cable, no SDK. Needs 64-bit Windows 11.

## Install

Download the installer and follow the steps in the [main README](../README.md#windows). You don't need anything from this folder to use PitchTap.

## Build it yourself

You need a 64-bit PC with Windows 11.

1. Install [Zig](https://ziglang.org), which compiles the pitch-shifting library, then open a new terminal:

   ```powershell
   winget install -e --id zig.zig
   ```

2. Download this repository (**Code › Download ZIP** on GitHub, then extract it) and open a terminal in its folder.
3. Build:

   ```powershell
   powershell -ExecutionPolicy Bypass -File windows\build.ps1
   ```

`PitchTap.exe` is now in `windows\build`, together with the files it needs. The rest comes with Windows: no Visual Studio or SDK.

- **To make the installer too,** install Inno Setup first: `winget install -e --id JRSoftware.InnoSetup`.
- **To test your build,** quit PitchTap, stop any other sound, and add `-SelfTest` to the build command. It plays a quiet tone and checks what reaches the speakers.

## Updates

PitchTap checks for a new version once a day with [WinSparkle](https://github.com/vslavik/winsparkle), and only installs updates signed by the project.

## How it works

Windows has no equivalent of the Mac's muting process tap. Muting an app also silences the capture of it.

1. PitchTap turns the source app's **channel volumes** down to -100 dB. Volume Mixer's slider is a different control and keeps working.
2. It captures the app with WASAPI process loopback. The capture is floating point, so amplifying it by 100 dB gives back the original exactly.
3. Signalsmith Stretch (the same code as the Mac app) shifts it, and PitchTap plays it on the default output.

Safety:
- Captured audio above +6 dBFS is dropped, so a stream that hasn't been turned down yet is never amplified.
- Windows remembers channel volumes per app. PitchTap restores them when switched off or quit, at the next start, and through a watchdog process if it's killed. Apps that closed while lowered are fixed in the registry. Only values equal to PitchTap's own -100 dB marker are touched.
- Driver "audio enhancements" would apply twice to the copy, so PitchTap measures their gain with a -74 dB tone at start and divides it out.

PitchTap restarts itself once at launch so that no app is its parent; otherwise capturing that app would capture PitchTap too. `PitchTap.exe --bench out.txt 180` measures pitch, delay and dropouts.

## Differences from the Mac app

- Reset is **Ctrl+Alt+Home** (Ctrl+Alt+0 types `}` on German keyboards).
- Not code-signed (SmartScreen warns on a download).
- Windows system sounds aren't shifted.
- A little more delay: about 0.2 s, against about 0.15 s on the Mac.
- No app icons in the Source list, and the shift amount shows in the tray tooltip, not beside the icon.
- If the PC loses power or both PitchTap processes are killed while shifting, the app stays silent until PitchTap starts again.
- Audio enhancements that equalise (not just boost) colour the sound slightly: a few dB across the range.
