# VivoTWS · Windows companion for vivo earbuds

[简体中文](README.md) · **English**　｜　[Download the v0.1.0 preview](https://github.com/a904704414/VivoTWS/releases/tag/v0.1.0) · [Report an issue](https://github.com/a904704414/VivoTWS/issues)

Check both earbuds and the case, switch listening modes, and customize stem gestures for **vivo TWS 4 Hi-Fi** on Windows. The tray panel puts everyday controls one click away. VivoTWS talks to the earbuds over Bluetooth without ADB, a phone relay, or extra Bluetooth drivers.

This is an independent, unofficial project. The app currently uses **Simplified Chinese**. The public build uses original vector illustrations. Screenshots show offline preview data.

![Device overview showing battery levels, listening modes, audio presets and gaming mode](docs/overview.png)

## Compatibility

| Component | Tested scope in v0.1.0 |
| --- | --- |
| Earbuds | vivo TWS 4 Hi-Fi, advertised model ID 128. The standard edition and other IDs are unverified. |
| PC | Windows 11 x64, .NET Framework 4.8, Bluetooth Classic and BLE |
| Pairing | One paired device named exactly `vivo TWS 4 Hi-Fi` in Windows |
| Multipoint | View paired devices. Direct disconnect and reconnect controls are limited to a phone named `vivo X90 Pro Plus`. |

## Get started

1. Download `VivoTWS-v0.1.0-win-x64.zip` from [Releases](https://github.com/a904704414/VivoTWS/releases/tag/v0.1.0) and extract it to a permanent folder. The preview is unsigned. Compare the ZIP hash with `SHA256SUMS.txt` on the release page.
2. Pair and connect the earbuds in **Windows Settings → Bluetooth & devices**. Run `VivoTWS.exe` and wait for the first readings. To explore without hardware, select **离线预览** (offline preview) in the lower left.
3. Open the case to refresh its battery level. A dash means the value is unavailable. If necessary, put both earbuds in the case, close it, and reopen it.
4. Click the tray icon for quick settings, double-click for the main window, or right-click to exit. Closing the window keeps the app in the tray by default. Sign-in startup is opt-in. Keep the executable in place after enabling it.

## Controls

| Page | Features |
| --- | --- |
| 设备概览 · Overview | Battery, charging, in-ear and in-case status. Windows volume when the earbuds are the default output. |
| 噪声控制 · Noise control | Off, transparency, voice enhancement, adaptive, mild, normal and deep ANC. Deep presets include general, airplane, subway and bus. |
| 声音效果 · Audio | Five DeepX presets, five spatial audio scenes and the low-latency gaming switch |
| 快捷操作 · Gestures | Media and call switches, separate left/right double and triple presses, long-press mode cycles and volume swipes |
| 双连接管理 · Multipoint | Connected and paired devices, multipoint toggle and supported phone controls. Disabling multipoint disconnects the phone. |
| 偏好设置 · Preferences | Case popup, tray percentage, low-battery alerts, sign-in startup, background power saving and appearance |

[Quick settings](docs/quick.png) · [Gesture controls](docs/gestures.png) · [Dark mode](docs/dark.png)

**Limitations**　Balanced ANC is experimental. The setting can be read and written, but its acoustic effect is unconfirmed. Gaming latency has not been measured. Voice assistant, translation and call actions have limited testing. Reopen the phone settings page if changes do not appear immediately. Device finding and firmware updates are outside this release.

## Privacy and removal

VivoTWS reads local pairing records, matching BLE advertisements and the device list reported by your earbuds. It uses RFCOMM for controls. No account is required and the app does not upload device data. Live changes write to the earbuds. Offline preview simulates earbud and volume controls, while application preferences still persist locally.

Preferences live under `HKCU\Software\VivoTWSLocal`. Enabling sign-in startup adds a `VivoTWS` entry to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. To remove the app, disable startup, exit from the tray and delete the extracted folder. Resetting preferences leaves Bluetooth pairings intact.

If connection fails, close other earbud controllers, check the paired name and click refresh. When reporting issues, include Windows version, model, firmware and steps to reproduce. Redact Bluetooth addresses, serial numbers, personal device names and location data.

## Build and test

Use 64-bit PowerShell on Windows with the .NET Framework 4.8 Developer Pack and Windows WinMetadata installed. No NuGet restore is required.

```powershell
.\build.ps1 -Test
```

The build produces `bin\VivoTWS.exe`. Add `-Screenshots` to render previews. The offline tests use synthetic input for protocol handling, popup state, tray controls and preferences. They do not write to earbuds. See the [build script](build.ps1), [Bluetooth implementation](src/Wire.cs) and [tests](tests).

## License and credits

Released under the [GNU General Public License v3](LICENSE) (GPL-3.0-only). The UI takes inspiration from [wair-pods](https://github.com/Yurcek/wair-pods). This project is unaffiliated with vivo. Product names identify compatible devices. The repository and binary package exclude manufacturer APKs, theme packs and original vendor artwork.
