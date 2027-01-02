// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

static class LoginEntry
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "VivoTWS";
    public static string Command
    {
        get
        {
            return "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" --login";
        }
    }

    public static string Read()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Run))
            return k == null ? "" : Convert.ToString(k.GetValue(Name, ""));
    }

    public static bool Enabled
    {
        get
        {
            return String.Equals(Read(), Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void Set(bool on)
    {
        if (Read() != "" && !Enabled)
            throw new Exception("启动项已指向另一位置，请在原程序中调整。");
        using (var k = Registry.CurrentUser.CreateSubKey(Run))
        {
            if (on)
                k.SetValue(Name, Command, RegistryValueKind.String);
            else
                k.DeleteValue(Name, false);
        }

        if (Enabled != on)
            throw new IOException("启动项未生效");
    }
}

class BatteryAlert
{
    readonly bool[] warned = new bool[3];
    public string Evaluate(int[] levels, int flags, int threshold)
    {
        var text = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 3; i++)
        {
            int n = levels[i];
            if (n < 0 || n > 100)
                continue;
            if (n > threshold + 4)
            {
                warned[i] = false;
                continue;
            }

            if (threshold > 0 && n <= threshold && !warned[i] && (flags < 0 || (flags & (1 << i)) == 0))
            {
                warned[i] = true;
                text.Add(new[] { "左耳", "右耳", "充电盒" }[i] + " " + n + "%");
            }
        }

        return String.Join("，", text);
    }
}

partial class VivoPopup
{
    Drawing.Icon normalIcon, batteryIcon;
    int painted = -1;
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr i);
    public void PrepareExit()
    {
        exiting = true;
    }

    public void TrayPower(int[] levels, bool display, string alert)
    {
        if (icon == null)
            return;
        if (normalIcon == null)
            normalIcon = icon.Icon;
        int n = display ? levels.Take(2).Where(x => x >= 0 && x <= 100).DefaultIfEmpty(-1).Min() : -1;
        if (painted != n)
        {
            if (n < 0)
                icon.Icon = normalIcon;
            else
            {
                using (var bitmap = new Drawing.Bitmap(64, 64))
                using (var g = Drawing.Graphics.FromImage(bitmap))
                using (var brush = new Drawing.SolidBrush(n <= 15 ? Drawing.Color.FromArgb(210, 46, 43) : n <= 25 ? Drawing.Color.FromArgb(172, 94, 0) : Drawing.Color.FromArgb(23, 103, 220)))
                using (var font = new Drawing.Font("Segoe UI", n == 100 ? 34 : 43, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel))
                using (var sf = new Drawing.StringFormat
                {
                    Alignment = Drawing.StringAlignment.Center,
                    LineAlignment = Drawing.StringAlignment.Center
                })
                {
                    g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.FillEllipse(brush, 0, 0, 64, 64);
                    g.DrawString(n.ToString(), font, Drawing.Brushes.White, new Drawing.RectangleF(-4, -2, 72, 64), sf);
                    IntPtr h = bitmap.GetHicon();
                    try
                    {
                        var next = (Drawing.Icon)Drawing.Icon.FromHandle(h).Clone();
                        icon.Icon = next;
                        if (batteryIcon != null)
                            batteryIcon.Dispose();
                        batteryIcon = next;
                    }
                    finally
                    {
                        DestroyIcon(h);
                    }
                }
            }

            painted = n;
        }

        string text = "vivo 耳机助手";
        if (display)
            for (int i = 0; i < 3; i++)
                if (levels[i] >= 0 && levels[i] <= 100)
                    text += " · " + new[]
                    {
                        "左",
                        "右",
                        "盒"
                    }[i] + levels[i] + "%";
        if (icon.Text != text)
            icon.Text = text;
        if (alert.Length > 0)
            icon.ShowBalloonTip(4500, "vivo 耳机助手 · 低电量", alert + "，请及时充电。", Forms.ToolTipIcon.Info);
    }
}

partial class Desk
{
    const string PrefPath = @"Software\VivoTWSLocal";
    public bool StartHidden = true;
    bool closeToTray = true, resumeWatch = true, trayLevel = true, settingTest;
    int threshold = 20, theme, settingsTab;
    DispatcherTimer tick;
    BatteryAlert alerts = new BatteryAlert();
    static int ReadNumber(RegistryKey k, string key, int fallback)
    {
        if (k == null)
            return fallback;
        object val = k.GetValue(key);
        return val is int ? (int)val : fallback;
    }

