// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;


using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Globalization;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;

class Motion
{
    public double a, b, t, d;
    public double At(double now)
    {
        double x = Math.Min(1, Math.Max(0, (now - t) / Math.Max(1, d)));
        return a + (b - a) * x * x * (3 - 2 * x);
    }
    public void To(double value, double when, double duration)
    {
        if (b == value)
            return;
        a = At(when);
        b = value;
        t = when;
        d = duration * Math.Max(.2, Math.Abs(b - a));
    }
}
class Stage : FrameworkElement
{
    public const int W = 440, H = 416;
    public int[] power = { 255, 255, 255 }; public int flags, bits = 7;
    public Motion lid = new Motion(), left = new Motion(), right = new Motion(), card = new Motion();
    public bool demo; public double now;
    static BitmapSource[] images
    {
        get
        {
            return Artwork.Images;
        }
    }
    static Brush B(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
        b.Freeze();
        return b;
    }
    static Brush faint = B("E0E6EB"), ink = B("18202B"), muted = B("586576"), green = B("09B776"), white = B("FFFFFF");
    static Typeface title = new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    static Typeface zh = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    static Pen P(Brush b, double w)
    {
        var p = new Pen(b, w);
        p.StartLineCap = p.EndLineCap = PenLineCap.Round;
        return p;
    }
    static void Text(DrawingContext c, string s, double x, double y, double fs, Brush b, bool bold)
    {
        var ft = new FormattedText(s, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, bold ? title : zh, fs, b, 1.0);
        c.DrawText(ft, new Point(x - ft.Width / 2, y - ft.Height / 2));
    }
    static RadialGradientBrush Aura(Color color)
    {
        var b = new RadialGradientBrush(color, Color.FromArgb(0, color.R, color.G, color.B));
        b.Freeze();
        return b;
    }
    static Brush shadow = Aura(Color.FromArgb(68, 37, 54, 74)), halo = Aura(Color.FromArgb(155, 203, 222, 248));
    static Brush cardFill = new LinearGradientBrush(Color.FromRgb(255, 255, 255), Color.FromRgb(245, 248, 252), 90);
    public static BitmapSource Bud(int n)
    {
        return images == null ? null : images[42 + n];
    }
    public static void Load()
    {
        Artwork.Load();
    }
    public Stage()
    {
        Width = W;
        Height = H;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }
    public void Update(int state, double time)
    {
        bits = state & 7;
        bool closed = (bits & 4) != 0;
        if (closed)
        {
            if ((bits & 1) != 0)
                left.To(0, time, 190);
            if ((bits & 2) != 0)
                right.To(0, time, 190);
            lid.To(0, time, 510);
            card.To(0, time + 390, 295);
        }
        else
        {
            card.To(1, time, 360);
            lid.To(1, time, 780);
            left.To((bits & 1) == 0 ? 1 : 0, time, 445);
            right.To((bits & 2) == 0 ? 1 : 0, time, 445);
        }
    }
    static void Ring(DrawingContext c, double x, int i, int value, bool charging, double progress)
    {
        double y = 290, r = 19.5;
        var color = value <= 15 ? B("F35145") : value <= 25 ? B("EDA51E") : green;
        c.DrawEllipse(null, P(faint, 3.6), new Point(x, y), r, r);
        if (value <= 100 && value > 0 && progress > 0)
        {
            double u = Math.Min(.99995, progress * value / 100.0), angle = u * 2 * Math.PI;
            var path = new StreamGeometry();
            using (var g = path.Open())
            {
                g.BeginFigure(new Point(x, y - r), false, false);
                g.ArcTo(new Point(x + Math.Sin(angle) * r, y - Math.Cos(angle) * r), new Size(r, r), 0, u > .5, SweepDirection.Clockwise, true, false);
            }
            c.DrawGeometry(null, P(color, 3.6), path);
        }
        if (i == 2)
        {
            c.DrawRoundedRectangle(null, P(ink, 1.65), new Rect(x - 9, y - 7, 18, 14), 4, 4);
            c.DrawLine(P(ink, 1.5), new Point(x - 9, y - 2.5), new Point(x + 9, y - 2.5));
            c.DrawEllipse(ink, null, new Point(x, y + 1.5), 1.2, 1.2);
        }
        else
            Text(c, i == 0 ? "L" : "R", x, y - 0.7, 16, ink, true);
        if (charging)
        {
            c.DrawEllipse(white, null, new Point(x + 15, y + 14), 9, 9);
            c.PushTransform(new TranslateTransform(x + 15, y + 14));
            c.DrawGeometry(green, null, Geometry.Parse("M2,-7 L-5,1 -1,1 -2,7 5,-1 1,-1 Z"));
            c.Pop();
        }
        Text(c, value > 100 ? "—" : value + "%", x, 331, 17, ink, true);
    }
    static void Product(DrawingContext c, double openness, double l, double r)
    {
        double apart = Math.Max(l, r);
        double scale = (.309 - .052 * apart);
        int idx = (int)Math.Round(openness * 40);
        c.DrawEllipse(shadow, null, new Point(220, 246 - 12 * apart), 99 - 18 * apart, 10);
        c.PushTransform(new TranslateTransform(220, 173 + 2 * apart));
        c.PushTransform(new ScaleTransform(scale, scale));
        c.PushTransform(new TranslateTransform(-720, -330));
        c.DrawImage(images[idx], new Rect(400, 0, 640, 636));
        if (openness > .0)
        {
            double reveal = Math.Min(1, Math.Max(0, (openness - .43) * 3));
            for (int side = 0; side < 2; side++)
            {
                double p = side == 0 ? l : r;
                if (p <= 0 || reveal <= 0)
                    continue;
                c.PushOpacity(Math.Min(1, p * 4) * reveal);
                c.PushClip(Geometry.Parse("M483,264 Q458,133 572,131 L868,131 Q982,133 957,264 Z"));
                c.PushClip(new RectangleGeometry(new Rect(720 + (side == 0 ? -270 : 0), 106, 270, 158)));
                c.DrawImage(images[41], new Rect(720 - 638 * 1.28, 97 - 486 * 1.28, 1440 * 1.28, 636 * 1.28));
                c.Pop();
                c.Pop();
                c.Pop();
            }
        }
        c.Pop();
        c.Pop();
        c.Pop();
        for (int side = 0; side < 2; side++)
        {
            double p = side == 0 ? l : r, sign = side == 0 ? -1 : 1;
            if (p <= 0)
                continue;
            double x = 220 + sign * (38 + 85 * p), y = 148 + 22 * p - 36 * Math.Sin(Math.PI * p);
            double height = 55 + 50 * p;
            c.PushOpacity(Math.Min(1, p * 3.5));
            c.DrawEllipse(shadow, null, new Point(x, 228), 32 * p, 5 * p);
            c.PushTransform(new TranslateTransform(x, y));
            c.PushTransform(new RotateTransform(sign * (6 + 23 * (1 - p))));
            c.DrawImage(images[42 + side], new Rect(-height * 126 / 364, -height / 2, height * 252 / 364, height));
            c.Pop();
            c.Pop();
            c.Pop();
        }
    }
    protected override void OnRender(DrawingContext c)
    {
        Draw(c, now);
    }
    public void Draw(DrawingContext c, double time)
    {
        double p = card.At(time);
        if (p <= 0)
            return;
        c.PushOpacity(p);
        c.PushTransform(new TranslateTransform(0, 65 * (1 - p)));
        c.PushTransform(new ScaleTransform(.92 + .08 * p, .92 + .08 * p, 220, 360));
        double shift = Artwork.Ready ? 0 : 150;
        var rect = new Rect(26, 19 + shift, 388, 352 - shift);
        for (int j = 1; j <= 22; j++)
        {
            double pad = j * .96;
            var b = new SolidColorBrush(Color.FromArgb((byte)Math.Max(1, 5 - j / 5), 14, 29, 50));
            c.DrawRoundedRectangle(b, null, new Rect(26 - pad, 29 + shift - pad, 388 + pad * 2, 352 - shift + pad * 2), 32 + pad, 32 + pad);
        }
        c.DrawRoundedRectangle(cardFill, P(B("220C1C32"), 1), rect, 32, 32);
        c.PushClip(new RectangleGeometry(rect, 32, 32));
        c.DrawEllipse(halo, null, new Point(220, 172), 220, 125);
        c.PushTransform(new TranslateTransform(0, shift));
        Text(c, "vivo TWS 4 Hi-Fi", 220, 49, 21, ink, true);
        string status = (bits & 4) != 0 ? "充电盒已合盖" : new[] { "双耳已取出", "右耳已取出", "左耳已取出", "双耳在盒内" }[bits & 3];
        Text(c, (demo ? "预览 · " : "") + status, 220, 77, 13, muted, false);
        c.DrawEllipse(B("EBEEF3"), null, new Point(381, 49), 13, 13);
        var pen = P(muted, 1.7);
        c.DrawLine(pen, new Point(377, 45), new Point(385, 53));
        c.DrawLine(pen, new Point(377, 53), new Point(385, 45));
        c.Pop();
        if (Artwork.Ready)
            Product(c, lid.At(time), left.At(time), right.At(time));
        for (int i = 0; i < 3; i++)
        {
            int j = new[] { 0, 2, 1 }[i];
            Ring(c, 114 + 106 * i, j, power[j], (flags & (1 << j)) != 0, Math.Min(1, lid.At(time) * 1.6));
        }
        c.Pop();
        c.Pop();
        c.Pop();
        c.Pop();
    }
}
// Fresh data and a new lid session are independent. A radio timeout never arms a popup.
class LidSession
{
    bool armed = true, dismissed;
    double outSince = -1;
    public bool Update(int bits, double t)
    {
        if ((bits & 4) != 0)
        {
            armed = true;
            dismissed = false;
            outSince = -1;
            return false;
        }
        bool start = armed && !dismissed && (bits & 3) != 0;
        armed = false;
        if ((bits & 3) != 0)
            outSince = -1;
        else if (outSince < 0)
            outSince = t;
        return start;
    }
    public void Dismiss()
    {
        dismissed = true;
        armed = false;
    }
    public bool Expired(double now)
    {
        return outSince >= 0 && now - outSince >= 5000;
    }
}
partial class VivoPopup
{
    Window win; Stage stage = new Stage(); Forms.NotifyIcon icon; BluetoothLEAdvertisementWatcher radio;
    DispatcherTimer timer = new DispatcherTimer(); Stopwatch clock = Stopwatch.StartNew();
    string paired = ""; double protectUntil, last = -30000, candidateTime, until, previewAt = -1;
    int candidate = -1, stable = 7, confirmed; bool shown, closing; readonly LidSession session = new LidSession();
    int[] sequence = { 3, 2, 0, 1, 3, 7 };
    int[] times = { 0, 1800, 3200, 4800, 6200, 7800 };
    int step;

