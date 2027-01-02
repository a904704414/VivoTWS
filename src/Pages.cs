// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Diagnostics;
using System.Windows.Input;

partial class Desk
{
    Border Card(UIElement child, int px = 21, int py = 18)
    {
        var b = Box(child, card, 17, px, py);
        b.BorderBrush = Paint(edge);
        b.BorderThickness = new Thickness(1);
        b.Margin = new Thickness(0, 0, 0, 15);
        return b;
    }

    void Offline()
    {
        var g = Col(-1, 0);
        Put(g, Txt("连接耳机后可读取和更改设置", 13, sub), 0);
        Put(g, LabelBtn("打开蓝牙设置", Bluetooth), 1);
        Add(main, Card(g, 18, 12));
    }

    void Bluetooth()
    {
        Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
    }

    StackPanel Section(string name, string icon, string color = "2877EB")
    {
        var group = Stack();
        var head = Stack(true);
        var ic = Box(Glyph(icon, 15, "FFFFFF"), color, 8);
        ic.Width = 29;
        ic.Height = 29;
        Add(head, ic);
        Add(head, Txt(name, 16, fg, true)).Margin = M(10);
        head.Margin = new Thickness(0, 0, 0, 13);
        Add(group, head);
        Add(main, Card(group));
        return group;
    }

    void Divide(Panel p)
    {
        Add(p, new Border { Height = 1, Background = Paint(edge), Margin = M(0, 10) });
    }

    Grid Row(Panel parent, string title, string desc = null)
    {
        var line = Col(-1, 0);
        line.MinHeight = 36;
        var label = Stack();
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Margin = new Thickness(0, 0, 16, 0);
        Add(label, Txt(title, 14, fg, true));
        if (desc != null)
        {
            var t = Txt(desc, 12.5, sub);
            t.TextWrapping = TextWrapping.Wrap;
            t.Margin = new Thickness(0, 4, 0, 1);
            Add(label, t);
        }

        Put(line, label, 0);
        Add(parent, line);
        return line;
    }

    UIElement Switch(bool on, Action change, bool enabled = true)
    {
        var b = Btn(new Ellipse { Fill = Brushes.White, Width = 17, Height = 17, HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left }, change, on ? "2275EC" : dark ? "48556A" : "B3C0D0", 23, 12, on ? "已开启" : "已关闭");
        b.Width = 42;
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.Padding = M(3);
        b.IsEnabled = enabled;
        return b;
    }

    void Toggle(Panel p, string name, string description, int key, int slot = 0, int mask = 0)
    {
        bool ready = Can(key);
        int v = V(key, slot);
        bool on = v >= 0 && (mask != 0 ? (v & mask) != 0 : v == 1);
        var row = Row(p, name, description);
        if (v < 0)
            Put(row, Txt("未读取", 12, sub), 1);
        else
            Put(row, Switch(on, () => Change(key, mask != 0 ? mask : slot, on ? 0 : 1), ready), 1);
    }

    UIElement Tabs(string[] labels, int selected, Action<int> change, bool enabled, string[] glyphs = null)
    {
        var grid = new UniformGrid
        {
            Rows = 1,
            Columns = labels.Length
        };
        for (int j = 0; j < labels.Length; j++)
        {
            int idx = j;
            bool on = idx == selected;
            var line = Stack(true);
            if (glyphs != null)
                Add(line, Glyph(glyphs[idx], 16, on ? accent : sub)).Margin = new Thickness(0, 0, 7, 0);
            Add(line, Txt(labels[idx], 13.5, on ? accent : sub, on));
            var b = Btn(line, () => change(idx), on ? card : null, glyphs == null ? 34 : 40, 8);
            b.IsEnabled = enabled;
            b.Margin = M(1);
            if (on)
            {
                b.BorderBrush = Paint(edge);
                b.BorderThickness = new Thickness(1);
            }
            else
            {
                b.MouseEnter += (s, e) => b.Background = Paint(tint);
                b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            }

            Add(grid, b);
        }

        return Box(grid, track, 11, 3, 3);
    }

    string NameOf(string[] items, int[] ids, int k, int slot = 0)
    {
        int i = Array.IndexOf(ids, V(k, slot));
        return i < 0 ? "未读取" : items[i];
    }

