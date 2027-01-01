# VivoTWS · vivo 耳机助手

**简体中文** · [English](README.en.md)　｜　[下载 v0.1.0 预览版](https://github.com/a904704414/VivoTWS/releases/tag/v0.1.0) · [反馈问题](https://github.com/a904704414/VivoTWS/issues)

在 Windows 上查看 **vivo TWS 4 Hi-Fi** 的左右耳电量、切换降噪和音效、设置耳机柄手势。单击托盘图标就能打开快捷面板。应用直接通过本机蓝牙与耳机通信，无需 ADB、手机中转或额外蓝牙驱动。

独立开发的非官方工具。当前界面为简体中文，单文件 EXE 已内嵌经典原版耳机和充电盒图片，无需额外下载或导入。截图使用离线预览数据。

![设备概览，显示左右耳、充电盒、噪声控制和游戏低延时开关](docs/overview-d1f76d9c4b.png)

## 先看兼容性

| 项目 | v0.1.0 验证范围 |
| --- | --- |
| 耳机 | vivo TWS 4 Hi-Fi，广播型号 128。标准版、其他配色编号及其他型号未验证 |
| 电脑 | Windows 11 x64、.NET Framework 4.8、支持经典蓝牙和 BLE 的适配器 |
| 配对 | Windows 蓝牙列表中仅有一副名称为 `vivo TWS 4 Hi-Fi` 的目标耳机 |
| 双连接 | 可查看耳机的设备列表。主动断开与重连目前只开放给已验证名称 `vivo X90 Pro Plus` 的手机 |

## 快速上手

1. [直接下载 VivoTWS.exe](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/VivoTWS.exe)，或[下载含双语说明和许可证的 ZIP](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/VivoTWS-v0.1.0-win-x64.zip)。请将程序放入固定目录。预览版未签名，两种文件均可用 [SHA256SUMS.txt](https://github.com/a904704414/VivoTWS/releases/download/v0.1.0/SHA256SUMS.txt) 核验。
2. 在 Windows「设置 → 蓝牙和设备」配对耳机并连接。启动 `VivoTWS.exe`，等待读取。没有耳机时可点击左下角「离线预览」。
3. 开盖后，左右耳和充电盒电量会随广播更新。充电盒没有上报时显示「—」，可以将两耳放回、合盖后再开盖。
4. 单击托盘图标打开快捷设置，双击打开主窗口，右键可退出。默认关闭窗口后继续在托盘运行。登录自启由用户选择，启用后请勿移动程序。

### 能控制什么

| 页面 | 功能 |
| --- | --- |
| 设备概览 | 电量、充电、佩戴和入盒状态。当前默认输出为目标耳机时可调 Windows 音量 |
| 噪声控制 | 关闭、标准通透、人声增强、自动、轻度、常规、深度降噪，以及通用、飞机、地铁、公交场景 |
| 声音效果 | DeepX 五种音效、3D 全景音频五种场景、游戏低延时开关 |
| 快捷操作 | 单次按压与来电开关、左右耳独立双捏和三捏、长按循环、滑动调节音量 |
| 双连接管理 | 查看连接状态、切换双连接、管理受支持的手机。关闭双连接会断开手机 |
| 偏好设置 | 开盖弹窗、托盘电量、低电量提醒、登录自启、后台节能、浅色与深色外观 |

## 界面与操作

### 开盖弹窗与托盘

弹窗采用原版产品图片，动画时序由 VivoTWS 编排。下图用演示数据展示开盖、逐只取出、放回和合盖。实际使用时，动画跟随耳机广播变化。托盘图标显示左右耳中较低的有效电量。

| 开盖弹窗 · 模拟取放 | 单击托盘 · 快捷设置 |
| :---: | :---: |
| ![开盖、左右耳取放、合盖与三路电量](docs/case-2040e18dc7.gif) | <img src="docs/quick-8dd5475780.png" width="300" alt="托盘快捷面板，包含音效、降噪和音量控制"> |

### 声音与手势

可在声音效果页切换 DeepX 预设和空间场景。快捷操作页将左右耳并排列出，方便分别设置捏两下、捏三下和长按。

| DeepX 与空间音效 | 左右耳手势和滑动 |
| :---: | :---: |
| ![声音效果和游戏低延时](docs/audio-785a6ffb39.png) | ![左右耳快捷操作设置](docs/gestures-be6d44c17c.png) |

<details>
<summary>展开查看四个托盘子菜单</summary>

| 降噪效果 | 通透效果 |
| :---: | :---: |
| ![降噪强度和深度场景](docs/anc-dc4b164880.png) | ![标准通透和人声增强](docs/transparency-c723358263.png) |
| **DeepX 音效** | **3D 全景音频** |
| ![五种音效预设](docs/deepx-9428c736cc.png) | ![五种空间场景和关闭选项](docs/spatial-d7745c225e.png) |

</details>

### 连接与偏好设置

| 双连接管理 | 深色界面 |
| :---: | :---: |
| ![离线预览中的配对设备列表](docs/multipoint-32259f0b8f.png) | ![深色设备概览](docs/dark-9c1cfe37d1.png) |
| **启动与后台** | **电量与外观** |
| ![登录自启、唤醒和后台节能](docs/startup-39bf4afdf0.png) | ![低电量提醒、开盖弹窗和外观](docs/alerts-2a59a8adab.png) |

**实际使用边界**　均衡降噪为实验项，仅确认参数可读写。游戏低延时尚无实际延迟测量。蓝心小V、翻译和通话动作依赖设备支持，未完整实测。部分更改需重新进入手机设置页才能看到。程序不提供查找耳机或固件升级。

### 可选的本地素材导入

直接运行 EXE 就有经典动画。若要使用已有的兼容 ZIP，在「偏好设置 → 电量与外观 → 导入 ZIP」中选择文件。程序只读取需要的图片，含 WebP 的输入需系统支持 WebP 解码。导入的 PNG 缓存在 `%LOCALAPPDATA%\VivoTWS\classic-images.zip`，下次启动优先加载。可在同一页预览弹窗。

## 隐私与退出

应用在本机读取 Windows 配对记录、匹配的 BLE 广播和耳机返回的设备列表，通过 RFCOMM 发送设置。无需账号，不上传设备资料。真实模式下更改的设置会写入耳机；离线预览模拟耳机和音量控件，本机偏好仍会保存。

偏好保存在 `HKCU\Software\VivoTWSLocal`。开启自启会在当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 中登记 `VivoTWS`。移除前先取消自启，再从托盘退出并删除程序目录。恢复默认设置不会清除耳机配对信息。

遇到无法连接时，请先退出其他同类控制工具，检查 Windows 中的耳机名称，再点击刷新。提交问题时请说明系统版本、耳机型号、固件版本与复现步骤。请遮挡蓝牙地址、序列号、设备名称和位置等私人信息。

## 从源码构建

需要 Windows x64、.NET Framework 4.8 Developer Pack 和 Windows 自带的 WinMetadata。使用 64 位 PowerShell 在仓库根目录执行，无需下载 NuGet 包。

```powershell
.\build.ps1 -Test
```

产物位于 `bin\VivoTWS.exe`。加 `-NoAssets` 可编译不内嵌图片的版本。添加 `-Screenshots` 可渲染预览。测试覆盖协议编码、弹窗状态、快捷面板和偏好逻辑，使用合成数据。构建与测试不会更改耳机设置。详见 [构建脚本](build.ps1)、[协议实现](src/Wire.cs) 和 [测试](tests)。

## 许可与致谢

按 [GNU GPL 第 3 版](LICENSE)（GPL-3.0-only）发布。界面交互参考了 [wair-pods](https://github.com/Yurcek/wair-pods)。本项目与 vivo 无隶属关系，产品名称仅用于说明兼容性。GPL-3.0-only 适用于项目代码。内嵌图片来自 vivo TWS 4 Hi-Fi 经典主题，权利归各自权利人所有。详见[素材说明](assets/README.md)。
