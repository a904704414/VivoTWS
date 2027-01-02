// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

partial class Desk
{
    static IEnumerable<T> Walk<T>(DependencyObject o)
        where T : DependencyObject
    {
        if (o is T)
            yield return (T)o;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            foreach (var x in Walk<T>(VisualTreeHelper.GetChild(o, i)))
                yield return x;
    }

    static void Assert(bool b, string n)
    {
        if (!b)
            throw new Exception(n);
        Console.WriteLine("PASS " + n);
    }

    void Tap(string t)
    {
        var q = QuickContent(414, 568);
        q.Measure(new Size(414, 568));
        q.Arrange(new Rect(0, 0, 414, 568));
        q.UpdateLayout();
        var btn = Walk<Button>(q).Last(b => Walk<TextBlock>(b).Any(a => a.Text == t));
        if (!btn.IsEnabled)
            throw new Exception(t + " disabled");
        btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    void ClickPage(string name, int index = 0)
    {
        Render();
        main.Measure(new Size(850, 1200));
        main.Arrange(new Rect(0, 0, 850, 1200));
        main.UpdateLayout();
        var b = Walk<Button>(main).Where(x => Walk<TextBlock>(x).Any(t => t.Text == name)).ElementAt(index);
        if (!b.IsEnabled)
            throw new Exception(name + " disabled");
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    void PumpQuick()
    {
        VivoPopup.Pump(150);
    }

    public void ValidateTray()
    {
        var order = typeof(Vol).GetMethods().OrderBy(m => m.MetadataToken).Select(m => m.Name).ToArray();
        Assert(order.Length >= 7 && order[4] == "SetMasterVolumeLevelScalar" && order[5] == "GetMasterVolumeLevel" && order[6] == "GetMasterVolumeLevelScalar", "Core Audio scalar slots");
        InitDemo();
        preview = true;
        pane = 0;
        Tap("通透");
        Assert(V(Wire.ANC) == 2, "transparency");
        Tap("人声增强");
        Assert(V(Wire.ANC, 2) == 2 && pane == 0, "voice");
        Tap("关闭");
        Assert(V(Wire.ANC) == 1, "off");
        Tap("深度 · 通用");
        Tap("飞机");
        Assert(V(Wire.ANC, 1) == 5 && V(Wire.ANC) == 0, "ANC airplane");
        foreach (string text in new[]
        {
            "深度",
            "通用"
        })
        {
            Render(true);
            main.Measure(new Size(800, 1000));
            main.Arrange(new Rect(0, 0, 800, 1000));
            main.UpdateLayout();
            var button = Walk<Button>(main).First(b => Walk<TextBlock>(b).Any(a => a.Text == text));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(V(Wire.ANC, 1) == (text == "深度" ? 5 : 2), "main tab " + text);
        }

        Tap("均衡 · 实验");
        Assert(V(Wire.ANC, 1) == 4, "balanced");
        Tap("DeepX");
        Tap("清澈人声");
        Assert(V(Wire.EQ) == 1, "DeepX");
        Tap("3D 全景");
        Tap("关闭");
        Assert(V(Wire.Scene) == 0, "3D off");
        Tap("音乐厅");
        Assert(V(Wire.Scene) == 1 && V(Wire.Scene, 1) == 2, "3D hall");
        Tap("低延时");
        Assert(V(Wire.Game) == 1, "gaming");
        Tap("\uE710");
        Assert(exampleVolume == 36, "volume plus");
        Tap("\uE738");
        Assert(exampleVolume == 34, "volume minus");
        page = 1;
        for (int j = 0; j < 5; j++)
        {
            ClickPage(effects[j]);
            Assert(V(Wire.EQ) == effectIds[j], "EQ mapping " + j);
            ClickPage(spaces[j], j == 0 ? 1 : 0);
            Assert(V(Wire.Scene, 1) == spaceIds[j], "space mapping " + j);
        }

        ClickPage("已开启");
        Assert(V(Wire.Scene) == 0, "disable 3D");
        ClickPage("录音棚");
        Assert(V(Wire.Scene) == 1 && V(Wire.Scene, 1) == 1, "enable 3D");
        page = 2;
        ClickPage("上一首");
        Assert(V(Wire.Double) == 2 && V(Wire.Double, 1) == 19, "left double");
        ClickPage("右耳");
        ClickPage("无");
        Assert(V(Wire.Double, 1) == 22 && V(Wire.Double) == 2, "right double");
        ClickPage("下一首", 1);
        Assert(V(Wire.Triple, 1) == 7 && V(Wire.Triple) == 6, "right triple");
        ClickPage("关闭 / 降噪");
        Assert(V(Wire.Hold, 1) == 8 && V(Wire.Hold) == 11, "long press");
        page = 3;
        ClickPage("断开");
        Assert(!mockLink, "disconnect mock");
        ClickPage("连接");
        Assert(mockLink, "restore mock");
        page = 0;
        Assert(actual.Count == 0 && !wire.live, "no hardware writes");
        Show();
        PumpQuick();
        OpenPinned();
        PumpQuick();
        Activate();
        PumpQuick();
        Assert(QuickVisible && pinned, "persistent quick panel");
        CloseQuick();
        var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        OpenQuick(new System.Drawing.Point(wa.Right - 25, wa.Bottom + 5));
        PumpQuick();
        Assert(QuickVisible && !pinned, "tray quick panel");
        CloseQuick();
        Hide();
        popup.ValidateWindow(this);
        preview = false;
        var off = QuickContent(414, 568);
        off.Measure(new Size(414, 568));
        off.Arrange(new Rect(0, 0, 414, 568));
        off.UpdateLayout();
        Assert(Walk<TextBlock>(off).Any(t => t.Text == "打开蓝牙设置"), "offline");
    }
}

partial class VivoPopup
{
    static void Check(bool v, string s)
    {
        if (!v)
            throw new Exception(s);
        Console.WriteLine("PASS " + s);
    }

    public static void Pump(int ms)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(ms)
        };
        timer.Tick += (o, e) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    void Feed(byte state)
    {
        var b = new byte[18];
        b[8] = state;
        b[9] = 65;
        b[10] = 72;
        b[11] = 83;
        b[12] = 4;
        b[14] = 127;
        Receive(b);
    }

    public void ValidateWindow(Desk desk)
    {
        MainDesk = desk;
        Enabled = true;
        SetupPopup();
        timer.Tick += Tick;
        PreviewCard();
        Pump(510);
        Check(stage.demo && shown && win.IsVisible && win.Opacity > .93, "glass animated preview");
        Check(stage.Hit(new Point(81, 310)) == 0 && stage.Hit(new Point(325, 310)) == 2, "manual preview only");
        Feed(3);
        Pump(166);
        Feed(3);
        Pump(470);
        Check(shown && !stage.demo && stage.bits == 3 && win.Opacity > .93, "real opening supersedes demo");
        Check(stage.Hit(new Point(81, 310)) < 0 && stage.power.SequenceEqual(new[] { 83, 72, 65 }) && stage.flags == 4, "no mock controls or levels on real popup");
        var area = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        var mat = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(win).Handle).CompositionTarget.TransformFromDevice;
        var ext = mat.Transform(new Point(area.Right, area.Bottom));
        Check(Math.Abs(ext.X - win.Left - 406 - 16) < 2 && Math.Abs(ext.Y - win.Top - 390 - 16) < 2, "popup bottom right");
        Feed(18);
        Pump(250);
        Feed(18);
        Pump(200);
        Check(stage.bits == 2 && shown, "left removal");
        Feed(16);
        Pump(245);
        Feed(16);
        Pump(110);
        Check(stage.bits == 0 && shown, "both out");
        Pump(1250);
        Feed(17);
        Pump(70);
        Feed(17);
        Pump(350);
        Check(stage.bits == 1 && shown, "independent debounce and return");
        Pump(4040);
        Check(shown && !closing, "old 5s deadline discarded");
        Pump(1550);
        Check(!shown && !win.IsVisible && !timer.IsEnabled, "5s auto-hide and timer stopped");
        Feed(19);
        Pump(235);
        Feed(19);
        Check(!shown, "no repeat after fade");
        Feed(23);
        Pump(95);
        Feed(23);
        Feed(3);
        Pump(165);
        Feed(3);
        Pump(440);
        Check(shown && win.Opacity > .9, "open after close");
        Feed(23);
        Pump(98);
        Feed(23);
        Pump(1090);
        Check(!shown && !timer.IsEnabled, "close animation");
        foreach (int side in new[]
        {
            1,
            2
        })
        {
            Feed(19);
            Pump(160);
            Feed(19);
            Pump(400);
            Feed((byte)(16 | side));
            Pump(240);
            Feed((byte)(16 | side));
            int token = probe.Epoch;
            int rf = side == 1 ? 0x19 : 0x26;
            Check(probeTimer.IsEnabled && probe.Side == side, "watch single " + side);
            ReceiveLid(token, rf);
            Pump(150);
            Feed(19);
            ReceiveLid(token, rf);
            Check(!closing && !probeTimer.IsEnabled, "return cancels pending close " + side);
            Pump(230);
            Feed(19);
            Feed((byte)(16 | side));
            Pump(240);
            Feed((byte)(16 | side));
            token = probe.Epoch;
            if (side == 2)
                Feed(22);
            ReceiveLid(token, rf);
            Pump(160);
            ReceiveLid(token, rf);
            var moving = side == 1 ? stage.right : stage.left;
            Check(closing && stable == (side | 4) && !probeTimer.IsEnabled, "RF closes without BLE confirmation " + side);
            Check(stage.bits == side && queuedClose == stable && stage.lid.b == 1 && closeAt >= moving.t + moving.d, "RF waits for movement " + side);
            Feed((byte)(16 | side));
            Pump(180);
            Feed((byte)(16 | side));
            Check(closing && stable == (side | 4), "late BLE tail filtered " + side);
            Pump(410);
            Check(stage.bits == stable && queuedClose == -1 && stage.lid.t >= moving.t + moving.d, "RF lid follows movement " + side);
            Pump(1050);
            Check(!shown && !win.IsVisible, "RF animation ends " + side);
        }

        foreach (int side in new[]
        {
            2,
            1
        })
        {
            Feed(19);
            Pump(170);
            Feed(19);
            Pump(830);
            Feed((byte)(16 | side));
            Pump(90);
            Feed((byte)(4 | side));
            Pump(90);
            Feed((byte)(4 | side));
            var moving = side == 1 ? stage.right : stage.left;
            var docked = side == 1 ? stage.left : stage.right;
            Check(stable == (side | 4) && queuedClose == stable && stage.bits == side && stage.lid.b == 1, "single frame before BLE close " + side);
            Check(moving.b == 1 && docked.b == 0 && closeAt > moving.t + moving.d, "only removed side moves " + side);
            double started = moving.t;
            Pump(175);
            Feed((byte)(4 | side));
            Check(moving.t == started && moving.At(stage.now) > 0 && stage.lid.b == 1, "no duplicate exit motion " + side);
            Pump(470);
            Check(stage.bits == stable && stage.lid.b == 0 && stage.lid.t > moving.t + moving.d, "BLE closes after removal " + side);
            Pump(1020);
            Check(!shown && !timer.IsEnabled, "BLE sequential animation ends " + side);
        }

        Feed(19);
        Pump(160);
        Feed(19);
        Pump(480);
        Feed(18);
        Feed(22);
        Pump(90);
        Feed(22);
        Check(queuedClose == 6, "queued before rapid reopen");
        Feed(19);
        Pump(170);
        Feed(19);
        Pump(670);
        Check(queuedClose < 0 && shown && !closing && stage.bits == 3, "rapid reopen cancels queued close");
        Feed(23);
        Pump(90);
        Feed(23);
        Check(queuedClose < 0 && stage.bits == 7, "both docked closes immediately");
        Pump(1040);
        Feed(19);
        Pump(170);
        Feed(19);
        Pump(370);
        Feed(17);
        Pump(260);
        Feed(17);
        BeginIdleFade();
        session.Dismiss();
        win.Hide();
        shown = false;
        last = clock.Elapsed.TotalMilliseconds - 10000;
        Feed(17);
        Pump(155);
        Feed(17);
        Check(!shown, "silence alone never reopens");
        Feed(19);
        Pump(250);
        Feed(19);
        Check(shown && stable == 3, "return after missed single close");
        HideCard();
        win.Close();
    }
}

class TrayTests
{
    [STAThread]
    static int Main()
    {
        try
        {
            new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            Artwork.Load(true);
            var p = new VivoPopup();
            var d = new Desk(p, true);
            d.ValidateTray();
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 1;
        }
    }
}