    int ear;
    void Actions()
    {
        var panel = Section("独立手势", "\uE815");
        Add(panel, Gap(Chips(new[] { "左耳", "右耳" }, ear, k =>
        {
            ear = k;
            Render();
        }), 0, 9));
        int ch = ear;
        foreach (int key in new[]
        {
            Wire.Double,
            Wire.Triple,
            Wire.Hold
        })
        {
            int cmd = key;
            int[] vals = key == Wire.Double ? new[]
            {
                2,
                3,
                6
            }

            : key == Wire.Triple ? new[]
            {
                6,
                7,
                255
            }

            : new[]
            {
                11,
                10,
                8,
                9,
                255
            };
            var names = key == Wire.Hold ? new[]
            {
                "全部三档",
                "通透 / 降噪",
                "关闭 / 降噪",
                "关闭 / 通透",
                "无"
            }

            : new[]
            {
                "上一首",
                "下一首",
                "无"
            };
            int value = V(key, ch) - (key == Wire.Double ? 16 * ch : 0);
            var opts = Chips(names, Array.IndexOf(vals, value), i => Change(cmd, ch, vals[i]), key == Wire.Hold);
            opts.IsEnabled = Can(key);
            Add(panel, Gap(Line(key == Wire.Double ? "捏两下" : key == Wire.Triple ? "捏三下" : "长按", opts), 5, 7));
            if (V(key, ch) >= 0 && !vals.Contains(value))
                Add(panel, Txt("当前为手机专用操作，选择其他选项后才会覆盖。", 12, sub));
        }

        Toggle(panel, "滑动调节音量", null, Wire.Slide, 0, ch == 0 ? 1 : 2);
        var top = Section("双耳通用", "\uE717");
        Toggle(top, "捏一下 · 媒体播放 / 暂停", null, Wire.Keys, 1, 4);
        Toggle(top, "捏一下 · 接听 / 结束通话", null, Wire.Keys, 1, 2);
        Toggle(top, "捏两下 · 来电拒接", null, Wire.Keys, 1, 1);
    }

    void Multi()
    {
        var p = Section("双设备连接", "\uE702");
        Toggle(p, "同时连接两台设备", "关闭时保留本机连接。重新开启后，手机可能需要手动重连。", Wire.Dual);
        var items = preview ? new List<Peer>
        {
            new Peer
            {
                Local = true,
                Name = "Windows 电脑",
                Connected = true
            },
            new Peer
            {
                Name = "vivo X90 Pro Plus",
                Connected = mockLink
            }
        }

        : Wire.DecodeDevices(actual.ContainsKey(Wire.Devices) ? actual[Wire.Devices] : null, wire.local);
        var list = Section("已配对设备" + (items.Count > 0 ? "  ·  " + items.Count : ""), "\uE772", "108D89");
        if (items.Count == 0)
            Add(list, Txt("耳机连接后显示设备列表", 13, sub));
        bool first = true;
        foreach (var peer in items)
        {
            if (!first)
                Divide(list);
            first = false;
            var g = Col(47, -1, 0);
            Add(list, g).Margin = M(0, 4);
            var ic = Box(Glyph(peer.Local ? "\uE7F8" : peer.Name.Contains("WATCH") ? "\uE916" : peer.Name.Contains("Pad") ? "\uE70A" : "\uE8EA", 18, peer.Connected ? accent : sub), peer.Connected ? tint : track, 11);
            ic.Width = ic.Height = 39;
            ic.HorizontalAlignment = HorizontalAlignment.Left;
            Put(g, ic, 0);
            var txt = Stack();
            Add(txt, Txt(peer.Name + (peer.Local ? "  ·  本机" : ""), 14, fg, true));
            Add(txt, Txt(peer.Connected ? "已连接" : "未连接", 12, peer.Connected ? positive : sub));
            Put(g, txt, 1);
            if (peer.Name == "vivo X90 Pro Plus" && !peer.Local)
            {
                var target = peer;
                var b = LabelBtn(peer.Connected ? "断开" : "连接", () => Change(Wire.Devices, 0, target.Connected ? 0 : 1, preview ? null : target.Key));
                b.IsEnabled = Can(Wire.Devices) && V(Wire.Dual) == 1;
                Put(g, b, 2);
            }
            else if (!peer.Local)
                Put(g, Txt("仅查看", 12, sub), 2);
        }

        Add(main, Txt("仅支持已验证的手机连接操作。设备顺序不能用来判断当前是否正在播放。", 12, sub)).TextWrapping = TextWrapping.Wrap;
    }
}
