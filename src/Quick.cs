// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

partial class VivoPopup
{
    DispatcherTimer single;
    System.Drawing.Point anchor;
    void HookTray()
    {
        single = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime) };
        single.Tick += (s, e) => { single.Stop(); if (MainDesk != null) MainDesk.OpenQuick(anchor); };
        icon.MouseDown += (s, e) =>
        {
            if (MainDesk == null)
                return;
            single.Stop();
            if (e.Button == Forms.MouseButtons.Right)
            {
                MainDesk.CloseQuick();
                return;
            }
            if (e.Button != Forms.MouseButtons.Left || e.Clicks > 1)
                return;
            anchor = Forms.Cursor.Position;
            if (MainDesk.ToggleOff(anchor))
                return;
            single.Start();
        };
        icon.MouseDoubleClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) { single.Stop(); MainDesk.Reveal(); } };
    }
}
partial class Desk
{
    Window fly;
    bool quickDirty;
    int pane;
    DateTime lostAt, volumeDue;
    System.Drawing.Point lossPoint;
    Action syncQuickVolume;
    bool QuickVisible
    {
        get
        {
            return fly != null && fly.IsVisible;
        }
    }
    public bool ToggleOff(System.Drawing.Point at)
    {
        if (QuickVisible)
        {
            CloseQuick();
            return true;
        }
        return (DateTime.UtcNow - lostAt).TotalMilliseconds < 200 && Math.Abs(lossPoint.X - at.X) < 8 && Math.Abs(lossPoint.Y - at.Y) < 8;
    }
    public void CloseQuick()
    {
        if (QuickVisible)
            fly.Hide();
        syncQuickVolume = null;
        VisibilityPolicy();
        changingVolume = false;
    }
    void OpenPage(int n)
    {
        CloseQuick();
        Go(n);
        Reveal();
    }
    public void OpenWhenReady()
    {
        var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        int n = 0;
        wait.Tick += (s, e) =>
        {
            if (++n < 16 && actual.Count < Wire.Fields.Length)
                return;
            wait.Stop();
            var r = Forms.Screen.PrimaryScreen.WorkingArea;
            OpenQuick(new System.Drawing.Point(r.Right - 6, r.Bottom + 4));
        };
        wait.Start();
    }
    public void OpenQuick(System.Drawing.Point pt)
    {
        if (QuickVisible)
        {
            CloseQuick();
            return;
        }
        if (fly == null)
        {
            fly = new Window { Title = "vivo 耳机助手 · 快捷设置", AllowsTransparency = true, WindowStyle = WindowStyle.None, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual, FontFamily = normal, UseLayoutRounding = true, SnapsToDevicePixels = true };
            TextOptions.SetTextFormattingMode(fly, TextFormattingMode.Display);
            fly.Deactivated += (s, e) => { if (QuickVisible) { lostAt = DateTime.UtcNow; lossPoint = Forms.Cursor.Position; CloseQuick(); } };
            fly.Closing += (s, e) => { if (!quitting && !Dispatcher.HasShutdownStarted) { e.Cancel = true; CloseQuick(); } };
            fly.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { e.Handled = true; CloseQuick(); } else if (e.Key == Key.Back && pane != 0) { pane = 0; RedrawQuick(); } };
        }
        pane = 0;
        var wa = Forms.Screen.FromPoint(pt).WorkingArea;
        var src = HwndSource.FromHwnd(new WindowInteropHelper(fly).EnsureHandle());
        var mat = src.CompositionTarget.TransformFromDevice;
        var a = mat.Transform(new Point(wa.Left, wa.Top));
        var b = mat.Transform(new Point(wa.Right, wa.Bottom));
        var pin = mat.Transform(new Point(pt.X, pt.Y));
        fly.Width = Math.Min(414, b.X - a.X);
        fly.Height = Math.Min(Artwork.Ready ? 568 : 520, b.Y - a.Y);
        double left = pin.X - fly.Width / 2;
        if (pin.X < a.X)
            left = a.X;
        else if (pin.X > b.X)
            left = b.X - fly.Width;
        fly.Left = Math.Round(Math.Max(a.X, Math.Min(b.X - fly.Width, left)));
        fly.Top = Math.Round(pin.Y < a.Y ? a.Y : b.Y - fly.Height);
        fly.Content = QuickContent(fly.Width, fly.Height);
        quickDirty = false;
        fly.Show();
        fly.Activate();
        var move = new TranslateTransform();
        ((FrameworkElement)fly.Content).RenderTransform = move;
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(155)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
        fly.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(125)) { FillBehavior = FillBehavior.Stop });
        VisibilityPolicy();
    }
    void QuickTick()
    {
        if (!QuickVisible)
            return;
        if (refresh)
            quickDirty = true;
        if (!IsVisible || WindowState == WindowState.Minimized)
            refresh = false;
        if (changingVolume || Mouse.LeftButton == MouseButtonState.Pressed || fly.IsMouseCaptureWithin)
            return;
        if (quickDirty)
            RedrawQuick();
        if (syncQuickVolume != null && DateTime.Now >= volumeDue)
        {
            syncQuickVolume();
            volumeDue = DateTime.Now.AddMilliseconds(700);
        }
    }
    void RedrawQuick()
    {
        if (!QuickVisible)
            return;
        quickDirty = false;
        fly.Content = QuickContent(fly.Width, fly.Height);
    }
    Button QButton(string glyph, string text, Action act)
    {
        var line = Stack(true);
        Add(line, Glyph(glyph, 15, accent)).Margin = new Thickness(0, 0, 7, 0);
        Add(line, Txt(text, 13, accent, true));
        return Btn(line, act, tint, 34, 10);
    }
    void Line(Panel p, int margin)
    {
        Add(p, new Border { Height = 1, Background = Paint(edge), Margin = M(0, margin) });
    }
    void QuickProducts(Panel p)
    {
        var g = new UniformGrid { Columns = 3, Rows = 1 };
        var tile = Box(g, null, 14, 3, 10);
        tile.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(dark ? "#263858" : "#EAF4FF"), (Color)ColorConverter.ConvertFromString(dark ? "#202B41" : "#E4ECFE"), 25);
        Add(p, tile).Margin = new Thickness(0, 8, 0, 12);
        foreach (int j in new[] { 0, 2, 1 })
        {
            bool box = j == 2;
            var unit = Add(g, Stack());
            if (Artwork.Ready)
            {
                var img = Add(unit, new Image { Source = box ? art : Stage.Bud(j), Height = 57, Stretch = Stretch.Uniform, RenderTransformOrigin = new Point(.5, .5) });
                if (!box)
                    img.RenderTransform = new RotateTransform(j == 0 ? -10 : 10);
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                Add(unit, new Ellipse { Height = 6, Width = box ? 84 : 43, Fill = new RadialGradientBrush(Color.FromArgb(66, 35, 55, 80), System.Windows.Media.Colors.Transparent), Margin = new Thickness(0, 1, 0, 3) });
            }
            bool fromBle = !preview && ble != null;
            int v = V(Wire.Battery, j), flag = V(Wire.Battery, 3);
            if (fromBle && (box || v < 0 || v > 100 || bleAt >= rfAt))
            {
                v = ble[new[] { 11, 10, 9 }[j]];
                flag = ble[12];
            }
            bool valid = v >= 0 && v <= 100;
            bool charge = valid && flag >= 0 && (flag & (1 << j)) != 0;
            var row = Add(unit, Stack(true));
            row.HorizontalAlignment = HorizontalAlignment.Center;
            var ring = Add(row, new Grid { Width = 18, Height = 18, Margin = new Thickness(0, 0, 5, 0) });
            Add(ring, new Ellipse { Stroke = Paint(dark ? "4C5A71" : "C7D4E6"), StrokeThickness = 2.4 });
            if (valid && v > 0)
            {
                double t = Math.Min(.9999, v / 100.0) * Math.PI * 2;
                var arc = new StreamGeometry();
                using (var c = arc.Open())
                {
                    c.BeginFigure(new Point(9, 1.2), false, false);
                    c.ArcTo(new Point(9 + Math.Sin(t) * 7.8, 9 - Math.Cos(t) * 7.8), new Size(7.8, 7.8), 0, v > 50, SweepDirection.Clockwise, true, false);
                }
                Add(ring, new System.Windows.Shapes.Path { Data = arc, Stroke = Paint(v <= 15 ? "F25552" : v <= 25 ? "F69C2E" : dark ? "4ADEAC" : "08AF77"), StrokeThickness = 2.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            }
            if (charge)
                Add(ring, Glyph("\uE945", 10, positive));
            Add(row, Txt(valid ? v + "%" : "—", 15, fg, true));
            int wear = V(Wire.Wear);
            string caption = box ? "充电盒" : j == 0 ? "左耳" : "右耳";
            string info = charge ? "充电中" : box ? (!valid ? "开盖查看" : "") : fromBle && (ble[8] & (1 << j)) != 0 ? "盒内" : wear < 0 ? "" : (wear & (4 << j)) != 0 ? "佩戴中" : "未佩戴";
            Add(unit, Txt(caption + (info == "" ? "" : " · " + info), 11, sub)).HorizontalAlignment = HorizontalAlignment.Center;
        }
    }
    void QRow(Panel p, string symbol, string color, string name, string val, int target, bool enabled)
    {
        var g = Col(32, -1, 0, 22);
        var mark = Put(g, Box(Glyph(symbol, 14, "FFFFFF"), color, 7), 0);
        mark.HorizontalAlignment = HorizontalAlignment.Left;
        mark.Height = mark.Width = 25;
        Put(g, Txt(name, 13.5, fg, true), 1);
        Put(g, Txt(val, 13, sub), 2);
        Put(g, Glyph("\uE76C", 11, sub), 3).HorizontalAlignment = HorizontalAlignment.Right;
        var b = Btn(g, () => { pane = target; RedrawQuick(); }, null, 42, 8);
        b.IsEnabled = enabled;
        b.Padding = M(3);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.MouseEnter += (s, e) => b.Background = Paint(track);
        b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
        Add(p, b);
    }
    void QPick(Panel p, string title, string[] labels, int[] values, int key, int slot)
    {
        var hdr = Col(40, -1);
        Put(hdr, Btn(Glyph("\uE72B", 16, accent), () => { pane = 0; RedrawQuick(); }, track, 33, 10, "返回"), 0);
        Put(hdr, Txt(title, 16, fg, true), 1).Margin = M(13);
        Add(p, hdr).Margin = M(0, 8);
        for (int i = 0; i < labels.Length; i++)
        {
            int value = values[i];
            bool sel = V(key, slot) == value;
            if (key == Wire.Scene)
                sel = value < 0 ? V(key) == 0 : V(key) == 1 && sel;
            if (key == Wire.ANC && V(key) != (slot == 1 ? 0 : 2))
                sel = false;
            var g = Col(-1, 22);
            Put(g, Txt(labels[i], 14, sel ? accent : fg, sel), 0);
            if (sel)
                Put(g, Glyph("\uE73E", 15, accent), 1);
            var item = Btn(g, () =>
            {
                pane = 0;
                if (value < 0)
                    Change(key, 0, 0);
                else
                    Change(key, slot, value);
                RedrawQuick();
            }, sel ? tint : null, 41, 9);
            item.IsEnabled = Can(key);
            item.Padding = M(13);
            item.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            item.MouseEnter += (s, e) => item.Background = Paint(sel ? tint : track);
            item.MouseLeave += (s, e) => item.Background = Paint(sel ? tint : null);
            Add(p, item).Margin = M(0, 1);
        }
    }
    FrameworkElement QuickContent(double width, double height)
    {
        syncQuickVolume = null;
        bool saved = dark;
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (k != null && theme == 0)
                    dark = (int)k.GetValue("AppsUseLightTheme", 1) == 0;
            }
        }
        catch { }
        Colors();
        var container = new Grid { Width = width, Height = height };
        var dock = new DockPanel();
        var frame = Box(dock, card, 22, 18, 14);
        frame.BorderBrush = Paint(edge);
        frame.BorderThickness = new Thickness(1);
        frame.Margin = new Thickness(18, 14, 18, 20);
        frame.Effect = new DropShadowEffect { Color = Color.FromRgb(16, 30, 58), BlurRadius = 21, Opacity = .24, ShadowDepth = 4, Direction = 270 };
        Add(container, frame);
        var title = Col(-1, 0, 35);
        var heading = Stack();
        Add(heading, Txt("vivo TWS 4 Hi-Fi", 18, fg, true));
        var state = Stack(true);
        Add(state, new Ellipse { Width = 6, Height = 6, Fill = Paint(preview ? "F6A23C" : online ? "0CB37A" : "94A0B3"), Margin = new Thickness(1, 1, 6, 0) });
        Add(state, Txt(preview ? "离线预览 · 不写入设备" : online ? "已连接" : status, 12, sub));
        Add(heading, state).Margin = new Thickness(0, 3, 0, 0);
        Put(title, heading, 0);
        Put(title, Btn(Glyph("\uE72C", 14, sub), () => { if (preview) InitDemo(); else wire.Refresh(); ShowNote(preview ? "预览已重置" : "正在刷新"); }, null, 32, 10, "刷新状态"), 1).Width = 33;
        Put(title, Btn(Glyph("\uE711", 13, sub), CloseQuick, track, 30, 15, "收起"), 2).Width = 30;
        DockPanel.SetDock(title, Dock.Top);
        Add(dock, title);
        var bottom = Stack();
        DockPanel.SetDock(bottom, Dock.Bottom);
        Add(dock, bottom);
        var foot = Col(-1, 9, -1);
        Put(foot, QButton("\uE772", "双连接管理", () => OpenPage(3)), 0);
        Put(foot, QButton("\uE713", "更多设置", () => OpenPage(0)), 2);
        if (!String.IsNullOrEmpty(notice))
        {
            var note = Txt(notice, 12, accent);
            note.Margin = M(0, 5);
            note.HorizontalAlignment = HorizontalAlignment.Center;
            Add(bottom, note);
        }
        Add(bottom, foot);
        var p = Stack();
        var scroller = new ScrollViewer { Content = p, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Add(dock, scroller);
        if (!preview && !online)
            pane = 0;
        if (pane == 0)
        {
            QuickProducts(p);
            int mode = V(Wire.ANC);
            int[] modes = { 1, 2, 0 };
            Add(p, Tabs(new[] { "关闭", "通透", "降噪" }, Array.IndexOf(modes, mode), i => Change(Wire.ANC, 0, modes[i]), Can(Wire.ANC)));
            if (preview || online)
            {
                var ns = new[] { "常规", "轻度", "深度 · 通用", "自动调节", "均衡 · 实验", "深度 · 飞机", "深度 · 地铁", "深度 · 公交" };
                int lev = V(Wire.ANC, 1);
                if (mode == 2)
                    QRow(p, "\uE7F6", "2576EE", "通透效果", V(Wire.ANC, 2) == 2 ? "人声增强" : "标准通透", 2, Can(Wire.ANC));
                else
                    QRow(p, "\uE9D9", "2576EE", mode == 1 ? "降噪预设" : "降噪效果", lev >= 0 && lev < 8 ? ns[lev] : "未读取", 1, Can(Wire.ANC));
                QRow(p, "\uE8D6", "8663D7", "DeepX 音效", NameOf(effects, effectIds, Wire.EQ), 3, Can(Wire.EQ));
                QRow(p, "\uE909", "387DAD", "3D 全景音频", V(Wire.Scene) == 0 ? "关闭" : NameOf(spaces, spaceIds, Wire.Scene, 1), 4, Can(Wire.Scene));
                var game = Col(32, -1, 0);
                game.Height = 42;
                game.Margin = M(3);
                var gm = Put(game, Box(Glyph("\uE7FC", 15, "FFFFFF"), "108D89", 7), 0);
                gm.Width = gm.Height = 25;
                gm.HorizontalAlignment = HorizontalAlignment.Left;
                Put(game, Txt("游戏低延时", 13.5, fg, true), 1);
                if (V(Wire.Game) >= 0)
                    Put(game, Switch(V(Wire.Game) == 1, () => Change(Wire.Game, 0, 1 - V(Wire.Game)), Can(Wire.Game)), 2);
                else
                    Put(game, Txt("未读取", 12, sub), 2);
                Add(p, game);
            }
            else
            {
                var helper = Stack();
                Add(helper, Txt("请开盖并将耳机连接到这台电脑", 13, sub)).HorizontalAlignment = HorizontalAlignment.Center;
                Add(helper, LabelBtn("打开蓝牙设置", () => { CloseQuick(); Bluetooth(); })).Margin = new Thickness(20, 13, 20, 0);
                Add(p, helper).Margin = M(0, 26);
            }
            Line(p, 5);
            VolumeLine(p);
        }
        else if (pane == 1)
            QPick(p, "降噪效果", new[] { "自动调节", "轻度降噪", "常规降噪", "深度 · 通用", "深度 · 飞机", "深度 · 地铁", "深度 · 公交", "均衡降噪 · 实验" }, new[] { 3, 1, 0, 2, 5, 6, 7, 4 }, Wire.ANC, 1);
        else if (pane == 2)
            QPick(p, "通透效果", new[] { "标准通透", "人声增强" }, new[] { 1, 2 }, Wire.ANC, 2);
        else if (pane == 3)
            QPick(p, "DeepX 立体声效", effects, effectIds, Wire.EQ, 0);
        else if (pane == 4)
            QPick(p, "3D 全景音频", new[] { "关闭", "标准", "剧场", "音乐厅", "录音棚", "演唱会" }, new[] { -1, 0, 3, 2, 1, 4 }, Wire.Scene, 1);
        dark = saved;
        Colors();
        return container;
    }
    void QuickProof()
    {
        preview = true;
        for (int i = 0; i < 5; i++)
        {
            pane = i;
            var el = QuickContent(414, 568);
            var size = new Size(414, 568);
            el.Measure(size);
            el.Arrange(new Rect(size));
            el.UpdateLayout();
            var bmp = new RenderTargetBitmap(828, 1136, 192, 192, PixelFormats.Pbgra32);
            bmp.Render(el);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var fs = File.Create("bin/tray" + i + ".png"))
                enc.Save(fs);
        }
        pane = 0;
    }
}