    void LoadPrefs(bool test)
    {
        settingTest = test;
        if (test)
        {
            theme = 1;
            dark = false;
            return;
        }

        using (var k = Registry.CurrentUser.OpenSubKey(PrefPath))
        {
            StartHidden = ReadNumber(k, "Hidden", 1) != 0;
            closeToTray = ReadNumber(k, "TrayClose", 1) != 0;
            wire.auto = ReadNumber(k, "Detect", 1) != 0;
            wire.retry = ReadNumber(k, "Retry", 1) != 0;
            resumeWatch = ReadNumber(k, "Resume", 1) != 0;
            wire.eco = ReadNumber(k, "Eco", 1) != 0;
            threshold = ReadNumber(k, "LowBattery", 20);
            trayLevel = ReadNumber(k, "TrayLevel", 1) != 0;
            mica = ReadNumber(k, "Mica", 0) != 0;
            theme = ReadNumber(k, "Theme", 0);
            popup.Enabled = ReadNumber(k, "Popup", 1) != 0;
        }

        ApplyTheme();
    }

    void ApplyTheme()
    {
        dark = theme == 2;
        if (theme == 0)
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                dark = ReadNumber(k, "AppsUseLightTheme", 1) == 0;
    }

    void PreferenceChanged(object s, UserPreferenceChangedEventArgs e)
    {
        if (theme != 0 || quitting)
            return;
        Ui(() =>
        {
            bool prior = dark;
            ApplyTheme();
            if (prior != dark)
            {
                refresh = true;
                quickDirty = true;
            }
        });
    }

    void WakeEvent(object sender, PowerModeChangedEventArgs e)
    {
        if (!resumeWatch || e.Mode != PowerModes.Resume || quitting)
            return;
        Ui(() =>
        {
            var delay = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            delay.Tick += (s, ev) =>
            {
                delay.Stop();
                if (quitting || !resumeWatch)
                    return;
                popup.Restart();
                wire.Resume();
                refresh = true;
            };
            delay.Start();
        });
    }

    void SetupEvents()
    {
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
        SystemEvents.PowerModeChanged += WakeEvent;
        Application.Current.Exit += (s, e) =>
        {
            SystemEvents.UserPreferenceChanged -= PreferenceChanged;
            SystemEvents.PowerModeChanged -= WakeEvent;
        };
        BatteryUpdate();
    }

    void VisibilityPolicy()
    {
        bool active = QuickVisible || (IsVisible && WindowState != WindowState.Minimized);
        bool prior = wire.foreground;
        wire.foreground = active;
        if (tick != null)
            tick.Interval = TimeSpan.FromMilliseconds(active || !wire.eco ? 230 : 4500);
        if (active && !prior)
        {
            if (ble != null && (DateTime.Now - bleAt).TotalSeconds > 12)
            {
                ble = null;
                BatteryUpdate();
            }

            if (online && !busy && !preview)
                wire.Refresh(false);
            else
                wire.Wake();
        }

        if (prior != active)
            wire.Wake();
    }

    void BatteryUpdate()
    {
        if (settingTest)
            return;
        int[] p =
        {
            -1,
            -1,
            -1
        };
        int flags = Val(actual, Wire.Battery, 3);
        if (flags < 0)
            flags = 0;
        for (int i = 0; i < 3; i++)
        {
            p[i] = Val(actual, Wire.Battery, i);
            if (ble != null && (i == 2 || p[i] < 0 || p[i] > 100 || bleAt >= rfAt))
            {
                p[i] = ble[new[] { 11, 10, 9 }[i]];
                int m = 1 << i;
                flags = (flags & ~m) | (ble[12] & m);
            }
        }

        popup.TrayPower(p, trayLevel, alerts.Evaluate(p, flags, threshold));
    }

