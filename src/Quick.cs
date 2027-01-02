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
        single = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime)
        };
        single.Tick += (s, e) =>
        {
            single.Stop();
            if (MainDesk != null)
                MainDesk.OpenQuick(anchor);
        };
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
        icon.MouseDoubleClick += (s, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                single.Stop();
                MainDesk.Reveal();
            }
        };
    }
}

partial class Desk
{
    Pane fly;
    bool pinned;
    System.Drawing.Point pinAt;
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
        var wait = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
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

    public void OpenPinned()
    {
        var wa = Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
        OpenQuick(new System.Drawing.Point(wa.Right - 5, wa.Bottom + 4), true);
    }

    public void OpenQuick(System.Drawing.Point pt, bool fixedPanel = false)
    {
        if (QuickVisible)
        {
            CloseQuick();
            if (pinned == fixedPanel)
                return;
        }

        pinned = fixedPanel;
        pinAt = pt;
        pane = 0;
        if (fly == null)
        {
            fly = new Pane("vivo 耳机助手 · 快捷设置", true);
            fly.Deactivated += (s, e) =>
            {
                if (!pinned && QuickVisible)
                {
                    lostAt = DateTime.UtcNow;
                    lossPoint = Forms.Cursor.Position;
                    CloseQuick();
                }
            };
            fly.Closing += (s, e) =>
            {
                if (!quitting && !Dispatcher.HasShutdownStarted)
                {
                    e.Cancel = true;
                    CloseQuick();
                }
            };
            fly.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    CloseQuick();
                }
                else if (e.Key == Key.Back)
                {
                    pane = 0;
                    RedrawQuick();
                }
            };
        }

        LayoutQuick();
        fly.Show();
        fly.Finish(dark, 3);
        fly.Activate();
        var move = new TranslateTransform();
        ((FrameworkElement)fly.Content).RenderTransform = move;
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(170)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
        VisibilityPolicy();
    }

    void LayoutQuick()
    {
        var wa = Forms.Screen.FromPoint(pinAt).WorkingArea;
        fly.Finish(dark, 3);
        var mat = HwndSource.FromHwnd(new WindowInteropHelper(fly).Handle).CompositionTarget.TransformFromDevice;
        var a = mat.Transform(new Point(wa.Left, wa.Top));
        var b = mat.Transform(new Point(wa.Right, wa.Bottom));
        var pin = mat.Transform(new Point(pinAt.X, pinAt.Y));
        double width = Math.Min(388, b.X - a.X - 20), limit = b.Y - a.Y - 20;
        var content = QuickContent(width, limit);
        content.Measure(new Size(width, double.PositiveInfinity));
        fly.Width = width;
        fly.Height = Math.Min(limit, Math.Ceiling(content.DesiredSize.Height) + 8);
        double x = pin.X - width / 2, y = pin.Y < a.Y ? a.Y + 10 : b.Y - fly.Height - 10;
        if (pinned && IsVisible && WindowState != WindowState.Minimized)
        {
            var origin = mat.Transform(PointToScreen(new Point(0, 0)));
            double right = origin.X + ActualWidth;
            x = right + width + 24 <= b.X ? right + 12 : right - width - 18;
            y = origin.Y + 62;
        }

        fly.Left = Math.Round(Math.Max(a.X + 10, Math.Min(b.X - width - 10, x)));
        fly.Top = Math.Round(Math.Max(a.Y + 10, Math.Min(b.Y - fly.Height - 10, y)));
        fly.Content = content;
        quickDirty = false;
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
        LayoutQuick();
    }

    void Line(Panel p, int margin)
    {
        Add(p, new Border { Height = 1, Background = Paint(edge), Margin = M(0, margin) });
    }

    FrameworkElement QuickContent(double width, double height)
    {
        syncQuickVolume = null;
        Colors();
        var p = Stack();
        var head = Add(p, Col(-1, 33, 33, 33));
        var h = Put(head, Stack(), 0);
        Add(h, Txt("vivo TWS 4 Hi-Fi", 18, fg, true));
        Add(h, StatusLine());
        Put(head, IconBtn("\uE72C", "刷新状态", RefreshAll), 1);
        Put(head, IconBtn(dark ? "\uE706" : "\uE708", "切换深浅色", ChangeTheme), 2);
        Put(head, IconBtn("\uE711", "收起", CloseQuick), 3);
        Add(p, Gap(Art(true), 6, 5));
        Add(p, Powers(true));
        Line(p, 9);
        if (preview || online)
        {
            Noise(p, true);
            Line(p, 5);
            VolumeLine(p);
            Line(p, 5);
            Cards(p, true);
        }
        else
        {
            pane = 0;
            Add(p, Gap(Txt("请开盖并将耳机连接到这台电脑", 13, sub), 8, 10)).HorizontalAlignment = HorizontalAlignment.Center;
            var pair = Add(p, Col(-1, 8, -1));
            Put(pair, LabelBtn("打开蓝牙设置", () =>
            {
                CloseQuick();
                Bluetooth();
            }), 0);
            Put(pair, LabelBtn("离线预览", () =>
            {
                SetPreview();
                RedrawQuick();
            }), 2);
            Line(p, 8);
            VolumeLine(p);
        }

        var message = Add(p, Txt(notice, 12, accent));
        message.HorizontalAlignment = HorizontalAlignment.Center;
        message.Height = 18;
        message.Margin = new Thickness(0, 6, 0, -7);
        var foot = Add(p, Gap(Col(-1, 6, -1, 6, -1), 13));
        Put(foot, LabelBtn("双连接", () => OpenPage(3)), 0);
        Put(foot, LabelBtn("预览开盖", () =>
        {
            CloseQuick();
            popup.PreviewCard();
        }), 2);
        Put(foot, LabelBtn("主界面", () => OpenPage(0)), 4);
        var outer = Wrap(p, dark ? "57112136" : "47E1F0FF", 0, 19, 17);
        return new ScrollViewer
        {
            MaxHeight = height,
            Content = outer,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }
}
