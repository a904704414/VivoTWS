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

class Pane : Window
{
    [StructLayout(LayoutKind.Sequential)]
    struct Margins
    {
        public int l, r, t, b;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Margins m);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int k, ref int v, int n);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int k, out int v, int n);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hwnd, out Bounds r);
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds
    {
        public int left, top, right, bottom;
    }

    [DllImport("gdi32.dll")]
    static extern IntPtr CreateRoundRectRgn(int x, int y, int right, int bottom, int dx, int dy);
    [DllImport("user32.dll")]
    static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
    public void RoundPopup(double radius)
    {
        var h = new WindowInteropHelper(this).Handle;
        Bounds r;
        if (h == IntPtr.Zero || !GetWindowRect(h, out r))
            return;
        var scale = HwndSource.FromHwnd(h).CompositionTarget.TransformToDevice;
        int d = (int)Math.Round(2 * radius * scale.M11);
        int off = 1, border = -2;
        DwmSetWindowAttribute(h, 33, ref off, 4);
        DwmSetWindowAttribute(h, 34, ref border, 4);
        var region = CreateRoundRectRgn(0, 0, r.right - r.left + 1, r.bottom - r.top + 1, d, d);
        // Windows owns the region after a successful call.
        if (region != IntPtr.Zero && SetWindowRgn(h, region, true) == 0)
            DeleteObject(region);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Accent
    {
        public int state, flags, tint, animation;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Data
    {
        public int attr;
        public IntPtr ptr;
        public int size;
    }

    [DllImport("user32.dll")]
    static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref Data data);
    public void BlurPopup()
    {
        var h = new WindowInteropHelper(this).Handle;
        var a = new Accent
        {
            state = 3
        };
        var d = new Data
        {
            attr = 19,
            size = Marshal.SizeOf(a)
        };
        d.ptr = Marshal.AllocHGlobal(d.size);
        try
        {
            Marshal.StructureToPtr(a, d.ptr, false);
            SetWindowCompositionAttribute(h, ref d);
        }
        catch (EntryPointNotFoundException)
        {
        }
        finally
        {
            Marshal.FreeHGlobal(d.ptr);
        }
    }

    public int Material;
    public Pane(string title, bool tool, bool layered = false)
    {
        Title = title;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        Background = Brushes.Transparent;
        ShowInTaskbar = !tool;
        Topmost = tool;
        FontFamily = new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI");
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        if (layered)
        {
            AllowsTransparency = true;
            ResizeMode = ResizeMode.NoResize;
        }
        else
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(tool ? 0 : 5), GlassFrameThickness = new Thickness(-1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
    }

    public void Finish(bool dark, int mode)
    {
        var h = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
        if (AllowsTransparency)
            return;
        var m = new Margins
        {
            l = -1,
            r = -1,
            t = -1,
            b = -1
        };
        DwmExtendFrameIntoClientArea(h, ref m);
        int d = dark ? 1 : 0, corner = 2, read, clear = -2;
        DwmSetWindowAttribute(h, 35, ref clear, 4);
        DwmSetWindowAttribute(h, 20, ref d, 4);
        DwmSetWindowAttribute(h, 33, ref corner, 4);
        Material = DwmSetWindowAttribute(h, 38, ref mode, 4) == 0 && DwmGetWindowAttribute(h, 38, out read, 4) == 0 ? read : 0;
        Background = Material == mode ? Brushes.Transparent : Palette.B(dark ? "202737" : "EDF3FE");
    }
}

class Bloom : FrameworkElement
{
    public int style;
    public bool dark;
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 19, 19));
        if (style == 0)
        {
            var brush = new LinearGradientBrush(Palette.C(dark ? "D5213957" : "D8E6F2FF"), Palette.C(dark ? "CD454677" : "B9D6D9FF"), 16);
            dc.DrawRectangle(brush, null, new Rect(0, 0, w, h));
            var a = new RadialGradientBrush(Palette.C(dark ? "605A8AFF" : "ACFFFFFF"), Colors.Transparent);
            dc.DrawEllipse(a, null, new Point(w * .72, h * .62), w * .37, h * .65);
            var pen = new Pen(Palette.B(dark ? "2DA4CAFF" : "92FFFFFF"), .85);
            for (int k = 0; k < 30; k++)
            {
                double t = k / 29.0;
                var line = new StreamGeometry();
                using (var g = line.Open())
                {
                    g.BeginFigure(new Point(w * .28, h * .84), false, false);
                    g.BezierTo(new Point(w * .49, h * (1.10 - .65 * t)), new Point(w * .51, h * (.02 + .77 * t)), new Point(w * .68, h * (.44 + .33 * t)), true, false);
                    g.BezierTo(new Point(w * .83, h * (.92 + .24 * t)), new Point(w * .95, h * (.76 - t * .65)), new Point(w * 1.04, h * (.06 + t * .42)), true, false);
                }

                dc.DrawGeometry(null, pen, line);
            }
        }
        else
        {
            var p = new Pen(Palette.B(style == 1 ? "898D62F2" : style == 2 ? "606A9DFF" : "86F99A43"), style == 1 ? 2.5 : 1.2);
            p.StartLineCap = p.EndLineCap = PenLineCap.Round;
            double x = w - 51, y = h - 33;
            for (int j = 0; j < 23; j++)
            {
                if (style == 1)
                {
                    double z = 2 + 20 * (.5 + .5 * Math.Sin(j * .42)) * Math.Abs(Math.Cos(1.2 * j)), b = y + 7 * Math.Cos(j * .23);
                    dc.DrawLine(p, new Point(w - 4 - j * 4, b - z), new Point(w - 4 - j * 4, b + z));
                }
                else if (style == 2)
                {
                    dc.PushTransform(new RotateTransform(j * 4 - 60, x, y));
                    dc.DrawEllipse(null, p, new Point(x, y), 43, 12 + j * .75);
                    dc.Pop();
                }
                else if (j < 10)
                    dc.DrawLine(p, new Point(w - j * 8 - 38, h + 3), new Point(w - j * 8 + 18, h - 52));
            }
        }

        dc.Pop();
    }
}

