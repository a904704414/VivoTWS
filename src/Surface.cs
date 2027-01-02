// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using D = System.Drawing;

partial class Desk
{
    bool mica;
    internal bool IsDark
    {
        get
        {
            return dark;
        }
    }

    void ToggleMax()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    void ChangeTheme()
    {
        theme = dark ? 1 : 2;
        if (!settingTest)
            Number("Theme", theme);
        ApplyTheme();
        Render();
        RedrawQuick();
    }

    void RefreshAll()
    {
        if (preview)
        {
            InitDemo();
            Render();
            ShowNote("预览已重置");
        }
        else
        {
            wire.Refresh();
            ShowNote("正在刷新");
        }
    }

    StackPanel StatusLine()
    {
        var link = Stack(true);
        link.VerticalAlignment = VerticalAlignment.Center;
        Add(link, new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Paint(preview ? "E49A32" : online ? "13B97C" : "9AA7B7"), Margin = M(7) });
        Add(link, Txt(preview ? "离线预览 · 不写入设备" : online ? "已连接" : status, 12, sub, true)).MaxWidth = 143;
        return link;
    }

    static readonly string[] modes =
    {
        "关闭",
        "通透",
        "降噪"
    }, passes =
    {
        "标准通透",
        "人声增强"
    }, strength =
    {
        "自动调节",
        "轻度",
        "常规",
        "深度",
        "均衡 · 实验"
    }, scenes =
    {
        "通用",
        "飞机",
        "地铁",
        "公交"
    };
    static readonly int[] modeIds =
    {
        1,
        2,
        0
    }, sceneIds =
    {
        2,
        5,
        6,
        7
    };
    static T Put<T>(Grid g, int col, T child)
        where T : UIElement
    {
        return Put(g, child, col);
    }

    static T Gap<T>(T x, double before = 0, double after = 0)
        where T : FrameworkElement
    {
        x.Margin = new Thickness(0, before, 0, after);
        return x;
    }

    Border Wrap(UIElement x, string fill, int radius, int px = 0, int py = 0, string stroke = null)
    {
        var b = Box(x, fill, radius, px, py);
        if (stroke != null)
        {
            b.BorderThickness = new Thickness(1);
            b.BorderBrush = Paint(stroke);
        }

        return b;
    }

    Button IconBtn(string icon, string label, Action f)
    {
        var b = Btn(Glyph(icon, 16, sub), f, null, 34, 10, label);
        b.Width = 35;
        return b;
    }

    StackPanel Pair(string icon, string text, string color = null, double fs = 15, bool bold = true)
    {
        var p = Stack(true);
        Add(p, Glyph(icon, fs + 2, color ?? accent)).Margin = new Thickness(0, 0, 9, 0);
        Add(p, Txt(text, fs, color, bold));
        return p;
    }

    Border Badge(string icon, string color, int size = 32)
    {
        var b = Wrap(Glyph(icon, 18, "FFFFFF"), color, 10);
        b.Height = b.Width = size;
        return b;
    }

    StackPanel Block(Panel p, string title = null, string icon = null)
    {
        var body = Stack();
        var block = Wrap(body, card, 18, 20, 16, edge);
        Add(p, Gap(block, 0, 14));
        if (title != null)
            Add(body, Gap(Pair(icon, title, null, 16), 0, 12));
        return body;
    }

    Border Switch(bool on)
    {
        var dot = Wrap(null, "FFFFFF", 10);
        dot.Width = dot.Height = 17;
        dot.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        var rail = Wrap(dot, on ? "2874F5" : dark ? "536583" : "A8B7CF", 14, 3, 3);
        rail.Width = 40;
        rail.Height = 23;
        rail.VerticalAlignment = VerticalAlignment.Center;
        return rail;
    }

    UniformGrid Chips(string[] names, int sel, Action<int> change, bool compact = false)
    {
        var g = new UniformGrid
        {
            Rows = 1,
            Columns = names.Length
        };
        for (int j = 0; j < names.Length; j++)
        {
            int a = j;
            bool on = sel == j;
            var b = Btn(Txt(names[j], compact ? 12 : 13, on ? accent : sub, on), () => change(a), on ? tint : dark ? "1FFFFFFF" : "7EFFFFFF", compact ? 32 : 36, 10);
            b.Margin = M(3);
            b.Padding = M(1);
            b.BorderThickness = new Thickness(1);
            b.BorderBrush = Paint(on ? "804884FC" : dark ? "23FFFFFF" : "196081B5");
            Add(g, b);
        }

        return g;
    }

    Grid Line(string caption, UIElement child)
    {
        var g = Col(88, -1);
        Put(g, 0, Txt(caption, 13, sub));
        Put(g, 1, child);
        return g;
    }

    UniformGrid Powers(bool small = false)
    {
        var g = new UniformGrid
        {
            Columns = 3,
            Rows = 1
        };
        int wear = V(Wire.Wear);
        for (int index = 0; index < 3; index++)
        {
            int j = new[]
            {
                0,
                2,
                1
            }[index];
            bool box = j == 2;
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
            info.Margin = new Thickness(0, 2, 0, 2);
            var ring = new Grid
            {
                Width = 34,
                Height = 34,
                Margin = new Thickness(0, 0, 6, 0)
            };
            Add(ring, new System.Windows.Shapes.Ellipse { Stroke = Paint(dark ? "43516B" : "CBD9E9"), StrokeThickness = 3 });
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
            info.ToolTip = (box ? "充电盒" : j == 0 ? "左耳" : "右耳") + " · " + (charging ? "充电中" : st);
            Add(stats, Txt(charging ? "充电中" : box ? (st == "开盖查看" ? st : "充电盒") : st == "" ? (j == 0 ? "左耳" : "右耳") : st, 11.5, sub));
            Add(info, stats);
            Add(g, info);
        }

        return g;
    }

    Grid Art(bool small = false)
    {
        if (!Artwork.Ready)
            return new Grid
            {
                Visibility = Visibility.Collapsed
            };
        var scene = Col(-1, -1.65, -1);
        scene.Height = small ? 104 : 175;
        for (int j = 0; j < 3; j++)
        {
            var group = Put(scene, j, new Grid());
            Add(group, new System.Windows.Shapes.Ellipse { Width = (j == 1 ? 1.7 : 1) * (small ? 55 : 84), Height = 6, Fill = Paint("59142547"), VerticalAlignment = VerticalAlignment.Bottom, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 7 } });
            var pic = Add(group, new Image { Source = j == 1 ? art : Stage.Bud(j == 0 ? 0 : 1), MaxHeight = small ? 79 : 137, Stretch = Stretch.Uniform, Margin = new Thickness(3, 0, 3, 12), RenderTransformOrigin = new Point(.5, .5) });
            if (j != 1)
                pic.RenderTransform = new RotateTransform(j == 0 ? -12 : 12);
        }

        return scene;
    }

    void Hero()
    {
        var p = main;
        var g = Col(Artwork.Ready ? 331 : -1, -1);
        var wave = Add(g, new Bloom { dark = dark });
        Grid.SetColumnSpan(wave, 2);
        var a = Put(g, 0, Stack());
        a.Margin = new Thickness(26, 21, 0, 20);
        var link = Add(a, StatusLine());
        byte[] deviceList;
        if (!preview && online && actual.TryGetValue(Wire.Devices, out deviceList) && Wire.DecodeDevices(deviceList, wire.local).Count(x => x.Connected) > 1)
            Add(link, Txt(" · 双设备", 12, sub));
        Add(a, Gap(Txt("vivo TWS 4 Hi-Fi", 29, null, true), 5, 15));
        var power = Add(a, Powers());
        power.Width = 304;
        power.HorizontalAlignment = HorizontalAlignment.Left;
        power.Margin = new Thickness(-8, 0, 0, 0);
        var play = Add(a, Gap(Btn(Pair("\uE768", "预览开盖", accent, 13), () => popup.PreviewCard(), card, 34, 17), 19));
        play.Width = 116;
        play.HorizontalAlignment = HorizontalAlignment.Left;
        var art = Put(g, 1, Art());
        art.Margin = M(12);
        art.MaxWidth = 520;
        Add(p, Gap(Wrap(g, null, 19, 0, 0, edge), 0, 14));
        if (!preview && !online)
            Offline();
    }

    FrameworkElement ModeIcon(int j, bool on, bool quick)
    {
        var paths = new[]
        {
            "M12 2.5 A9.5 9.5 0 1 0 12.01 2.5 M5.4 5.4 L18.6 18.6",
            "M5 10 A7 7 0 0 1 19 10 C19 14 15 14 14 18 C13 22 8 22 8 18 M9 10 A3 3 0 0 1 15 10 C15 12 13 12 12 14",
            "M2 6 Q4.5 3.5 7 6 T12 6 T17 6 T22 6 M2 12 Q4.5 9.5 7 12 T12 12 T17 12 T22 12 M2 18 Q4.5 15.5 7 18 T12 18 T17 18 T22 18"
        };
        var grid = new Grid
        {
            Width = 24,
            Height = 24
        };
        Add(grid, new System.Windows.Shapes.Path { Data = Geometry.Parse(paths[j]), Stroke = Paint(on ? "FFFFFF" : sub), StrokeThickness = 1.85, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        return new Viewbox
        {
            Child = grid,
            Width = quick ? 25 : 20,
            Height = quick ? 25 : 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    void Noise(Panel p, bool quick)
    {
        int mode = Array.IndexOf(modeIds, V(Wire.ANC)), val = V(Wire.ANC, 1);
        int level = Array.IndexOf(levels, val >= 5 ? 2 : val), scene = Array.IndexOf(sceneIds, val);
        var body = quick ? p : Block(p, "噪声控制", "\uE9D9");
        var modesGrid = Add(body, new UniformGrid { Rows = 1, Columns = 3 });
        for (int j = 0; j < 3; j++)
        {
            int current = j;
            bool on = mode == j;
            var content = Stack(!quick);
            var circle = Add(content, Wrap(ModeIcon(j, on, quick), quick ? (on ? "276BF0" : card) : null, 27));
            if (quick)
            {
                circle.Width = circle.Height = 53;
                circle.Margin = M(0, 4);
                circle.HorizontalAlignment = HorizontalAlignment.Center;
            }
            else
                circle.Margin = M(8);
            var label = Add(content, Txt(modes[j], quick ? 13 : 15, on ? (quick ? accent : "FFFFFF") : sub, on));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var control = Btn(content, () =>
            {
                pane = 0;
                Change(Wire.ANC, 0, modeIds[current]);
            }, quick ? null : (on ? "286DF0" : track), quick ? 88 : 45, 14);
            control.IsEnabled = Can(Wire.ANC);
            control.Margin = M(3);
            Add(modesGrid, control);
        }

        if (mode <= 0)
        {
            if (mode == 0)
            {
                var pair = Col(-1, 8, -1);
                var desc = level < 0 ? "" : level == 3 && scene >= 0 ? "深度 · " + scenes[scene] : strength[level];
                Put(pair, 0, Btn(Txt(level == 3 ? desc : "降噪 · " + desc, 12, accent), () => Change(Wire.ANC, 0, 0), track, 32)).IsEnabled = Can(Wire.ANC);
                Put(pair, 2, Btn(Txt(V(Wire.ANC, 2) == 2 ? "人声增强" : "标准通透", 12, accent), () => Change(Wire.ANC, 0, 2), track, 32)).IsEnabled = Can(Wire.ANC);
                Add(body, Gap(pair, 8));
            }

            return;
        }

        var first = mode == 1 ? Chips(passes, V(Wire.ANC, 2) - 1, k => Change(Wire.ANC, 2, k + 1), quick) : Chips(strength, level, k => Change(Wire.ANC, levels[k] == 2 ? Wire.DeepCategory : 1, levels[k]), quick);
        first.IsEnabled = Can(Wire.ANC);
        first.ToolTip = "均衡降噪已验证读写，独立声学效果未确认";
        Add(body, Gap(quick ? (FrameworkElement)first : Line(mode == 1 ? "通透效果" : "降噪强度", first), quick ? 7 : 13));
        if (mode == 2 && level == 3)
        {
            var picks = Chips(scenes, scene, k => Change(Wire.ANC, 1, sceneIds[k]), quick);
            picks.IsEnabled = Can(Wire.ANC);
            Add(body, Gap(quick ? (FrameworkElement)picks : Line("深度场景", picks), 10));
        }
    }

    int eq
    {
        get
        {
            return Array.IndexOf(effectIds, V(Wire.EQ));
        }
    }

    int room
    {
        get
        {
            return Array.IndexOf(spaceIds, V(Wire.Scene, 1));
        }
    }

    bool spatial
    {
        get
        {
            return V(Wire.Scene) == 1;
        }
    }

    bool game
    {
        get
        {
            return V(Wire.Game) == 1;
        }
    }

    string GameText()
    {
        return V(Wire.Game) < 0 ? "未读取" : game ? "已开启" : "已关闭";
    }

    void ToggleGame()
    {
        Change(Wire.Game, 0, game ? 0 : 1);
    }

    void Cards(Panel p, bool quick)
    {
        var grid = Add(p, new UniformGrid { Rows = 1, Columns = 3 });
        grid.Margin = new Thickness(-5, 0, -5, quick ? 0 : 14);
        for (int j = 0; j < 3; j++)
        {
            int k = j;
            var g = new Grid();
            if (!quick)
                Add(g, new Bloom { style = j + 1, dark = dark });
            var col = Add(g, Stack());
            col.Margin = M(quick ? 8 : 16, quick ? 10 : 14);
            var row = Add(col, Col(-1, 0));
            var badge = Put(row, 0, Badge(new[] { "\uE8D6", "\uE774", "\uE7FC" }[j], new[] { "8B5DE6", "327FF5", "EF9439" }[j], quick ? 25 : 31));
            badge.HorizontalAlignment = HorizontalAlignment.Left;
            if (j == 2)
                Put(row, 1, Switch(game));
            else
                Put(row, 1, Glyph(quick ? (pane == j + 1 ? "\uE70E" : "\uE70D") : "\uE76C", 12, sub));
            Add(col, Gap(Txt((quick ? new[] { "DeepX", "3D 全景", "低延时" } : new[] { "DeepX 立体声效", "3D 全景音频", "游戏低延时" })[j], quick ? 13 : 15, null, true), quick ? 5 : 9, 3));
            Add(col, Txt(new[] { NameOf(effects, effectIds, Wire.EQ), V(Wire.Scene) == 0 ? "已关闭" : NameOf(spaces, spaceIds, Wire.Scene, 1), GameText() }[j], 12, sub));
            var btn = Btn(g, () =>
            {
                if (k == 2)
                    ToggleGame();
                else if (quick)
                {
                    pane = pane == k + 1 ? 0 : k + 1;
                    RedrawQuick();
                }
                else
                    Go(1);
            }, quick && pane == j + 1 ? tint : card, 0, quick ? 14 : 17);
            btn.IsEnabled = k == 2 ? Can(Wire.Game) : !quick || Can(k == 0 ? Wire.EQ : Wire.Scene);
            btn.Padding = M();
            btn.Margin = M(5);
            btn.BorderBrush = Paint(edge);
            btn.BorderThickness = new Thickness(1);
            btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Add(grid, btn);
        }

        if (!quick || pane == 0 || !Data.ContainsKey(pane == 1 ? Wire.EQ : Wire.Scene))
            return;
        if (pane == 1)
            Add(p, Gap(Chips(effects, eq, k => Change(Wire.EQ, 0, effectIds[k]), true), 10)).IsEnabled = Can(Wire.EQ);
        else
        {
            var choices = new[]
            {
                "关闭"
            }.Concat(spaces).ToArray();
            var g = new UniformGrid
            {
                Columns = 3,
                Rows = 2
            };
            for (int n = 0; n < 6; n++)
            {
                int a = n;
                bool selected = spatial ? n == room + 1 : n == 0;
                Add(g, Btn(Txt(choices[n], 13, selected ? accent : sub, true), () =>
                {
                    if (a == 0)
                        Change(Wire.Scene, 0, 0);
                    else
                        Change(Wire.Scene, 1, spaceIds[a - 1]);
                }, selected ? tint : card, 31)).Margin = M(3, 2);
            }

            Add(p, Gap(g, 9)).IsEnabled = Can(Wire.Scene);
        }
    }

    void SoundPresets(Panel p, bool space)
    {
        var box = Block(p);
        var head = Add(box, Gap(Col(48, -1, 0), 0, 15));
        Put(head, 0, Badge(space ? "\uE774" : "\uE8D6", space ? "327FF5" : "8756E8"));
        Put(head, 1, Txt(space ? "3D 全景音频" : "DeepX 立体声效", 16, null, true));
        if (space)
        {
            var row = Stack(true);
            Add(row, Txt(V(Wire.Scene) < 0 ? "未读取" : spatial ? "已开启" : "已关闭", 13, sub)).Margin = new Thickness(0, 0, 10, 0);
            Add(row, Switch(spatial));
            Put(head, 2, Btn(row, () =>
            {
                Change(Wire.Scene, 0, spatial ? 0 : 1);
            }, null, 32, 10, "切换空间音效")).IsEnabled = Can(Wire.Scene);
        }
        else
            Put(head, 2, Txt("当前 · " + NameOf(effects, effectIds, Wire.EQ), 13, sub));
        var options = Add(box, new UniformGrid { Rows = 1, Columns = 5 });
        options.Margin = M(-5);
        var names = space ? spaces : effects;
        for (int j = 0; j < 5; j++)
        {
            int a = j;
            bool on = space ? spatial && room == j : eq == j;
            string presetColor = space ? "2976F2" : "8052E8";
            string labelColor = on ? (space ? accent : dark ? "C8ADFF" : "6F3EDA") : fg;
            var g = new Grid();
            var col = Add(g, Stack());
            col.Margin = new Thickness(4, 4, 4, 11);
            var artwork = Add(col, new SoundPicture { index = j, room = space, night = dark, Height = space ? 92 : 66 });
            if (space && !spatial)
                artwork.Opacity = .45;
            var name = Add(col, Gap(Txt(names[j], 14, labelColor, on), space ? 10 : 3));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            if (on)
            {
                var tick = Add(g, Wrap(Glyph("\uE73E", 10, "FFFFFF"), presetColor, 11, 0, 0, "CCFFFFFF"));
                tick.Width = tick.Height = 20;
                tick.HorizontalAlignment = HorizontalAlignment.Right;
                tick.VerticalAlignment = VerticalAlignment.Top;
                tick.Margin = M(9, 9);
            }

            string fill = on ? (space ? tint : dark ? "A344326E" : "E6EEE7FF") : (dark ? "35FFFFFF" : "8CFFFFFF");
            var b = Btn(g, () =>
            {
                if (space)
                    Change(Wire.Scene, 1, spaceIds[a]);
                else
                    Change(Wire.EQ, 0, effectIds[a]);
            }, fill, 0, 14, space && !spatial ? "启用 " + names[j] : names[j]);
            b.IsEnabled = Can(space ? Wire.Scene : Wire.EQ);
            b.Margin = M(5);
            b.Padding = M();
            b.BorderThickness = new Thickness(1.5);
            b.BorderBrush = Paint(on ? presetColor : edge);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Add(options, b);
        }
    }

    void SoundPage(Panel p)
    {
        SoundPresets(p, false);
        SoundPresets(p, true);
        var row = Col(50, -1, 0);
        Put(row, 0, Badge("\uE7FC", "F09436", 34));
        var info = Put(row, 1, Stack());
        Add(info, Txt("游戏低延时", 15, null, true));
        Add(info, Gap(Txt(V(Wire.Game) < 0 ? "未读取" : "实际延迟取决于电脑和蓝牙链路", 12, sub), 4));
        Put(row, 2, Switch(game));
        var b = Btn(row, () =>
        {
            ToggleGame();
        }, card, 78, 18);
        b.IsEnabled = Can(Wire.Game);
        b.Padding = M(20);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.BorderBrush = Paint(edge);
        b.BorderThickness = new Thickness(1);
        Add(p, Gap(b, 0, 14));
        VolumeLine();
    }
}
