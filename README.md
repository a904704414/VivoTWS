# VivoTWS · vivo 耳机助手

**简体中文** · [English](README.en.md)　|　[下载 v0.2.1 预览版](https://github.com/a904704414/VivoTWS/releases/tag/v0.2.1) · [反馈问题](https://github.com/a904704414/VivoTWS/issues)

在 Windows 上直接管理 **vivo TWS 4 Hi-Fi**。开盖看左右耳和充电盒电量，单击托盘切换降噪，播放音乐时也能调整 DeepX 和空间音效。使用 Windows 自带蓝牙驱动，无需手机中转或 ADB。

![设备概览，显示耳机、充电盒、三路电量、降噪场景和音量](docs/overview-3b20aa5d11.png)

## 快速上手

1. 下载 **[VivoTWS-Setup.exe](https://github.com/a904704414/VivoTWS/releases/download/v0.2.1/VivoTWS-Setup.exe)**。安装包未签名，可在[发布页](https://github.com/a904704414/VivoTWS/releases/tag/v0.2.1)核对 SHA-256。经典图片已内嵌，无需再下载素材。
2. 双击安装包，按提示批准管理员权限。默认目录为 `C:\Program Files\VivoTWS`。安装向导会创建开始菜单入口，可选桌面快捷方式和登录自启。安装后从开始菜单运行 VivoTWS，无需自己移动 EXE。
3. 在 Windows「蓝牙和设备」中配对并连接耳机，保留设备名 `vivo TWS 4 Hi-Fi`。没有耳机时可点左下角「离线预览」。耳机与音量使用模拟数据，应用偏好仍会保存。

**从绿色版迁移**　若已启用登录自启，先在旧程序关闭自启，再右键托盘图标退出旧程序。首次安装时可重新勾选登录自启。其他偏好沿用原设置，安装程序不会删除旧文件。以后升级时退出程序并运行新版安装包即可。

## v0.2.1 音量控制修复

修复了主窗口和快捷面板能读取音量却无法调节的问题。将 vivo TWS 4 Hi-Fi 设为 Windows 默认播放设备后，可用加减按钮、拖动滑块或在音量区域滚动鼠标调节音量。若显示「选择耳机输出」，请先检查默认播放设备。

## 开盖与快捷设置

**开盖弹窗**出现在鼠标所在屏幕的右下角，避开任务栏。取出或放回任一只耳机后重新计时，约 5 秒后淡出。合盖立即开始收起。手动关闭后，同轮开盖不会反复弹出。充电盒未上报电量时显示「—」，可放回耳机再开盖查看。

**快捷设置**有两种打开方式。单击托盘图标临时查看，点面板外部收起。主窗口右上角的「快捷设置」可固定显示，适合连续调节。双击托盘图标打开主窗口，右键可退出。

| 开盖与逐只取放 | 托盘快捷设置 |
| :---: | :---: |
| ![经典主题开盖和耳机取放演示](docs/case-e6e6932428.gif) | <img src="docs/quick-1eefd56b9c.png" width="300" alt="快捷面板中的降噪、音效和音量"> |

「预览开盖」会自动播放演示，也可以点击电量环模拟取放和合盖。实际连接时，弹窗动画由耳机广播驱动。本文截图和动图均使用模拟数据及示例背景，玻璃效果会随桌面和系统设置变化。

### 声音与手势

| 声音效果 | 快捷操作 |
| :---: | :---: |
| ![DeepX 波形和五个空间场景](docs/audio-8534d8537f.png) | ![左右耳独立手势及通话开关](docs/gestures-bc3f34991a.png) |

- **降噪与通透**　可选自动、轻度、常规、深度，以及标准通透和人声增强。深度支持通用、飞机、地铁、公交。实验性均衡降噪已验证读写，独立听感尚未确认。
- **音效与音量**　DeepX 和 3D 全景音频各有五种预设。波形图用于区分预设。游戏低延时可切换，实际延迟未测量。默认音频输出为目标耳机时，可拖动滑块或在音量区域滚动鼠标调节。
- **手势**　左右耳可分别设置双捏、三捏、长按循环和滑动音量。双捏、三捏提供上一首、下一首和无。手机端专用动作不会被自动覆盖。还可控制单捏播放、接听和双捏拒接。
- **状态同步**　收到手机端设置变更通知后重新读取对应项目。若部分查询超时，界面显示刷新结果，缺失值等待重新读取。

<details>
<summary>查看快捷面板的降噪、通透和音效状态</summary>

| 深度降噪 | 人声增强 | DeepX | 3D 全景音频 |
| :---: | :---: | :---: | :---: |
| ![飞机场景](docs/anc-a0382e36a7.png) | ![通透模式](docs/transparency-de4918ed5b.png) | ![DeepX](docs/deepx-ee59adc696.png) | ![录音棚](docs/spatial-87a5163b2a.png) |

</details>

<details>
<summary>查看深色模式、双连接和偏好设置</summary>

| 深色概览 | 双连接管理 |
| :---: | :---: |
| ![深色概览](docs/dark-8974eaf023.png) | ![配对设备示例](docs/multipoint-4c26bb1c26.png) |
| **启动与后台** | **电量与外观** |
| ![托盘、启动与节能](docs/startup-af932fc6bf.png) | ![提醒、主题和材质](docs/alerts-d061650c6b.png) |

</details>

## 兼容性与限制

- 在 Windows 11 x64、.NET Framework 4.8、支持经典蓝牙和 BLE 的适配器上验证。已测试耳机广播型号 128、固件 V2.60.1。标准版和其他型号、固件尚未验证。请只配对一副同名目标耳机。
- 双连接页显示耳机返回的配对设备列表。主动断开与重连仅开放给名称匹配的 `vivo X90 Pro Plus`。关闭双连接会断开手机。若无法确认当前电脑或出现其他活动连接，程序会拦截相关操作。
- 主窗口支持 Acrylic 毛玻璃和 Mica 云母，主题可跟随系统。若系统不支持相应材质，显示效果可能不同。托盘可显示左右耳较低的有效电量，支持低电量提醒和后台节能。
- 本版不更换驱动，也不提供 LDAC、aptX 编码切换或固件刷写。

## 本地数据和素材

应用在本机读取配对记录、耳机广播和耳机返回的设备列表，通过蓝牙控制通道读写设置。无需账号，不上传设备数据。默认关闭主窗口后保留托盘。偏好位于 `HKCU\Software\VivoTWSLocal`，登录自启由用户选择。卸载时先关闭自启并退出托盘程序，再打开 Windows「设置 → 应用 → 安装的应用」，找到 VivoTWS 并卸载。用户偏好和本地导入的图片会保留。

可在「偏好设置 → 电量与外观 → 导入 ZIP」导入兼容素材。缓存位于 `%LOCALAPPDATA%\VivoTWS\classic-images.zip`，优先于内嵌图片。含 WebP 的输入需要系统支持 WebP 解码。

连接失败时，请检查配对名称、退出其他控制程序，再点刷新。反馈问题时请说明系统、型号、固件和复现步骤，遮挡蓝牙地址、设备名称、序列号等私人信息。

## 从源码构建

使用 Windows x64、.NET Framework 4.8 Developer Pack 和系统 WinMetadata。在仓库根目录运行 64 位 PowerShell：

```powershell
.\build.ps1 -Test -Screenshots
```

生成 `bin\VivoTWS.exe` 和离线截图。测试使用合成数据，部分测试会短暂显示窗口。可用 `-NoAssets` 构建不内嵌素材的版本。参见[构建脚本](build.ps1)、[协议实现](https://github.com/a904704414/VivoTWS/blob/v0.2.1/src/Wire.cs)和[测试](https://github.com/a904704414/VivoTWS/tree/v0.2.1/tests)。

要生成安装包，使用 [Inno Setup 6.7.3](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_3) 和 [安装脚本](installer/VivoTWS.iss)。以下命令会编译应用并生成 `bin\VivoTWS-Setup.exe`，不会执行安装。编译器不在标准目录时，可追加 `-IsccPath '完整路径\ISCC.exe'`。

```powershell
.\build.ps1 -Installer
```

## 许可与致谢

独立开发的非官方工具，与 vivo 无隶属关系。代码采用 [GPL-3.0-only](LICENSE)。界面与托盘交互参考了 [wair-pods](https://github.com/Yurcek/wair-pods) 和 [super-airpods](https://github.com/Liu223344/super-airpods)。经典主题图片来自 vivo，权利归原权利人所有，代码许可证不涵盖这些图片。详见[素材说明](assets/README.md)。
