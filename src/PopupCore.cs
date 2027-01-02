// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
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

partial class Stage : FrameworkElement
{
    public const int W = 406, H = 390;
    public int[] power =
    {
        255,
        255,
        255
    };
    public int flags, bits = 7;
    public Motion lid = new Motion(), left = new Motion(), right = new Motion(), card = new Motion();
    public bool demo;
    public double now;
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
    public static BitmapSource Bud(int n)
    {
        return Artwork.Ready ? images[42 + n] : null;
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
}

// A timeout alone is not a new lid event. Require fresh evidence from the case.
class LidSession
{
    bool armed = true, dismissed;
    int lastInBox = -1;
    double lastMove = -1;
    public bool Update(int bits, double t)
    {
        if ((bits & 4) != 0)
        {
            armed = true;
            dismissed = false;
            lastInBox = -1;
            lastMove = -1;
            return false;
        }

        int inBox = bits & 3;
        bool start = armed && !dismissed && inBox != 0;
        armed = false;
        // Opening with both buds docked is not a removal. Only real changes restart the timer.
        if (inBox != lastInBox)
        {
            if (lastInBox != -1 || inBox != 3)
                lastMove = t;
            lastInBox = inBox;
        }

        return start;
    }

    public void Dismiss()
    {
        dismissed = true;
        armed = false;
    }

    public void Rearm()
    {
        armed = true;
        dismissed = false;
        lastInBox = -1;
        lastMove = -1;
    }

