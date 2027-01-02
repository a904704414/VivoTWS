# VivoTWS · vivo Earbuds Assistant

[简体中文](README.md) · **English**　|　[Get the v0.2.2 preview](https://github.com/a904704414/VivoTWS/releases/tag/v0.2.2) · [Report an issue](https://github.com/a904704414/VivoTWS/issues)

Control **vivo TWS 4 Hi-Fi** earbuds directly from Windows. Open the case to check three battery levels, click the tray icon to change noise control, or adjust DeepX and spatial audio while you listen. VivoTWS uses the built-in Windows Bluetooth drivers and needs no phone or ADB. The app interface is in Simplified Chinese.

![Overview with earbud and case levels, ANC scenes and volume](docs/overview-3b20aa5d11.png)

## Get started

1. Download **[VivoTWS-Setup.exe](https://github.com/a904704414/VivoTWS/releases/download/v0.2.2/VivoTWS-Setup.exe)**. The installer is unsigned. Check its SHA-256 on the [release page](https://github.com/a904704414/VivoTWS/releases/tag/v0.2.2). Classic artwork is included.
2. Run the installer and approve the administrator prompt. The default location is `C:\Program Files\VivoTWS`. Setup adds a Start menu shortcut and offers a desktop shortcut and automatic startup at sign-in as optional tasks. Launch VivoTWS from Start.
3. Pair and connect your earbuds in Windows Bluetooth settings. Keep the name `vivo TWS 4 Hi-Fi`. Select **离线预览** (Offline preview) to try the controls without earbuds. Earbud and volume changes are simulated in preview. App preferences still apply to your PC.

**Moving from the portable build**　If sign-in startup was enabled, disable it in the old app before exiting from the tray. You can re-enable it during the first installation. Setup preserves other preferences and leaves your portable files in place. For future upgrades, exit from the tray and run the new installer.

## v0.2.2 · Case detection and removal animation

- **Two ways to detect a closed lid.** While the popup is visible with one earbud in the case, VivoTWS briefly queries the earbuds over the Bluetooth control channel. Two matching replies can confirm closure if the BLE advertisement was missed. Wearing an earbud alone does not trigger a close.
- **Removal before closure.** If you close the lid immediately after removing an earbud, the confirmed dock state tells VivoTWS which removal to show or finish first. Reopening the case cancels a queued closing animation.
- **Five-second fallback.** If neither channel confirms closure, the popup still times out five seconds after a confirmed movement. Silence alone does not signal a closed lid. Empty-case lid changes remain unreliable when both earbuds are out.

## Volume controls

The main window and quick panel could display the volume without changing it. With vivo TWS 4 Hi-Fi selected as the Windows default playback device, you can now use the plus and minus buttons, drag the slider or scroll over the volume control. If you see **选择耳机输出** (Select earbud output), check your default playback device.

## Case popup and quick settings

**Case popup.** The popup appears above the taskbar in the lower right of the monitor under the pointer. Taking out or returning either earbud restarts a five-second timer. Once closure is confirmed, the lid animation starts as soon as any pending removal finishes. Dismissing the popup keeps it hidden until the next opening. A dash means the case has not reported a valid level. Try putting the earbuds back and reopening the lid.

**Quick settings.** Single-click the tray icon for a temporary panel that dismisses on an outside click. Use **快捷设置** at the top right of the main window to keep the panel open. Double-click the tray icon for the main window or right-click to exit.

| Case animation | Tray controls |
| :---: | :---: |
| ![Lid opening, removal and return of each earbud](docs/case-e6e6932428.gif) | <img src="docs/quick-1eefd56b9c.png" width="300" alt="Noise control, sound presets and volume"> |

Choose **预览开盖** to play the demo. Click the battery rings during the demo to simulate removing or returning earbuds and closing the lid. During normal use, Bluetooth advertisements and short status checks drive the animation. These screenshots and the animation use sample data and a simulated backdrop. Glass effects depend on your desktop and Windows settings.

### Sound and gestures

| Sound effects | Gesture controls |
| :---: | :---: |
| ![DeepX and five illustrated spatial presets](docs/audio-8534d8537f.png) | ![Independent left and right gesture controls](docs/gestures-bc3f34991a.png) |

- **Noise control** supports automatic, light, normal and deep ANC, plus standard and voice-enhanced transparency. Deep ANC includes general, airplane, subway and bus scenes. The experimental balanced setting reads and writes successfully. Its acoustic effect remains unverified.
- **Sound and volume** includes five DeepX presets and five spatial scenes. The waveforms identify the presets. The low-latency switch is available, but actual game latency has not been measured. Drag the slider or scroll over it when these earbuds are the default output.
- **Gestures** can differ by ear. Assign previous track, next track or no action to double and triple presses. Set long-press mode cycles and swipe volume separately. Existing phone-specific assignments are preserved until you change them. Shared switches cover play/pause and call controls.
- **Refresh** now reads back individual settings when the phone changes them. Partial refreshes report how many values were received.

<details>
<summary>See the expanded tray controls</summary>

| Deep ANC | Voice enhancement | DeepX | Spatial audio |
| :---: | :---: | :---: | :---: |
| ![Airplane](docs/anc-a0382e36a7.png) | ![Transparency](docs/transparency-de4918ed5b.png) | ![DeepX](docs/deepx-ee59adc696.png) | ![Studio](docs/spatial-87a5163b2a.png) |

</details>

<details>
<summary>See dark mode, multipoint and preferences</summary>

| Dark mode | Multipoint |
| :---: | :---: |
| ![Dark overview](docs/dark-8974eaf023.png) | ![Example paired devices](docs/multipoint-4c26bb1c26.png) |
| **Startup and background** | **Battery and appearance** |
| ![Startup, tray and power settings](docs/startup-af932fc6bf.png) | ![Alerts, themes and materials](docs/alerts-d061650c6b.png) |

</details>

## Compatibility and limits

- Tested on Windows 11 x64 with .NET Framework 4.8 and a Bluetooth adapter supporting both Classic and BLE. The tested TWS 4 Hi-Fi advertises model ID 128 and runs firmware V2.60.1. Other models, including the standard TWS 4, and other firmware versions are unverified. Pair only one device with the target name.
- Multipoint shows the paired devices reported by the earbuds. Phone disconnect and reconnect actions are limited to the tested name `vivo X90 Pro Plus`. Disabling multipoint disconnects the phone. The app checks the local connection and blocks changes when an unexpected active device is present.
- Choose Acrylic or Mica for the main window and select light, dark or system theme. The tray can show the lower available earbud level. Low-battery alerts and background power saving are optional.
- This release does not replace drivers, switch LDAC or aptX codecs, or flash firmware.

## Privacy, artwork and removal

VivoTWS reads local pairing records, matching BLE advertisements and the device list returned by the earbuds. It exchanges settings over Bluetooth. No account is required and device data stays on your PC. Closing the window normally leaves the app in the tray. Preferences live under `HKCU\Software\VivoTWSLocal`. To remove the app, disable sign-in startup, exit from the tray, then uninstall VivoTWS under Windows Settings → Apps → Installed apps. Preferences and imported artwork are preserved.

To import a compatible artwork ZIP, go to **偏好设置 → 电量与外观 → 导入 ZIP**. Imported PNGs are cached in `%LOCALAPPDATA%\VivoTWS\classic-images.zip` and take priority over the embedded set. WebP input requires a system decoder.

If connection fails, check the paired name, close other controllers and click refresh. Include your Windows version, earbud model, firmware and reproduction steps when reporting issues. Redact Bluetooth addresses, serial numbers and personal device names.

## Build from source

Use 64-bit PowerShell on Windows x64 with the .NET Framework 4.8 Developer Pack and Windows WinMetadata. Run from the repository root.

```powershell
.\build.ps1 -Test -Screenshots
```

The command produces `bin\VivoTWS.exe` and offline screenshots. Tests use synthetic data and briefly display windows. Pass `-NoAssets` to omit the embedded artwork. See the [build script](build.ps1), [protocol implementation](https://github.com/a904704414/VivoTWS/blob/v0.2.2/src/Wire.cs) and [tests](https://github.com/a904704414/VivoTWS/tree/v0.2.2/tests).

To build the installer, use [Inno Setup 6.7.3](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_3) and the [setup script](installer/VivoTWS.iss). The following command builds the app and creates `bin\VivoTWS-Setup.exe` without installing it. Add `-IsccPath 'path\to\ISCC.exe'` for a custom compiler location.

```powershell
.\build.ps1 -Installer
```

## License and credits

VivoTWS is an independent, unofficial project with no affiliation with vivo. The code is licensed under [GPL-3.0-only](LICENSE). The interface and tray interactions draw inspiration from [wair-pods](https://github.com/Yurcek/wair-pods) and [super-airpods](https://github.com/Liu223344/super-airpods). The classic artwork comes from vivo and remains the property of its respective owners. The code license does not cover those images. See [artwork notes](assets/README.md).