    void ReadDevice()
    {
        HashSet<string> found = new HashSet<string>();
        using (var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\BTHENUM"))
        {
            if (root != null)
                foreach (string name in root.GetSubKeyNames())
                {
                    if (!name.StartsWith("Dev_", StringComparison.OrdinalIgnoreCase))
                        continue;
                    using (var node = root.OpenSubKey(name))
                    {
                        foreach (string id in node.GetSubKeyNames())
                            using (var key = node.OpenSubKey(id))
                            {
                                if (key != null && (string)key.GetValue("FriendlyName") == "vivo TWS 4 Hi-Fi")
                                    found.Add(name.Substring(4));
                            }
                    }
                }
        }
        paired = found.Count == 1 ? new List<string>(found)[0] : "";
    }
    void Listen()
    {
        ReadDevice();
        radio = new BluetoothLEAdvertisementWatcher();
        radio.ScanningMode = BluetoothLEScanningMode.Passive;
        radio.Received += (sender, e) =>
        {
            foreach (var item in e.Advertisement.ManufacturerData)
            {
                if (item.CompanyId != 2103 || item.Data.Length != 18)
                    continue;
                var b = new byte[18];
                using (var reader = DataReader.FromBuffer(item.Data))
                    reader.ReadBytes(b);
                if (b[0] != 8 || b[1] != 1 || b[13] != 128 || !paired.Equals(BitConverter.ToString(b, 2, 6).Replace("-", ""), StringComparison.OrdinalIgnoreCase))
                    continue;
                if (sender == radio && !win.Dispatcher.HasShutdownStarted)
                    win.Dispatcher.BeginInvoke(new Action(() => { if (sender == radio) Receive(b); }));
            }
        };
        radio.Start();
    }
    void Display()
    {
        if (shown)
            return;
        Rect area = SystemParameters.WorkArea;
        win.Left = Math.Round(area.Left + (area.Width - Stage.W) / 2);
        win.Top = Math.Round(area.Bottom - Stage.H + 24);
        win.Show();
        shown = true;
    }
    void Animate(int value, double t)
    {
        if ((value & 4) == 0)
            Display();
        timer.Start();
        stage.Update(value, t);
        timer.Interval = TimeSpan.FromMilliseconds(15);
        until = t + 900;
        closing = (value & 4) != 0;

    }
    void Receive(byte[] b)
    {
        ReceiveAt(b, clock.Elapsed.TotalMilliseconds);
    }
    bool replay = false;
    void ReceiveAt(byte[] b, double t)
    {
        if (t - last > 12000)
        {
            candidate = -1;
            confirmed = 0;
        }
        last = t;
        int s = b[8] & 7;


        if ((stable & 4) != 0 && (s & 4) == 0 && (candidate & 4) != 0)
            protectUntil = t + 2200;
        if ((b[8] & 16) != 0 && (s & 4) == 0)
            protectUntil = 0;
        if (t < protectUntil && (s & 4) == 0 && s != 3 && (stable == 3 || candidate == 3))
            return;
        if (candidate != s)
        {
            candidate = s;
            candidateTime = t;
            confirmed = 1;
        }
        else
            confirmed++;
        bool closed = (s & 4) != 0;
        if (closed && (stable & 4) == 0 && (confirmed < 2 || t - candidateTime < 60))
            return;
        if (s != stable && !closed && (confirmed < 2 || t - candidateTime < ((stable & 4) != 0 ? 120 : 210)))
            return;
        bool change = stable != s;

        stable = s;
        if (MainDesk != null)
            MainDesk.Broadcast(b, s);
        bool start = session.Update(s, t);
        if (!Enabled)
            return;
        if (previewAt >= 0)
            return;
        if (!start && (!shown || closing) && !closed)
            return;
        int[] vals = { b[11], b[10], b[9] };
        bool powerChange = stage.flags != (b[12] & 7);
        stage.flags = b[12] & 7;
        for (int j = 0; j < 3; j++)
        {
            powerChange |= stage.power[j] != vals[j];
            stage.power[j] = vals[j];
        }
        if (replay)
        {
            if (start)
                Console.WriteLine("open");
            if (change)
                Console.WriteLine("state=" + s);
            shown = !closed;
            return;
        }
        if (start || (change && shown && !closing))
            Animate(s, t);
        if (powerChange && shown)
            stage.InvalidateVisual();
    }
    void HideCard()
    {
        timer.Interval = TimeSpan.FromMilliseconds(250);
        if (previewAt < 0 && (stable & 4) == 0)
            session.Dismiss();
        previewAt = -1;
        stage.demo = false;
        shown = false;
        win.Hide();
        stage.card = new Motion();
        stage.lid = new Motion();
        stage.left = new Motion();
        stage.right = new Motion();
        timer.Stop();
    }
    void Preview()
    {
        HideCard();
        timer.Interval = TimeSpan.FromMilliseconds(15);
        timer.Start();
        previewAt = clock.Elapsed.TotalMilliseconds;
        step = 0;
        stage.demo = true;
        stage.flags = 0;
        stage.power = new[] { 92, 87, 75 };
    }
    void Tick(object sender, EventArgs ev)
    {
        double t = clock.Elapsed.TotalMilliseconds;
        if (previewAt >= 0)
        {
            if (step < times.Length && t - previewAt >= times[step])
            {
                Animate(sequence[step], t);
                step++;
            }
            if (t - previewAt >= 8750)
            {
                HideCard();
            }
        }
        if (!shown)
            return;
        if (!stage.demo && !closing && (session.Expired(t) || t - last > 12000))
        {
            timer.Interval = TimeSpan.FromMilliseconds(15);
            session.Dismiss();
            stage.card.To(0, t, 320);
            closing = true;
            until = t + 400;
        }
        if (t <= until)
        {
            stage.now = t;
            stage.InvalidateVisual();
        }
        else if (closing)
        {
            win.Hide();
            shown = false;
            timer.Stop();
            timer.Interval = TimeSpan.FromMilliseconds(250);
        }
        else if (stage.now < until)
        {
            stage.now = until;
            stage.InvalidateVisual();
            if (!stage.demo)
                timer.Interval = TimeSpan.FromMilliseconds(250);
        }
    }
    void Launch()
    {
        win = new Window { Content = stage, Width = Stage.W, Height = Stage.H, AllowsTransparency = true, WindowStyle = WindowStyle.None, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, WindowStartupLocation = WindowStartupLocation.Manual };
        win.MouseLeftButtonDown += (s, e) => { if ((e.GetPosition(stage) - new Point(381, Artwork.Ready ? 49 : 199)).Length <= 21) HideCard(); };
        win.MouseMove += (s, e) => { stage.Cursor = (e.GetPosition(stage) - new Point(381, Artwork.Ready ? 49 : 199)).Length <= 21 ? Cursors.Hand : Cursors.Arrow; };
        win.KeyDown += (s, e) => { if (e.Key == Key.Escape) HideCard(); };
        win.Closing += (s, e) => { if (!win.Dispatcher.HasShutdownStarted && !exiting) { e.Cancel = true; HideCard(); } };
        icon = new Forms.NotifyIcon();
        icon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        icon.Text = "vivo 耳机助手 · 单击快捷设置，双击主界面";
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开 vivo 耳机助手", null, (s, e) => MainDesk.Reveal());
        menu.Items.Add("预览取放动画", null, (s, e) => Preview());
        menu.Items.Add("隐藏本次弹窗", null, (s, e) => HideCard());
        menu.Items.Add("重新监听", null, (s, e) => { Restart(); });
        menu.Items.Add("退出 vivo 耳机助手", null, (s, e) => { exiting = true; MainDesk.Quit(); });
        icon.ContextMenuStrip = menu;
        HookTray();
        icon.Visible = true;
        timer.Interval = TimeSpan.FromMilliseconds(250);
        timer.Tick += Tick;
        try
        {
            Listen();
        }
        catch { ReadDevice(); }
        Application.Current.Exit += (s, e) => { timer.Stop(); if (radio != null) radio.Stop(); icon.Visible = false; icon.Dispose(); };
    }
    bool exiting;
}