    public bool Expired(double now)
    {
        return lastMove >= 0 && now - lastMove >= 5000;
    }
}

partial class VivoPopup
{
    Window win;
    Stage stage = new Stage();
    Forms.NotifyIcon icon;
    BluetoothLEAdvertisementWatcher radio;
    DispatcherTimer timer = new DispatcherTimer();
    Stopwatch clock = Stopwatch.StartNew();
    string paired = "";
    double protectUntil, last = -30000, candidateTime, until, previewAt = -1;
    int candidate = -1, stable = 7, confirmed;
    bool shown, closing;
    readonly LidSession session = new LidSession();
    bool resumeBurst, closeHint, openingHint, openedWithBoth;
    int[] sequence =
    {
        3,
        2,
        0,
        1,
        3,
        7
    };
    int[] times =
    {
        0,
        1800,
        3200,
        4800,
        6200,
        7800
    };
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
                    win.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (sender == radio)
                            Receive(b);
                    }));
            }
        };
        radio.Start();
    }

    void Display()
    {
        if (shown)
            return;
        PlacePopup();
        win.Show();
        shown = true;
        FinishPopup();
    }

    int queuedClose = -1;
    double closeAt;
    void Animate(int value, double t)
    {
        queuedClose = -1;
        if ((value & 4) == 0)
            Display();
        // Both BLE and RFCOMM closures carry the final dock mask. Commit the
        // radio state immediately, but finish any missing removal on screen first.
        if (!stage.demo && shown && !closing && (value & 4) != 0 && (value & 3) != 3)
        {
            int docked = value & 3;
            bool missing = (stage.bits & ~docked & 3) != 0;
            if (missing)
            {
                // Avoid hiding the entire exit motion behind a lid still opening.
                double visibleAt = stage.lid.t + stage.lid.d * .5;
                stage.Update(docked, Math.Max(t, visibleAt));
            }

            double finish = t;
            if ((docked & 1) == 0)
                finish = Math.Max(finish, stage.left.t + stage.left.d);
            if ((docked & 2) == 0)
                finish = Math.Max(finish, stage.right.t + stage.right.d);
            if (finish > t)
            {
                queuedClose = value;
                closeAt = finish + 65;
                closing = true;
                timer.Interval = TimeSpan.FromMilliseconds(15);
                until = closeAt + 900;
                timer.Start();
                return;
            }
        }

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
    const double MoveDelay = 210;
    readonly DispatcherTimer debounce = new DispatcherTimer();
    byte[] pendingMove;
    double moveDue, openingUntil;
    public VivoPopup()
    {
        probeTimer.Tick += (sender, args) => PollCase();
        debounce.Tick += (sender, args) => FinishMove(clock.Elapsed.TotalMilliseconds);
    }

    void CancelMove()
    {
        debounce.Stop();
        pendingMove = null;
    }

    void FinishMove(double now)
    {
        if (pendingMove == null)
            return;
        if (now < moveDue)
        {
            if (!replay)
                debounce.Interval = TimeSpan.FromMilliseconds(Math.Ceiling(moveDue - now));
            return;
        }

        byte[] frame = pendingMove;
        CancelMove();
        // Time passing confirms an existing pair of samples. It isn't a new packet.
        if (candidate == (frame[8] & 7) && confirmed >= 2 && candidate != stable && now - last < 12000)
            ApplyState(frame, now);
    }

    void ReceiveAt(byte[] b, double t)
    {
        if (replay && pendingMove != null && t > moveDue)
            FinishMove(moveDue);
        int s = b[8] & 7;
        double gap = t - last;
        if (FilterLidPacket(s, t, gap))
            return;
        bool closed = (s & 4) != 0;
        if (pendingMove != null && (candidate != s || gap > 12000))
            CancelMove();
        if (!closed && candidate >= 4 && (stable & 4) == 0 && confirmed == 1 && gap >= 800)
            closeHint = true;
        if (gap > 12000)
        {
            resumeBurst = last >= 0 && !closed && (stable & 4) == 0;
            candidate = -1;
            confirmed = 0;
            openingHint = false;
        }

        last = t;
        // A single close sample followed by radio silence is useful on the next
        // confirmed opening, but never close/reopen on a single transient sample.
        if (closed)
        {
            resumeBurst = false;
            openingHint = false;
            closeHint = false;
        }

        if (resumeBurst && s != 0 && (b[8] & 16) == 0 && (b[14] & 64) != 0)
            openingHint = true;
        // Start the same debounce window on the first sample, even when the
        // preceding close was lost. Repeated advertisements must not extend it.
        bool opening = (stable & 4) != 0 || resumeBurst || closeHint;
        if (opening && !closed && (candidate & 4) != 0)
        {
            openingUntil = protectUntil = t + 2200;
            openedWithBoth = s == 3;
        }

        if ((b[8] & 16) != 0 && (s & 4) == 0)
            protectUntil = 0;
        if (candidate != s)
        {
            WatchSide(s, t, false);
            candidate = s;
            candidateTime = t;
            confirmed = 1;
        }
        else
            confirmed++;
        double span = t - candidateTime;
        // During startup a false removal persisted for 723 ms across five packets.
        // Require continued radio evidence here, never a timer-only decision.
        if (t < protectUntil && !closed && s != 3 && (stable == 3 || (opening && openedWithBoth)) && span < 800)
            return;
        if (closed && (stable & 4) == 0 && (confirmed < 2 || t - candidateTime < 60))
            return;
        if (!closed && (s != stable || resumeBurst || closeHint))
        {
            if (confirmed < 2)
                return;
            if (span < ((stable & 4) != 0 ? 120 : MoveDelay))
            {
                // Only accelerate normal movements. Opening and recovery still need
                // fresh radio evidence, even when the connection bit changes early.
                if (!opening && candidateTime >= openingUntil)
                {
                    pendingMove = b;
                    moveDue = candidateTime + MoveDelay;
                    if (!replay && !debounce.IsEnabled)
                    {
                        debounce.Interval = TimeSpan.FromMilliseconds(Math.Ceiling(moveDue - t));
                        debounce.Start();
                    }
                }

                return;
            }
        }

        if (pendingMove != null)
            CancelMove();
        ApplyState(b, t);
    }

    void ApplyState(byte[] b, double t)
    {
        int s = b[8] & 7;
        bool closed = (s & 4) != 0;
        if (!closed && (resumeBurst || closeHint))
        {
            bool returned = (s & ~stable & 3) != 0;
            if (s != 0 && (closeHint || openingHint || returned))
                session.Rearm();
            resumeBurst = false;
            closeHint = false;
            openingHint = false;
        }

        bool change = stable != s;
        stable = s;
        if (MainDesk != null)
            MainDesk.Broadcast(b, s);
        bool start = session.Update(s, t);
        if (!Enabled)
            return;
        if (start)
        {
            expiredSide = 0;
            returnDeadline = 0;
        }

        if (previewAt >= 0 && start)
        {
            HideCard();
            manualDemo = false;
        }

        if (previewAt >= 0)
            return;
        if (!start && (!shown || closing) && !closed)
            return;
        int[] vals =
        {
            b[11],
            b[10],
            b[9]
        };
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
        if (change || start)
            WatchSide(s, t, true);
        if (powerChange && shown)
            stage.InvalidateVisual();
    }

    void HideCard()
    {
        CancelProbe();
        queuedClose = -1;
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
        manualDemo = false;
        timer.Interval = TimeSpan.FromMilliseconds(15);
        timer.Start();
        previewAt = clock.Elapsed.TotalMilliseconds;
        step = 0;
        stage.demo = true;
        stage.flags = 0;
        stage.power = new[]
        {
            85,
            85,
            97
        };
    }

    void Tick(object sender, EventArgs ev)
    {
        double t = clock.Elapsed.TotalMilliseconds;
        if (previewAt >= 0 && manualDemo && t >= demoDeadline)
        {
            HideCard();
            return;
        }

        if (previewAt >= 0 && !manualDemo)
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
        if (queuedClose >= 0 && t >= closeAt)
            Animate(queuedClose, t);
        if (!stage.demo && !closing && ((session.Expired(t) && pendingMove == null) || t - last > 12000))
        {
            timer.Interval = TimeSpan.FromMilliseconds(15);
            BeginIdleFade();
            session.Dismiss();
            stage.card.To(0, t, 320);
            closing = true;
            until = t + 400;
        }

        if (t <= until)
        {
            win.Opacity = stage.card.At(t);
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
            win.Opacity = stage.card.At(until);
            stage.now = until;
            stage.InvalidateVisual();
            if (!stage.demo)
                timer.Interval = TimeSpan.FromMilliseconds(250);
        }
    }

    void Launch()
    {
        SetupPopup();
        win.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
                HideCard();
        };
        win.Closing += (s, e) =>
        {
            if (!win.Dispatcher.HasShutdownStarted && !exiting)
            {
                e.Cancel = true;
                HideCard();
            }
        };
        icon = new Forms.NotifyIcon();
        icon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        icon.Text = "vivo 耳机助手 · 单击快捷设置，双击主界面";
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("固定快捷设置", null, (s, e) => MainDesk.OpenPinned());
        menu.Items.Add("打开 vivo 耳机助手", null, (s, e) => MainDesk.Reveal());
        menu.Items.Add("预览取放动画", null, (s, e) => Preview());
        menu.Items.Add("隐藏本次弹窗", null, (s, e) => HideCard());
        menu.Items.Add("重新监听", null, (s, e) =>
        {
            Restart();
        });
        menu.Items.Add("退出 vivo 耳机助手", null, (s, e) =>
        {
            exiting = true;
            MainDesk.Quit();
        });
        icon.ContextMenuStrip = menu;
        HookTray();
        icon.Visible = true;
        timer.Interval = TimeSpan.FromMilliseconds(250);
        timer.Tick += Tick;
        try
        {
            Listen();
        }
        catch
        {
            ReadDevice();
        }

        Application.Current.Exit += (s, e) =>
        {
            timer.Stop();
            if (radio != null)
                radio.Stop();
            icon.Visible = false;
            icon.Dispose();
        };
    }

    bool exiting;
}