    void Number(string name, int value)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(PrefPath))
            k.SetValue(name, value);
    }

    void Option(Panel p, string title, string note, string name, bool state, Action<bool> apply, bool enabled = true)
    {
        var row = Row(p, title, note);
        row.Margin = M(0, 5);
        Put(row, Switch(state, () =>
        {
            try
            {
                if (name != null)
                    Pref(name, !state);
                apply(!state);
                VisibilityPolicy();
                wire.Wake();
                Render();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "未更改设置");
            }
        }, enabled), 1);
    }

    void ResetLocal()
    {
        if (MessageBox.Show(this, "恢复本机偏好设置并关闭登录自启？耳机音效、手势和配对记录不会改变。", "恢复默认设置", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        try
        {
            if (LoginEntry.Enabled)
                LoginEntry.Set(false);
            using (var k = Registry.CurrentUser.CreateSubKey(PrefPath))
                foreach (var name in new[]
                {
                    "Hidden",
                    "TrayClose",
                    "Detect",
                    "Retry",
                    "Resume",
                    "Eco",
                    "LowBattery",
                    "TrayLevel",
                    "Popup",
                    "Theme",
                    "Dark",
                    "Mica"
                })
                    k.DeleteValue(name, false);
            LoadPrefs(false);
            BatteryUpdate();
            VisibilityPolicy();
            wire.Wake();
            Render(true);
            ShowNote("已恢复本机默认设置");
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message);
        }
    }

    void Settings()
    {
        var tabs = Tabs(new[] { "启动与后台", "电量与外观" }, settingsTab, i =>
        {
            settingsTab = i;
            scroll = 0;
            Render(true);
        }, true);
        tabs.SetValue(MarginProperty, new Thickness(0, 0, 0, 15));
        Add(main, tabs);
        if (settingsTab == 0)
        {
            var a = Section("启动与托盘", "\uE7E8");
            Option(a, "登录 Windows 时自动启动", "仅对当前用户生效", null, !settingTest && LoginEntry.Enabled, b => LoginEntry.Set(b));
            Option(a, "登录后仅在托盘运行", "手动打开程序仍显示主窗口", "Hidden", StartHidden, b => StartHidden = b, !settingTest && LoginEntry.Enabled);
            Option(a, "关闭窗口时保留托盘", "单击托盘打开快捷设置，双击打开主窗口", "TrayClose", closeToTray, b => closeToTray = b);
            var c = Section("连接与节能", "\uE702", "108D89");
            Option(c, "自动识别已连接的耳机", "启动后等待耳机连上本机，不抢占其他设备", "Detect", wire.auto, b => wire.auto = b);
            Option(c, "断线后自动重连控制通道", null, "Retry", wire.retry, b => wire.retry = b);
            Option(c, "睡眠唤醒后恢复监听", null, "Resume", resumeWatch, b => resumeWatch = b);
            Option(c, "后台节能模式", "后台降低主动查询频率，保留开盖监听和耳机状态通知", "Eco", wire.eco, b => wire.eco = b);
        }
        else
        {
            var a = Section("电量与提醒", "\uE83F", "108D89");
            Option(a, "托盘显示耳机电量", "图标显示左右耳中较低的有效电量，悬停查看详情", "TrayLevel", trayLevel, b =>
            {
                trayLevel = b;
                BatteryUpdate();
            });
            int[] limits =
            {
                0,
                10,
                15,
                20,
                25,
                30
            };
            Put(Row(a, "低电量提醒", "耳机或充电盒低于或达到阈值时提醒一次"), Choice(new[] { "关闭", "10%", "15%", "20%", "25%", "30%" }, Array.IndexOf(limits, threshold), i =>
            {
                threshold = limits[i];
                Number("LowBattery", threshold);
                BatteryUpdate();
                Render();
            }, true), 1);
            var p = Section("开盖弹窗", "\uE8BD");
            Option(p, "开盖时自动显示", "取出或放回任一耳机后 5 秒收起，合盖时先完成取耳动画再收起，每轮只显示一次", "Popup", popup.Enabled, b => popup.TogglePopup());
            Put(Row(p, "预览动画", "使用历史电量演示，不更改耳机设置"), LabelBtn("播放预览", () => popup.PreviewCard()), 1);
            Put(Row(p, "本地素材包", Artwork.Status), LabelBtn("导入 ZIP", ImportArt), 1);
            var style = Section("外观", "\uE790", "8062CE");
            Put(Row(style, "主题", "主窗口、快捷面板与开盖弹窗同步"), Choice(new[] { "跟随系统", "浅色", "深色" }, theme, i =>
            {
                theme = i;
                Number("Theme", theme);
                ApplyTheme();
                Render();
            }, true), 1);
            Put(Row(style, "窗口材质", "快捷面板使用毛玻璃"), Choice(new[] { "毛玻璃 · Acrylic", "云母 · Mica" }, mica ? 1 : 0, i =>
            {
                mica = i == 1;
                Pref("Mica", mica);
                Render();
            }, true), 1);
        }

        var g = Col(0, -1, 0, 9, 0, 9, 0);
        Add(main, g);
        Put(g, LabelBtn("恢复默认设置", ResetLocal), 0);
        Put(g, LabelBtn("蓝牙设置", Bluetooth), 2);
        Put(g, LabelBtn("重新监听", () =>
        {
            popup.Restart();
            wire.Refresh();
            ShowNote("已重新启动监听");
        }), 4);
        Put(g, LabelBtn("退出程序", Quit), 6);
    }
}
