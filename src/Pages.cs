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
    void Hero()
    {
        var inner = Stack();
        var h = Col(-1, 0);
        Put(h, Txt("vivo TWS 4 Hi-Fi", 21, fg, true), 0);
        var act = Stack(true);
        Add(act, Glyph("\uE768", 13, accent)).Margin = new Thickness(2, 0, 6, 0);
        Add(act, Txt("预览开盖", 12.5, accent, true));
        Put(h, Btn(act, () => popup.PreviewCard(), dark ? "682C4466" : "A8FFFFFF", 30, 15, "播放 9 秒演示，不改动设备"), 1).Padding = M(13);
        Add(inner, h);
        var products = new UniformGrid { Columns = 3, Rows = 1, Margin = new Thickness(0, 7, 0, 0), MaxWidth = 640 };
        Add(inner, products);
        int wear = V(Wire.Wear);
        for (int index = 0; index < 3; index++)
        {
            int j = new[] { 0, 2, 1 }[index];
            bool box = j == 2;
            var panel = Stack();
            Add(products, panel);
            var stage = new Grid { Height = 127 };
            var sh = new Ellipse { Fill = new RadialGradientBrush(Color.FromArgb(64, 26, 53, 92), Color.FromArgb(0, 26, 53, 92)), Width = box ? 156 : 77, Height = 13, VerticalAlignment = VerticalAlignment.Bottom };
            Add(stage, sh);
            var img = new Image { Source = box ? art : Stage.Bud(j), Height = box ? 105 : 102, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 9), RenderTransformOrigin = new Point(.5, .5) };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            if (!box)
                img.RenderTransform = new RotateTransform(j == 0 ? -11 : 11);
            Add(stage, img);
            if (Artwork.Ready)
                Add(panel, stage);
            bool hasBle = !preview && ble != null;
            int v = V(Wire.Battery, j), flags = V(Wire.Battery, 3);
            if (hasBle && (j == 2 || v < 0 || v > 100 || bleAt >= rfAt))
            {
                v = ble[new[] { 11, 10, 9 }[j]];
                flags = ble[12];
            }
            bool valid = v >= 0 && v <= 100;
            bool charging = valid && flags >= 0 && (flags & (1 << j)) != 0;
            string st = box ? (hasBle ? ((ble[8] & 4) != 0 ? "已合盖" : "已开盖") : preview ? "已开盖" : valid ? "电量" : "开盖查看") : hasBle && (ble[8] & (1 << j)) != 0 ? "在盒内" : wear < 0 ? "" : (wear & (4 << j)) != 0 ? "已佩戴" : "未佩戴";
            var info = Stack(true);
            info.HorizontalAlignment = HorizontalAlignment.Center;
            info.Margin = new Thickness(0, 9, 0, 3);
            var ring = new Grid { Width = 34, Height = 34, Margin = new Thickness(0, 0, 10, 0) };
            Add(ring, new Ellipse { Stroke = Paint(dark ? "43516B" : "CBD9E9"), StrokeThickness = 3 });
            if (valid && v > 0)
            {
                double r = 15.5, ang = Math.Min(v / 100.0, .9999) * Math.PI * 2;
                var arc = new StreamGeometry();
                using (var ctx = arc.Open())
                {
                    ctx.BeginFigure(new Point(17, 1.5), false, false);
                    ctx.ArcTo(new Point(17 + r * Math.Sin(ang), 17 - r * Math.Cos(ang)), new Size(r, r), 0, v > 50, SweepDirection.Clockwise, true, false);
                }
                Add(ring, new System.Windows.Shapes.Path { Data = arc, Stroke = Paint(v <= 15 ? "EE5653" : v <= 25 ? "ED9B22" : dark ? "4ADEAC" : "0BB47C"), StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            }
            if (charging)
                Add(ring, Glyph("\uE945", 16, positive));
            else if (box)
            {
                var m = Box(null, null, 4);
                m.Width = 16;
                m.Height = 12;
                m.BorderBrush = Paint(fg);
                m.BorderThickness = new Thickness(1.5);
                Add(ring, m);
                Add(ring, new Border { Height = 1.5, Width = 14, Background = Paint(fg), Margin = new Thickness(0, 0, 0, 3) });
            }
            else
                Add(ring, Txt(j == 0 ? "L" : "R", 13, fg, true)).HorizontalAlignment = HorizontalAlignment.Center;
            Add(info, ring);
            var stats = Stack();
            var val = Stack(true);
            Add(val, Txt(valid ? v + "%" : "—", 17, fg, true));
            Add(stats, val);
            Add(stats, Txt((box ? "充电盒" : j == 0 ? "左耳" : "右耳") + ((charging || st != "") ? " · " + (charging ? "充电中" : st) : ""), 11.5, sub));
            Add(info, stats);
            Add(panel, info);
        }
        var bgPanel = new Grid();
        var fill = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(dark ? "#202E4B" : "#EAF3FF"), (Color)ColorConverter.ConvertFromString(dark ? "#25314A" : "#E4EBFC"), 22);
        var hero = Card(bgPanel, 0, 0);
        hero.Background = fill;
        hero.BorderBrush = Paint(dark ? "344058" : "D8E5F8");
        var decoration = new Grid { IsHitTestVisible = false, ClipToBounds = true };
        Add(bgPanel, decoration);
        decoration.SizeChanged += (s, e) =>
        {
            double w = decoration.ActualWidth, hg = decoration.ActualHeight;
            if (w < 1 || hg < 1)
                return;
            decoration.Clip = new RectangleGeometry(new Rect(0, 0, w, hg), 17, 17);
            decoration.Children.Clear();
            for (int i = 0; i < 7; i++)
            {
                var wave = new StreamGeometry();
                using (var ctx = wave.Open())
                {
                    ctx.BeginFigure(new Point(0, hg * (.52 + .031 * i)), false, false);
                    ctx.BezierTo(new Point(.29 * w, hg * (.08 + .021 * i)), new Point(.61 * w, hg * (1.04 - .024 * i)), new Point(w, hg * (.24 + .047 * i)), true, false);
                }
                Add(decoration, new System.Windows.Shapes.Path { Data = wave, Stroke = Paint(dark ? "12C1D9FF" : "75FFFFFF"), StrokeThickness = 1.15 });
            }
        };
        inner.Margin = new Thickness(22, 15, 22, 16);
        Add(bgPanel, inner);
        Add(main, hero);
        if (!preview && !online)
            Offline();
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
        var grid = new UniformGrid { Rows = 1, Columns = labels.Length };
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
    void Noise()
    {
        var p = Section("噪声控制", "\uE767", "357BEF");
        int mode = V(Wire.ANC), level = V(Wire.ANC, 1), trans = V(Wire.ANC, 2);
        int[] ids = { 1, 2, 0 };
        Add(p, Tabs(new[] { "关闭", "通透", "降噪" }, Array.IndexOf(ids, mode), i => Change(Wire.ANC, 0, ids[i]), Can(Wire.ANC), new[] { "\uE711", "\uE7F6", "\uE9D9" }));
        if (mode == 0)
        {
            var labels = new[] { "自动调节", "轻度", "常规", "深度", "均衡 · 实验" };
            var grid = Col(0, -1);
            grid.Margin = new Thickness(0, 13, 0, 0);
            Add(p, grid);
            Put(grid, Txt("降噪效果", 13, sub), 0).Margin = new Thickness(1, 0, 17, 0);
            var tabs = Tabs(labels, Array.IndexOf(levels, level >= 5 ? 2 : level), i => Change(Wire.ANC, 1, levels[i]), Can(Wire.ANC));
            tabs.SetValue(ToolTipProperty, "均衡降噪已验证读写，独立声学效果未确认");
            Put(grid, tabs, 1);
            if (level == 2 || level >= 5)
            {
                var line = Col(0, -1);
                Add(p, line).Margin = new Thickness(0, 9, 0, 0);
                Put(line, Txt("深度场景", 13, sub), 0).Margin = new Thickness(1, 0, 17, 0);
                int[] scenes = { 2, 5, 6, 7 };
                Put(line, Tabs(new[] { "通用", "飞机", "地铁", "公交" }, Array.IndexOf(scenes, level), i => Change(Wire.ANC, 1, scenes[i]), Can(Wire.ANC)), 1);
            }
        }
        if (mode == 1)
        {
            var saved = new[] { "常规", "轻度", "深度 · 通用", "自动调节", "均衡 · 实验", "深度 · 飞机", "深度 · 地铁", "深度 · 公交" };
            var pair = Col(-1, 12, -1);
            Add(p, pair).Margin = new Thickness(0, 13, 0, 0);
            for (int j = 0; j < 2; j++)
            {
                int dest = j == 0 ? 0 : 2;
                var desc = Col(-1, 0, 22);
                Put(desc, Txt(j == 0 ? "降噪预设" : "通透预设", 13, sub), 0);
                Put(desc, Txt(j == 0 ? (level >= 0 && level < 8 ? saved[level] : "未知") : (trans == 2 ? "人声增强" : "标准通透"), 13, fg, true), 1);
                Put(desc, Glyph("\uE76C", 11, sub), 2);
                var preset = Btn(desc, () => Change(Wire.ANC, 0, dest), track, 42, 9, "启用上次使用的模式");
                preset.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                preset.Padding = M(13);
                preset.IsEnabled = Can(Wire.ANC);
                Put(pair, preset, j * 2);
            }
        }
        if (mode == 2)
            Add(p, Tabs(new[] { "标准通透", "人声增强" }, trans - 1, i => Change(Wire.ANC, 2, i + 1), Can(Wire.ANC))).SetValue(MarginProperty, new Thickness(0, 12, 0, 0));
    }
    string NameOf(string[] items, int[] ids, int k, int slot = 0)
    {
        int i = Array.IndexOf(ids, V(k, slot));
        return i < 0 ? "未读取" : items[i];
    }
    void Quick()
    {
        var grid = Col(-1, 14, -1);
        Add(main, grid);
        var left = Stack();
        var line = Stack(true);
        var icon = Box(Glyph("\uE8D6", 15, "FFFFFF"), "8663D7", 8);
        icon.Width = icon.Height = 29;
        Add(line, icon);
        Add(line, Txt("声音效果", 15, fg, true)).Margin = M(10);
        var head = Col(-1, 0);
        Put(head, line, 0);
        Put(head, Glyph("\uE76C", 13, sub), 1);
        Add(left, head);
        Add(left, Txt("DeepX  " + NameOf(effects, effectIds, Wire.EQ) + "   ·   3D  " + (V(Wire.Scene) == 0 ? "关闭" : NameOf(spaces, spaceIds, Wire.Scene, 1)), 12, sub)).Margin = new Thickness(0, 11, 0, 0);
        var link = Btn(left, () => Go(1), null, 61);
        link.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        link.Padding = new Thickness(0);
        Put(grid, Card(link, 20, 15), 0);
        var right = Stack();
        var top = Col(0, -1, 0);
        var game = Box(Glyph("\uE7FC", 16, "FFFFFF"), "108D89", 8);
        game.Width = game.Height = 29;
        Put(top, game, 0);
        Put(top, Txt("游戏低延时", 15, fg, true), 1).Margin = M(10);
        if (V(Wire.Game) >= 0)
            Put(top, Switch(V(Wire.Game) == 1, () => Change(Wire.Game, 0, 1 - V(Wire.Game)), Can(Wire.Game)), 2);
        else
            Put(top, Txt("未读取", 12, sub), 2);
        Add(right, top);
        Add(right, Txt("在耳机端切换低延时模式", 12, sub)).Margin = new Thickness(0, 11, 0, 0);
        Put(grid, Card(right, 20, 15), 2);
    }
    void Audio()
    {
        var dx = Section("DeepX 立体声效", "\uE8D6", "8563D6");
        Add(dx, Tabs(effects, Array.IndexOf(effectIds, V(Wire.EQ)), i => Change(Wire.EQ, 0, effectIds[i]), Can(Wire.EQ)));
        var sp = Section("3D 全景音频", "\uE909");
        Toggle(sp, "空间音效", "关闭时保留当前场景", Wire.Scene);
        if (V(Wire.Scene, 1) >= 0)
        {
            Divide(sp);
            Add(sp, Tabs(spaces, Array.IndexOf(spaceIds, V(Wire.Scene, 1)), i => Change(Wire.Scene, 1, spaceIds[i]), Can(Wire.Scene) && V(Wire.Scene) == 1));
        }
        var gm = Section("游戏", "\uE7FC", "108D89");
        Toggle(gm, "游戏低延时", "直接控制耳机开关，实际延迟取决于电脑和蓝牙链路。", Wire.Game);
        VolumeLine();
    }
    void Actions()
    {
        var top = Section("按压开关", "\uE815");
        Toggle(top, "捏一下 · 媒体播放 / 暂停", null, Wire.Keys, 1, 4);
        Toggle(top, "捏一下 · 接听 / 结束通话", null, Wire.Keys, 1, 2);
        Toggle(top, "捏两下 · 来电拒接", null, Wire.Keys, 1, 1);
        var panel = Section("左右耳自定义", "\uE7F6", "8062CE");
        var names = new[] { "上一首", "下一首", "唤醒蓝心小V", "打开翻译模式", "无" };
        var header = Col(-1, 192, 180);
        Add(panel, header);
        Put(header, Txt("左耳机", 13, sub), 1);
        Put(header, Txt("右耳机", 13, sub), 2);
        foreach (int key in new[] { Wire.Double, Wire.Triple, Wire.Hold })
        {
            var g = Col(-1, 192, 180);
            Add(panel, g).Margin = M(0, 6);
            Put(g, Txt(key == Wire.Double ? "捏两下" : key == Wire.Triple ? "捏三下" : "长按", 14, fg, true), 0);
            int[] vals = key == Wire.Double ? new[] { 2, 3, 0, 5, 6 } : key == Wire.Triple ? new[] { 6, 7, 3, 5, 255 } : new[] { 11, 10, 8, 9, 255 };
            string[] labels = key == Wire.Hold ? new[] { "关闭 / 通透 / 降噪", "通透 / 降噪", "关闭 / 降噪", "关闭 / 通透", "无" } : names;
            int cmd = key;
            for (int j = 0; j < 2; j++)
            {
                int ch = j, value = V(key, j) - (key == Wire.Double ? 16 * j : 0);
                var cb = Choice(labels, Array.IndexOf(vals, value), i => Change(cmd, ch, vals[i]), Can(key));
                cb.HorizontalAlignment = HorizontalAlignment.Left;
                Put(g, cb, 1 + j);
            }
        }
        var hint = Add(panel, Txt("长按在所选模式间循环。蓝心小V 和翻译需手机支持，实际触发尚未验证。", 12, sub));
        hint.TextWrapping = TextWrapping.Wrap;
        hint.Margin = new Thickness(0, 9, 0, 0);
        var sliders = Section("滑动调节音量", "\uE767", "108D89");
        Toggle(sliders, "左耳机", null, Wire.Slide, 0, 1);
        Toggle(sliders, "右耳机", null, Wire.Slide, 0, 2);
    }
    void Multi()
    {
        var p = Section("双设备连接", "\uE702");
        Toggle(p, "同时连接两台设备", "关闭时保留本机连接。重新开启后，手机可能需要手动重连。", Wire.Dual);
        var items = preview ? new List<Peer> { new Peer { Local = true, Name = "Windows 电脑", Connected = true }, new Peer { Name = "vivo X90 Pro Plus", Connected = mockLink } } : Wire.DecodeDevices(actual.ContainsKey(Wire.Devices) ? actual[Wire.Devices] : null, wire.local);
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
                var b = LabelBtn(peer.Connected ? "断开" : "连接", () => Change(Wire.Devices, 0, target.Connected ? 0 : 1, target.Key));
                b.IsEnabled = Can(Wire.Devices) && V(Wire.Dual) == 1;
                Put(g, b, 2);
            }
            else if (!peer.Local)
                Put(g, Txt("仅查看", 12, sub), 2);
        }
        Add(main, Txt("仅支持已验证的手机连接操作。设备顺序不能用来判断当前是否正在播放。", 12, sub)).TextWrapping = TextWrapping.Wrap;
    }
}
