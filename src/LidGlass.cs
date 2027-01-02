// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

partial class VivoPopup
{
    bool manualDemo;
    double demoDeadline;
    public void UpdateGlassTheme(bool value)
    {
        if (stage.night == value)
            return;
        stage.night = value;
        if (shown)
            stage.InvalidateVisual();
    }

    void SetupPopup()
    {
        win = new Pane("vivo TWS 4 Hi-Fi", true, true)
        {
            Content = stage,
            Width = 406,
            Height = 390,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Opacity = 0
        };
        stage.Width = 406;
        stage.Height = 390;
        win.MouseMove += (o, e) =>
        {
            var p = e.GetPosition(stage);
            stage.Cursor = stage.Hit(p) != -1 ? Cursors.Hand : Cursors.Arrow;
        };
        win.MouseLeftButtonDown += (o, e) =>
        {
            int n = stage.Hit(e.GetPosition(stage));
            if (n == 3)
            {
                HideCard();
                return;
            }

            if (!stage.demo)
                return;
            if (n == 4)
            {
                Preview();
                return;
            }

            if (n < 0 || n > 2 || closing)
                return;
            manualDemo = true;
            demoDeadline = clock.Elapsed.TotalMilliseconds + 5000;
            int next = stage.bits ^ (n == 1 ? 4 : n == 0 ? 1 : 2);
            Animate(next, clock.Elapsed.TotalMilliseconds);
            if (n == 1)
                demoDeadline = clock.Elapsed.TotalMilliseconds + 850;
        };
    }

    void PlacePopup()
    {
        var r = Forms.Screen.FromPoint(Forms.Cursor.Position).WorkingArea;
        var source = HwndSource.FromHwnd(new WindowInteropHelper(win).EnsureHandle());
        var bottom = source.CompositionTarget.TransformFromDevice.Transform(new Point(r.Right, r.Bottom));
        win.Left = Math.Round(bottom.X - win.Width - 16);
        win.Top = Math.Round(bottom.Y - win.Height - 16);
        stage.night = MainDesk != null && MainDesk.IsDark;
        win.Opacity = 0;
    }

    void FinishPopup()
    {
        var w = (Pane)win;
        w.RoundPopup(24);
        w.BlurPopup();
    }
}

partial class Stage
{
    public bool night;
    public int Hit(Point p)
    {
        if ((p - new Point(373, 32)).Length <= 18)
            return 3;
        if (!demo)
            return -1;
        if ((p - new Point(33, 32)).Length <= 18)
            return 4;
        if (p.Y < 268 || p.Y > 368 || p.X < 16 || p.X > 390)
            return -1;
        return (int)((p.X - 16) / 125);
    }

    protected override void OnRender(DrawingContext c)
    {
        Draw(c, now);
    }

    public void Draw(DrawingContext c, double time)
    {
        double now = time;
        var rect = new Rect(0, 0, 406, 390);
        var font = B(night ? "F3F7FF" : "142237");
        var note = B(night ? "C7D6EC" : "4B617C");
        var fill = new LinearGradientBrush(Palette.C(night ? "A416223A" : "C4F4F9FF"), Palette.C(night ? "BE1A2943" : "CDDCEAFF"), 72);
        c.PushClip(new RectangleGeometry(rect, 24, 24));
        c.DrawRectangle(fill, null, rect);
        c.DrawEllipse(Aura(Palette.C(night ? "A46499EC" : "EBFFFFFF")), null, new Point(203, 178), 237, 139);
        Text(c, "vivo TWS 4 Hi-Fi", 203, 31, 21, font, true);
        string st = (bits & 4) != 0 ? "充电盒已合盖" : new[]
        {
            "双耳已取出",
            "右耳已取出",
            "左耳已取出",
            "双耳在盒内"
        }[bits & 3];
        Text(c, (demo ? "预览 · " : "") + st, 209, 62, 13, note, false);
        c.DrawEllipse(demo ? B("EFAC38") : green, null, new Point(demo ? 153 : 167, 62), 3.6, 3.6);
        c.DrawEllipse(B(night ? "53142944" : "B4FFFFFF"), null, new Point(373, 32), 16, 16);
        var pen = P(note, 1.45);
        c.DrawLine(pen, new Point(369, 28), new Point(377, 36));
        c.DrawLine(pen, new Point(377, 28), new Point(369, 36));
        if (demo)
        {
            c.DrawEllipse(B(night ? "53142944" : "B4FFFFFF"), null, new Point(33, 32), 16, 16);
            c.DrawGeometry(null, pen, Geometry.Parse("M38 30 A5.6 5.6 0 1 0 38 35 M38 26 L38 30 34 30"));
        }

        c.PushTransform(new TranslateTransform(203, 169));
        c.PushTransform(new ScaleTransform(1.105, 1.105));
        c.PushTransform(new TranslateTransform(-220, -174));
        if (Artwork.Ready)
            Product(c, lid.At(now), left.At(now), right.At(now));
        c.Pop();
        c.Pop();
        c.Pop();
        if (!Artwork.Ready)
        {
            Text(c, "VivoTWS", 203, 153, 25, font, true);
            Text(c, "可在偏好设置中导入经典素材包", 203, 194, 14, note, false);
        }

        c.DrawRoundedRectangle(B(night ? "69132237" : "91FFFFFF"), P(B(night ? "28FFFFFF" : "A3FFFFFF"), 1), new Rect(16, 268, 374, 100), 19, 19);
        foreach (double x in new[]
        {
            142,
            264
        })
            c.DrawLine(P(B(night ? "28FFFFFF" : "207894BD"), 1), new Point(x, 292), new Point(x, 344));
        for (int i = 0; i < 3; i++)
        {
            int j = new[]
            {
                0,
                2,
                1
            }[i], n = power[j];
            double x = 81 + 122 * i, y = 307, r = 24.5;
            bool valid = n >= 0 && n <= 100, charge = valid && (flags & (1 << j)) != 0, outside = j != 2 && (bits & (1 << j)) == 0;
            Brush color = n <= 15 ? B("F35145") : n <= 25 ? B("EDA51E") : B(night ? "43E2AD" : "09B980");
            if (outside)
                c.DrawRoundedRectangle(B(night ? "47568AE1" : "2963AAFF"), null, new Rect(x - 58, 275, 116, 86), 15, 15);
            c.DrawEllipse(null, P(B(night ? "474F6C8B" : "326785AE"), 3.5), new Point(x, y), r, r);
            if (valid && n > 0)
            {
                double angle = Math.Min(.99995, n / 100.0) * Math.PI * 2;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(x, y - r), false, false);
                    ctx.ArcTo(new Point(x + Math.Sin(angle) * r, y - Math.Cos(angle) * r), new Size(r, r), 0, n > 50, SweepDirection.Clockwise, true, false);
                }

                c.DrawGeometry(null, P(color, 3.5), g);
            }

            Text(c, valid ? n + "%" : "—", x, y, n == 100 ? 13.5 : 15, font, true);
            if (charge)
            {
                c.DrawEllipse(B(night ? "24344D" : "FFFFFF"), null, new Point(x + 18, y + 17), 9, 9);
                c.PushTransform(new TranslateTransform(x + 18, y + 17));
                c.DrawGeometry(green, null, Geometry.Parse("M2,-7 L-5,1 -1,1 -2,7 5,-1 1,-1 Z"));
                c.Pop();
            }

            Text(c, new[] { "左耳", "充电盒", "右耳" }[i], x, 346, 13, outside ? B(night ? "95C4FF" : "165CDB") : note, outside);
        }

        c.Pop();
    }
}