// All sound illustrations are drawn locally in DIPs. They are preset symbols, not measured curves.
class SoundPicture : FrameworkElement
{
    public int index;
    public bool room, night;
    static Brush Fill(string s)
    {
        return Palette.B(s);
    }

    static Brush Fade(string a, string b, double angle = 90)
    {
        return new LinearGradientBrush(Palette.C(a), Palette.C(b), angle);
    }

    static void Path(DrawingContext c, Brush color, string data)
    {
        c.DrawGeometry(color, null, Geometry.Parse(data));
    }

    static void Glow(DrawingContext c, double x, double y, double rx, double ry, string col)
    {
        c.DrawEllipse(new RadialGradientBrush(Palette.C(col), Colors.Transparent), null, new Point(x, y), rx, ry);
    }

    static void Line(DrawingContext c, Pen p, double x, double y, double a, double b)
    {
        c.DrawLine(p, new Point(x, y), new Point(a, b));
    }

    static void RectOf(DrawingContext c, Brush color, double x, double y, double w, double h)
    {
        c.DrawRectangle(color, null, new Rect(x, y, w, h));
    }

    void Equalizer(DrawingContext c)
    {
        string[] hues =
        {
            "548AF8",
            "15B5AB",
            "8D59EE",
            "E89136",
            "DB649C"
        };
        string h = hues[index];
        Glow(c, 80, 44, 84, 54, (night ? "38" : "25") + h);
        var p = new Pen(Fade(night ? "D9F0FF" : "FB" + h, "D0" + h), 3.3)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        for (int j = -12; j <= 12; j++)
        {
            double t = j / 12.0, u = Math.Abs(t), q = 1;
            switch (index)
            {
                case 0:
                    q = .2 + .47 * Math.Pow(Math.Cos(t * Math.PI * 1.7), 2);
                    break;
                case 1:
                    q = Math.Exp(-t * t * 7) * (.7 + .3 * Math.Cos(17 * t)) + .18 * Math.Pow(Math.Cos(8 * t), 2);
                    break;
                case 2:
                    q = (.83 + .17 * Math.Cos(19 * t)) * Math.Exp(-t * t * 2.5);
                    break;
                case 3:
                    q = .13 + .8 * Math.Exp(-Math.Pow((u - .54) * 5, 2)) + .09 * Math.Cos(t * 18);
                    break;
                case 4:
                    q = .12 + .65 * Math.Exp(-t * t * 2) * Math.Pow(Math.Cos(t * 8), 2);
                    break;
            }

            double a = 2 + q * 22 * (1 - .58 * u);
            Line(c, p, 80 + j * 4.6, 43 - a, 80 + j * 4.6, 43 + a);
        }
    }

