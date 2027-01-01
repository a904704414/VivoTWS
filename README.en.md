# VivoTWS · Windows companion for vivo earbuds

[简体中文](README.md) · **English**　｜　[Download the v0.1.0 preview](https://github.com/a904704414/VivoTWS/releases/tag/v0.1.0) · [Report an issue](https://github.com/a904704414/VivoTWS/issues)

Check both earbuds and the case, switch listening modes, and customize stem gestures for **vivo TWS 4 Hi-Fi** on Windows. The tray panel puts everyday controls one click away. VivoTWS talks to the earbuds over Bluetooth without ADB, a phone relay, or extra Bluetooth drivers.

This is an independent, unofficial project. The app currently uses **Simplified Chinese**. The standalone EXE includes the classic earbud and case images. No separate download or import is needed. Screenshots show offline preview data.

![Device overview showing battery levels, listening modes, audio presets and gaming mode](docs/overview-d1f76d9c4b.png)

## Compatibility

| Component | Tested scope in v0.1.0 |
| --- | --- |
| Earbuds | vivo TWS 4 Hi-Fi, advertised model ID 128. The standard edition and other IDs are unverified. |
| PC | Windows 11 x64, .NET Framework 4.8, Bluetooth Classic and BLE |
| Pairing | One paired device named exactly `vivo TWS 4 Hi-Fi` in Windows |
| Multipoint | View paired devices. Direct disconnect and reconnect controls are limited to a phone named `vivo X90 Pro Plus`. |

## Get started

1. [Download VivoTWS.exe](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/VivoTWS.exe) or [get the ZIP with both guides and the license](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/VivoTWS-v0.1.0-win-x64.zip). Keep the executable in a permanent folder. This preview is unsigned. Check either file against [SHA256SUMS.txt](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/SHA256SUMS.txt).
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

## See it in action

### Case popup and tray

VivoTWS uses the original product images with its own animation timing. The demo runs through opening the lid, taking out each earbud, putting them back and closing the lid. In live mode these transitions follow Bluetooth events. The tray shows the lower available earbud battery percentage.

| Case popup · simulated events | Quick settings · single click |
| :---: | :---: |
| ![Animated case popup with separate left, case and right battery rings](docs/case-2040e18dc7.gif) | <img src="docs/quick-8dd5475780.png" width="300" alt="Tray panel with battery, sound and volume controls"> |

### Sound and gestures

Choose an EQ preset or spatial scene. Assign double presses, triple presses and long presses independently for the left and right earbuds.

| DeepX and spatial audio | Stem gestures and swipes |
| :---: | :---: |
| ![Sound effects and gaming mode](docs/audio-785a6ffb39.png) | ![Left and right gesture assignments](docs/gestures-be6d44c17c.png) |

<details>
<summary>See the four tray menus</summary>

| Noise cancellation | Transparency |
| :---: | :---: |
| ![Noise cancellation levels](docs/anc-dc4b164880.png) | ![Transparency modes](docs/transparency-c723358263.png) |
| **DeepX** | **Spatial audio** |
| ![Five EQ presets](docs/deepx-9428c736cc.png) | ![Five spatial scenes and off](docs/spatial-d7745c225e.png) |

</details>

### Connections and preferences

| Multipoint | Dark mode |
| :---: | :---: |
| ![Paired devices in offline preview](docs/multipoint-32259f0b8f.png) | ![Dark dashboard](docs/dark-9c1cfe37d1.png) |
| **Startup and background** | **Alerts and appearance** |
| ![Sign-in and power saving](docs/startup-39bf4afdf0.png) | ![Battery thresholds, popup and theme](docs/alerts-2a59a8adab.png) |

**Limitations**　Balanced ANC is experimental. The setting can be read and written, but its acoustic effect is unconfirmed. Gaming latency has not been measured. Voice assistant, translation and call actions have limited testing. Reopen the phone settings page if changes do not appear immediately. Device finding and firmware updates are outside this release.

### Optional local artwork

The EXE works on its own. To use a compatible local ZIP, open **偏好设置 → 电量与外观 → 导入 ZIP**. Import reads the required images only. WebP input requires a Windows WebP decoder. Imported PNGs are cached in `%LOCALAPPDATA%\VivoTWS\classic-images.zip` and take precedence on the next launch. The settings page also has a popup preview.

## Privacy and removal

VivoTWS reads local pairing records, matching BLE advertisements and the device list reported by your earbuds. It uses RFCOMM for controls. No account is required and the app does not upload device data. Live changes write to the earbuds. Offline preview simulates earbud and volume controls, while application preferences still persist locally.

Preferences live under `HKCU\Software\VivoTWSLocal`. Enabling sign-in startup adds a `VivoTWS` entry to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. To remove the app, disable startup, exit from the tray and delete the extracted folder. Resetting preferences leaves Bluetooth pairings intact.

If connection fails, close other earbud controllers, check the paired name and click refresh. When reporting issues, include Windows version, model, firmware and steps to reproduce. Redact Bluetooth addresses, serial numbers, personal device names and location data.

## Build and test

Use 64-bit PowerShell on Windows with the .NET Framework 4.8 Developer Pack and Windows WinMetadata installed. No NuGet restore is required.

```powershell
.\build.ps1 -Test
```

The build produces `bin\VivoTWS.exe`. Use `-NoAssets` to omit embedded images. Add `-Screenshots` to render previews. The offline tests use synthetic input for protocol handling, popup state, tray controls and preferences. They do not write to earbuds. See the [build script](build.ps1), [Bluetooth implementation](src/Wire.cs) and [tests](tests).

## License and credits

Released under the [GNU General Public License v3](LICENSE) (GPL-3.0-only). The UI takes inspiration from [wair-pods](https://github.com/Yurcek/wair-pods). This project is unaffiliated with vivo. Product names identify compatible devices. The code is licensed under GPL-3.0-only. The embedded images come from the vivo TWS 4 Hi-Fi classic theme and remain the property of their respective owners. See [artwork notes](assets/README.md).
