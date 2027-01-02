// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Shell;
using System.Windows.Shapes;
using System.Windows.Markup;
using Microsoft.Win32;
using IOPath = System.IO.Path;

partial class Desk : Pane
{
    readonly Wire wire = new Wire();
    readonly Dictionary<int, byte[]> actual = new Dictionary<int, byte[]>(), demo = new Dictionary<int, byte[]>();
    readonly VivoPopup popup;
    bool dark, preview, busy, refresh, quitting;
    string status = "正在读取蓝牙状态", notice = "";
    DateTime until, bleAt, rfAt;
    byte[] ble;
    int page;
    double scroll;
    StackPanel main;
    ScrollViewer viewer;
    TextBlock toast;
    bool online;
    string[] titles =
    {
        "设备概览",
        "声音效果",
        "快捷操作",
        "双连接管理",
        "偏好设置"
    };
    string[] symbols =
    {
        "\uE80F",
        "\uE9D9",
        "\uE815",
        "\uE772",
        "\uE713"
    };
    static readonly int[] levels =
    {
        3,
        1,
        0,
        2,
        4
    };
    static readonly string[] effects =
    {
        "标准",
        "清澈人声",
        "超重低音",
        "清亮高音",
        "悠扬听书"
    };
    static readonly int[] effectIds =
    {
        0,
        1,
        2,
        3,
        5
    };
    static readonly string[] spaces =
    {
        "标准",
        "剧场",
        "音乐厅",
        "录音棚",
        "演唱会"
    };
    static readonly int[] spaceIds =
    {
        0,
        3,
        2,
        1,
        4
    };
    string fg, sub, bg, card, edge, accent, tint, track, side, positive;
    static FontFamily normal = new FontFamily("Segoe UI, Microsoft YaHei UI"), icons = new FontFamily("Segoe MDL2 Assets");
    static Brush Paint(string s)
    {
        if (s == null)
            return Brushes.Transparent;
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + s));
        b.Freeze();
        return b;
    }

    static T Add<T>(Panel parent, T child)
        where T : UIElement
    {
        parent.Children.Add(child);
        return child;
    }

    static StackPanel Stack(bool horiz = false)
    {
        return new StackPanel
        {
            Orientation = horiz ? Orientation.Horizontal : Orientation.Vertical
        };
    }

    static Thickness M(double x = 0, double y = 0)
    {
        return new Thickness(x, y, x, y);
    }

    static Grid Col(params double[] sizes)
    {
        var g = new Grid();
        foreach (double v in sizes)
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = v == 0 ? GridLength.Auto : v < 0 ? new GridLength(-v, GridUnitType.Star) : new GridLength(v) });
        return g;
    }

    static T Put<T>(Grid g, T child, int col)
        where T : UIElement
    {
        Grid.SetColumn(child, col);
        return Add(g, child);
    }

    TextBlock Txt(string s, double size = 14, string color = null, bool bold = false)
    {
        return new TextBlock
        {
            Text = s,
            FontSize = size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = Paint(color ?? fg),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
    }

    TextBlock Glyph(string s, double size, string color)
    {
        var t = Txt(s, size, color);
        t.FontFamily = icons;
        t.HorizontalAlignment = HorizontalAlignment.Center;
        return t;
    }

    Border Box(UIElement child, string color, double radius = 14, double px = 0, double py = 0)
    {
        return new Border
        {
            Child = child,
            CornerRadius = new CornerRadius(radius),
            Background = Paint(color),
            Padding = M(px, py)
        };
    }

    static ControlTemplate Round(double r)
    {
        return (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='shell' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='" + (int)r + "' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shell' Property='Opacity' Value='0.76'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='shell' Property='Opacity' Value='0.56'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='shell' Property='Opacity' Value='0.54'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
    }

    static Dictionary<int, ControlTemplate> templates = new Dictionary<int, ControlTemplate>();
    Button Btn(UIElement child, Action on, string color = null, int h = 36, int r = 9, string tip = null)
    {
        if (!templates.ContainsKey(r))
            templates[r] = Round(r);
        var b = new Button
        {
            Template = templates[r],
            Content = child,
            Background = Paint(color),
            Height = h > 0 ? h : double.NaN,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            Padding = M(7),
            ToolTip = tip,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (on != null)
            b.Click += (s, e) => on();
        else
            b.IsEnabled = false;
        return b;
    }

    Button LabelBtn(string text, Action on, bool primary = false)
    {
        var b = Btn(Txt(text, 13, primary ? "FFFFFF" : accent, true), on, primary ? "2272EB" : tint, 33);
        b.Padding = M(15);
        return b;
    }

    static int Val(Dictionary<int, byte[]> dict, int k, int slot = 0)
    {
        byte[] v;
        return dict.TryGetValue(k, out v) && v.Length > slot ? v[slot] : -1;
    }

    Dictionary<int, byte[]> Data
    {
        get
        {
            return preview ? demo : actual;
        }
    }

    int V(int k, int slot = 0)
    {
        return Val(Data, k, slot);
    }

    bool Can(int k)
    {
        return !busy && (preview || online) && Data.ContainsKey(k);
    }

    void InitDemo()
    {
        demo.Clear();
        demo[Wire.Battery] = new byte[] { 89, 88, 97, 0 };
        demo[Wire.Wear] = new byte[] { 12 };
        demo[Wire.ANC] = new byte[] { 0, 2, 1 };
        demo[Wire.EQ] = new byte[] { 2 };
        demo[Wire.Scene] = new byte[] { 1, 1 };
        demo[Wire.Game] = new byte[] { 0 };
        demo[Wire.Slide] = new byte[] { 3 };
        demo[Wire.Keys] = new byte[] { 7, 7 };
        demo[Wire.Double] = new byte[] { 3, 19 };
        demo[Wire.Triple] = new byte[] { 6, 6 };
        demo[Wire.Hold] = new byte[] { 11, 11 };
        demo[Wire.Dual] = new byte[] { 1 };
        demo[Wire.Devices] = new byte[] { 0 };
        mockLink = true;
    }

    bool mockLink;
    void ShowNote(string text)
    {
        quickDirty = true;
        notice = text;
        until = DateTime.Now.AddSeconds(3.5);
        if (toast != null)
        {
            toast.Text = text;
            toast.Visibility = Visibility.Visible;
        }
    }

    void Ui(Action a)
    {
        if (!Dispatcher.HasShutdownStarted)
            Dispatcher.BeginInvoke(a);
    }

    public void Broadcast(byte[] b, int bits)
    {
        bool diff = ble == null || !ble.Skip(8).Take(5).SequenceEqual(b.Skip(8).Take(5)) || (DateTime.Now - bleAt).TotalSeconds > 12;
        bool first = ble == null;
        ble = b;
        bleAt = DateTime.Now;
        if (diff)
        {
            if (!preview)
                refresh = true;
            BatteryUpdate();
            if (first && !wire.live && wire.auto)
                wire.Wake();
        }
    }

    void Change(int key, int slot, int val, string id = null)
    {
        if (!Can(key))
            return;
        if (preview)
        {
            if (key == Wire.Devices)
                mockLink = val == 1;
            else if (key == Wire.Dual)
            {
                demo[key][0] = (byte)val;
                if (val == 0)
                    mockLink = false;
            }
            else
                demo[key] = Wire.BuildValue(key, demo[key], slot, val);
            Render();
            RedrawQuick();
            return;
        }

        if (!wire.live)
        {
            ShowNote("蓝牙控制通道已断开");
            return;
        }

        if ((key == Wire.Dual || key == Wire.Devices) && MessageBox.Show(this, key == Wire.Dual ? (val == 0 ? "关闭双连接将断开手机，保留电脑连接。" : "是否开启双设备连接？") : (val == 1 ? "让耳机重新连接 vivo X90 Pro Plus？" : "断开耳机与 vivo X90 Pro Plus 的连接？配对记录会保留。"), "双连接管理", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        busy = wire.Queue(() => wire.Change(key, slot, val, id));
        ShowNote(busy ? "正在等待耳机确认…" : "请稍后重试");
        refresh = true;
    }

    void SetPreview()
    {
        if (busy)
            return;
        preview = !preview;
        if (preview)
            InitDemo();
        else
            wire.Refresh();
        notice = "";
        Render();
        RedrawQuick();
    }

    void Go(int n)
    {
        page = n;
        scroll = 0;
        Render(true);
    }

    static BitmapSource art;
    public Desk(VivoPopup pop, bool test) : base("vivo 耳机助手", false)
    {
        popup = pop;
        Title = "vivo 耳机助手";
        Width = Math.Min(1100, SystemParameters.WorkArea.Width - 16);
        Height = Math.Min(748, SystemParameters.WorkArea.Height - 18);
        MinWidth = Math.Min(930, SystemParameters.WorkArea.Width);
        MinHeight = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = normal;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        SourceInitialized += (o, e) => Finish(dark, mica ? 2 : 3);
        art = Artwork.ClosedCase();
        LoadPrefs(test);
        Closing += (s, e) =>
        {
            if (!quitting && !test)
            {
                e.Cancel = true;
                if (closeToTray)
                {
                    CloseQuick();
                    Hide();
                }
                else
                    Dispatcher.BeginInvoke(new Action(Quit));
            }
        };
        IsVisibleChanged += (s, e) =>
        {
            VisibilityPolicy();
        };
        StateChanged += (s, e) =>
        {
            if (pinned && WindowState == WindowState.Minimized)
                CloseQuick();
            VisibilityPolicy();
            if (WindowState != WindowState.Minimized)
                refresh = true;
        };
        wire.LidReply = (epoch, value) => Ui(() => popup.ReceiveLid(epoch, value));
        wire.Changed = (k, v) => Ui(() =>
        {
            if (k == Wire.Battery)
                rfAt = DateTime.Now;
            byte[] prev;
            bool change = !actual.TryGetValue(k, out prev) || !prev.SequenceEqual(v);
            actual[k] = v;
            if (k == Wire.Battery)
                BatteryUpdate();
            if (change && !preview)
                refresh = true;
        });
        wire.Link = (ok, txt) => Ui(() =>
        {
            popup.ControlLink(ok);
            if (!ok)
                actual.Clear();
            if (ok != online || txt != status)
                refresh = true;
            online = ok;
            status = txt;
            if (!ok)
            {
                busy = false;
                BatteryUpdate();
            }
        });
        wire.Done = msg => Ui(() =>
        {
            busy = false;
            ShowNote(msg);
            refresh = true;
        });
        wire.Missing = k => Ui(() =>
        {
            actual.Remove(k);
            if (k == Wire.Battery)
                BatteryUpdate();
            if (!preview)
                refresh = true;
        });
        wire.Refreshed = msg => Ui(() =>
        {
            if (!busy && !preview)
                ShowNote(msg);
        });
        tick = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(230)
        };
        tick.Tick += (s, e) =>
        {
            if (ble != null && (DateTime.Now - bleAt).TotalSeconds > 12)
            {
                ble = null;
                refresh = true;
                BatteryUpdate();
            }

            if (notice != "" && DateTime.Now > until)
            {
                notice = "";
                quickDirty = true;
                if (toast != null)
                    toast.Visibility = Visibility.Collapsed;
            }

            if (syncVolume != null && IsVisible && WindowState != WindowState.Minimized && DateTime.Now >= nextVolume)
            {
                nextVolume = DateTime.Now.AddSeconds(1);
                syncVolume();
            }

            QuickTick();
            if (refresh && !selecting && !changingVolume && IsVisible && Mouse.LeftButton != MouseButtonState.Pressed && !IsMouseCaptureWithin && WindowState != WindowState.Minimized)
            {
                refresh = false;
                Render();
            }
        };
        InitDemo();
        if (!test)
        {
            VisibilityPolicy();
            tick.Start();
            wire.Start(() => popup.Address);
            SetupEvents();
        }

        Render(true);
    }

    void Pref(string name, bool val)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(@"Software\VivoTWSLocal"))
            key.SetValue(name, val ? 1 : 0);
    }

    public void Quit()
    {
        if (quitting)
            return;
        quitting = true;
        wire.Dispose();
        popup.PrepareExit();
        Application.Current.Shutdown();
    }

    public void Reveal()
    {
        CloseQuick();
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        refresh = true;
    }

    void Colors()
    {
        fg = dark ? "F2F6FF" : "172338";
        sub = dark ? "A4B1C9" : "647389";
        bg = dark ? "111724" : "F5F7FB";
        side = dark ? "161E2E" : "FFFFFF";
        card = dark ? "AF233045" : "BEFFFFFF";
        edge = dark ? "34FFFFFF" : "B8FFFFFF";
        track = dark ? "8F0E1726" : "ACE3EBF8";
        tint = dark ? "A9385081" : "DCDFEBFF";
        accent = dark ? "84B7FF" : "1767DC";
        positive = dark ? "55E8AE" : "058455";
    }

    void Render(bool reset = false)
    {
        Colors();
        quickDirty = true;
        if (!reset && viewer != null)
            scroll = viewer.VerticalOffset;
        if (IsVisible)
            Finish(dark, mica ? 2 : 3);
        popup.UpdateGlassTheme(dark);
        var root = Col(186, -1);
        root.Background = Paint(dark ? "62122440" : "56EBF2FF");
        Content = root;
        root.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : new Thickness(0);
        var nav = new DockPanel();
        var rail = Box(nav, dark ? "3C071527" : "39F7FBFF", 0, 13, 18);
        rail.BorderThickness = new Thickness(0, 0, 1, 0);
        rail.BorderBrush = Paint(edge);
        Put(root, rail, 0);
        var foot = Stack();
        DockPanel.SetDock(foot, Dock.Bottom);
        Add(nav, foot);
        var links = Stack();
        Add(nav, links);
        var logo = Stack(true);
        logo.Margin = new Thickness(5, 6, 0, 38);
        var mark = Box(Glyph("\uE7F6", 21, "FFFFFF"), "2375ED", 11);
        mark.Width = 38;
        mark.Height = 38;
        Add(logo, mark);
        var brand = Add(logo, Txt("vivo 耳机助手", 17, fg, true));
        brand.Margin = new Thickness(9, 0, 0, 0);
        Add(links, logo);
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            bool sel = page == i;
            var line = Stack(true);
            var ico = Add(line, Glyph(symbols[i], 17, sel ? accent : sub));
            ico.Margin = M(10);
            Add(line, Txt(titles[i], 14.5, sel ? accent : fg, sel)).Margin = M(4);
            var b = Btn(line, () => Go(idx), sel ? tint : null, 45, 10);
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Margin = M(0, 3);
            if (!sel)
            {
                b.MouseEnter += (s, e) => b.Background = Paint(track);
                b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            }

            Add(i == 4 ? foot : links, b);
        }

        var pbtn = Btn(Txt(preview ? "退出预览" : "离线预览", 13, preview ? accent : sub), SetPreview, track, 34);
        pbtn.IsEnabled = !busy;
        Add(foot, pbtn).Margin = new Thickness(3, 6, 3, 4);
        var shell = new DockPanel();
        Put(root, shell, 1);
        var header = Col(0, -1, 0, 36, 38, 110, 40, 40, 40);
        header.Margin = new Thickness(23, 9, 12, 12);
        header.Height = 48;
        DockPanel.SetDock(header, Dock.Top);
        Add(shell, header);
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += (o, e) =>
        {
            if (e.ClickCount == 2)
                ToggleMax();
            else if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        };
        Put(header, Txt(titles[page], 23, fg, true), 0);
        toast = Put(header, Txt(notice, 12, accent), 1);
        toast.HorizontalAlignment = HorizontalAlignment.Right;
        toast.Margin = M(8);
        if (page != 0)
            Put(header, StatusLine(), 2).Margin = M(7);
        Put(header, IconBtn("\uE72C", "刷新状态", RefreshAll), 3);
        Put(header, IconBtn(dark ? "\uE706" : "\uE708", "切换浅色 / 深色", ChangeTheme), 4);
        var qb = Put(header, Btn(Pair("\uE9D9", "快捷设置", accent, 13), OpenPinned, card, 34, 10), 5);
        qb.Width = 104;
        Put(header, IconBtn("\uE921", "最小化", () => WindowState = WindowState.Minimized), 6);
        Put(header, IconBtn(WindowState == WindowState.Maximized ? "\uE923" : "\uE922", "最大化 / 还原", ToggleMax), 7);
        Put(header, IconBtn("\uE8BB", "关闭", Close), 8);
        viewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false
        };
        Add(shell, viewer);
        main = Stack();
        main.Margin = new Thickness(23, 0, 23, 12);
        main.MaxWidth = 1060;
        viewer.Content = main;
        if (!preview && !online && page != 4 && page != 0)
            Offline();
        syncVolume = null;
        if (page == 0)
        {
            Hero();
            Noise(main, false);
            Cards(main, false);
            VolumeLine();
        }

        if (page == 1)
            SoundPage(main);
        if (page == 2)
            Actions();
        if (page == 3)
            Multi();
        if (page == 4)
            Settings();
        viewer.ScrollToVerticalOffset(scroll);
    }
}
