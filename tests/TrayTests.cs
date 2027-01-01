// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
partial class Desk
{
    static IEnumerable<T> Walk<T>(DependencyObject o) where T : DependencyObject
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
        var btn = Walk<Button>(q).First(b => Walk<TextBlock>(b).Any(a => a.Text == t));
        if (!btn.IsEnabled)
            throw new Exception(t + " disabled");
        btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    public void ValidateTray()
    {
        InitDemo();
        preview = true;
        pane = 0;
        Tap("通透");
        Assert(V(Wire.ANC) == 2, "transparency");
        Tap("通透效果");
        Tap("人声增强");
        Assert(V(Wire.ANC, 2) == 2 && pane == 0, "voice");
        Tap("关闭");
        Assert(V(Wire.ANC) == 1, "off");
        Tap("降噪预设");
        Tap("深度 · 飞机");
        Assert(V(Wire.ANC, 1) == 5 && V(Wire.ANC) == 0, "ANC airplane");
        Tap("降噪效果");
        Tap("均衡降噪 · 实验");
        Assert(V(Wire.ANC, 1) == 4, "balanced");
        Tap("DeepX 音效");
        Tap("清澈人声");
        Assert(V(Wire.EQ) == 1, "DeepX");
        Tap("3D 全景音频");
        Tap("关闭");
        Assert(V(Wire.Scene) == 0, "3D off");
        Tap("3D 全景音频");
        Tap("音乐厅");
        Assert(V(Wire.Scene) == 1 && V(Wire.Scene, 1) == 2, "3D hall");
        var el = QuickContent(414, 568);
        el.Measure(new Size(414, 568));
        el.Arrange(new Rect(0, 0, 414, 568));
        el.UpdateLayout();
        var toggle = Walk<Button>(el).First(b => b.Width == 42);
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(V(Wire.Game) == 1, "gaming");
        Tap("\uE710");
        Assert(exampleVolume == 52, "volume plus");
        Tap("\uE738");
        Assert(exampleVolume == 50, "volume minus");
        Assert(actual.Count == 0 && !wire.live, "no hardware writes");
        preview = false;
        var off = QuickContent(414, 568);
        off.Measure(new Size(414, 568));
        off.Arrange(new Rect(0, 0, 414, 568));
        off.UpdateLayout();
        Assert(Walk<TextBlock>(off).Any(t => t.Text == "打开蓝牙设置"), "offline");
    }
}
class TrayTests
{
    [STAThread]
    static int Main()
    {
        try
        {
            new Application();
            Stage.Load();
            var p = new VivoPopup();
            var d = new Desk(p, true);
            d.ValidateTray();
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