    void Scene(DrawingContext c)
    {
        int k = index;
        var random = new Random(17);
        var baseColor = Fade(new[] { "223A89", "381533", "3A1E31", "122E46", "321875" }[k], new[] { "91C9FF", "C13C60", "D9884E", "206C89", "F565BD" }[k]);
        RectOf(c, baseColor, 0, 0, 160, 90);
        if (k == 0)
        {
            Glow(c, 83, 43, 78, 59, "C37FD8FF");
            for (int j = 0; j < 20; j++)
            {
                c.PushTransform(new RotateTransform(-50 + j * 5, 80, 44));
                c.DrawEllipse(null, new Pen(Fill("89E2FAFF"), 1.1), new Point(80, 44), 47, 15 + .65 * j);
                c.Pop();
            }

            Glow(c, 80, 44, 22, 22, "DCFFFFFF");
            c.DrawEllipse(Fill("F4FCFF"), null, new Point(80, 44), 4, 4);
        }
        else if (k == 1)
        {
            for (int j = 0; j < 24; j++)
                RectOf(c, Fade("632045", "EC5060", 0), 7 * j, 0, 7, 90);
            Glow(c, 80, 65, 60, 68, "FFFFB75A");
            for (int j = 0; j < 2; j++)
            {
                if (j == 1)
                    c.PushTransform(new MatrixTransform(-1, 0, 0, 1, 160, 0));
                for (int a = 0; a < 5; a++)
                {
                    c.PushTransform(new TranslateTransform(-9 * a, 0));
                    Path(c, Fade("3D0F32", "AC2048", 0), "M-10,-2 L65,-2 Q58,26 28,46 L40,91 H-10 Z");
                    c.Pop();
                }

                Line(c, new Pen(Fill("FFDC89"), 3), 0, 49, 28, 46);
                Path(c, Fade("60FFF9C4", "00FFF9C4"), "M55,0 L6,73 H110 Z");
                if (j == 1)
                    c.Pop();
            }

            c.DrawEllipse(Fill("97FFD28E"), null, new Point(80, 72), 46, 6);
            RectOf(c, Fill("551429"), 0, 79, 160, 11);
        }
        else if (k == 2)
        {
            Glow(c, 80, 35, 64, 48, "D7FFDD92");
            for (int j = -16; j <= 16; j++)
            {
                double a = 3 * j, h = 42 - 23 * Math.Abs(Math.Sin(j * .24));
                RectOf(c, Fade("8F4C32", "FFE7A0", 0), 79 + a, 60 - h, 2.7, h);
            }

            for (int a = 0; a < 2; a++)
            {
                if (a == 1)
                    c.PushTransform(new MatrixTransform(-1, 0, 0, 1, 160, 0));
                for (int j = 0; j < 3; j++)
                {
                    c.PushTransform(new TranslateTransform(0, 25 * j));
                    Path(c, Fade("653022", "B76833", 0), "M0,-12 L35,15 V38 L0,18 Z");
                    Line(c, new Pen(Fill("FFDD8F"), 2), 0, 16, 35, 35);
                    for (int l = 0; l < 6; l++)
                        c.DrawEllipse(Fill("FFDD91"), null, new Point(4 + l * 5, 11 + l * 2.6), 1.2, 1.2);
                    c.Pop();
                }

                if (a == 1)
                    c.Pop();
            }

            c.DrawEllipse(Fill("EAB265"), null, new Point(80, 64), 51, 8);
            for (int j = 0; j < 3; j++)
                for (int l = 0; l < 25; l++)
                    c.DrawRoundedRectangle(Fill(j == 0 ? "894131" : "532639"), null, new Rect(l * 7, 72 + j * 7, 6, 7), 2, 2);
        }
        else if (k == 3)
        {
            for (int j = 0; j < 24; j++)
                RectOf(c, Fill("6B061524"), j * 7, 0, 4, 90);
            c.DrawRoundedRectangle(Fill("10182E"), null, new Rect(47, 11, 66, 41), 3, 3);
            RectOf(c, Fade("135074", "304259"), 50, 14, 60, 35);
            var line = new Pen(Fill("6DE9E1"), 1);
            for (int j = 0; j < 56; j++)
            {
                double h = 1 + random.Next(11) * Math.Pow(Math.Sin(j * .15), 2);
                Line(c, line, 52 + j, 31 - h, 52 + j, 31 + h);
            }

            for (int a = 0; a < 2; a++)
            {
                double x = a == 0 ? 25 : 135;
                RectOf(c, Fill("11192A"), x - 13, 17, 26, 39);
                c.DrawEllipse(Fill("99CED1"), null, new Point(x, 25), 3, 3);
                c.DrawEllipse(Fill("29475D"), new Pen(Fill("70B5C6"), 1), new Point(x, 42), 9, 9);
                c.DrawEllipse(Fill("0C1521"), null, new Point(x, 42), 4, 4);
            }

            Path(c, Fade("446683", "131C31"), "M16,57 H144 L170,90 H-10Z");
            for (int j = 0; j < 21; j++)
            {
                double x = 80 + (j - 10) * 6;
                Line(c, new Pen(Fill("18293C"), 2), x, 60, x + (j - 10) * 2, 91);
                RectOf(c, Fill(j % 4 == 0 ? "FF9969" : "82F9F5"), x - 1, 62, 3, 2);
                RectOf(c, Fill("C3DEFF"), x + (j - 10) - 2, 67 + random.Next(14), 4, 4);
            }
        }
        else
        {
            Glow(c, 85, 59, 82, 49, "FFFF9CCA");
            for (int j = 0; j < 7; j++)
            {
                c.PushTransform(new TranslateTransform(7 + 23 * j, 6));
                c.PushTransform(new RotateTransform(10 * (j - 3)));
                Path(c, Fade("CDDAFBFF", "00FFF9FF"), "M0,0 L-18,79 H19Z");
                Glow(c, 0, 0, 8, 8, "FAEDFCFF");
                c.Pop();
                c.Pop();
            }

            for (int j = 0; j < 44; j++)
            {
                double x = random.Next(160), y = 65 + random.Next(18);
                var col = Fill("211536");
                c.DrawEllipse(col, null, new Point(x, y), 4.2, 5);
                c.DrawEllipse(col, null, new Point(x, y + 16), 9, 13);
                if (j % 3 == 0)
                    Line(c, new Pen(col, 3), x, y + 9, x + random.Next(-12, 13), y - random.Next(7, 18));
            }
        }
    }

    protected override void OnRender(DrawingContext c)
    {
        if (ActualWidth < 1 || ActualHeight < 1)
            return;
        c.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), 10, 10));
        c.PushTransform(new ScaleTransform(ActualWidth / 160, ActualHeight / 90));
        if (room)
            Scene(c);
        else
            Equalizer(c);
        c.Pop();
        c.Pop();
    }
}

static class Palette
{
    public static Color C(string hex)
    {
        return (Color)ColorConverter.ConvertFromString("#" + hex);
    }

    public static Brush B(string hex)
    {
        return new SolidColorBrush(C(hex));
    }
}
