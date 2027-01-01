// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Original vector illustrations. No manufacturer images or downloaded assets required.
static class Artwork
{
    static Color ColorOf(string hex)
    {
        return (Color)ColorConverter.ConvertFromString("#" + hex);
    }
    static Brush Fill(string hex)
    {
        return new SolidColorBrush(ColorOf(hex));
    }
    static Brush Metal(bool horizontal, params string[] colors)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = horizontal ? new Point(1, 0) : new Point(0, 1) };
        for (int i = 0; i < colors.Length; i++)
            g.GradientStops.Add(new GradientStop(ColorOf(colors[i]), i / (double)(colors.Length - 1)));
        return g;
    }
    static void Oval(DrawingContext c, Brush b, double x, double y, double w, double h)
    {
        c.DrawEllipse(b, null, new Point(x, y), w, h);
    }
    static void Round(DrawingContext c, Brush b, double x, double y, double w, double h, double r)
    {
        c.DrawRoundedRectangle(b, null, new Rect(x, y, w, h), r, r);
    }
    static BitmapSource Render(int width, int height, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var c = v.RenderOpen())
        {
            c.PushTransform(new ScaleTransform(3, 3));
            draw(c);
            c.Pop();
        }
        var b = new RenderTargetBitmap(width * 3, height * 3, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        b.Freeze();
        return b;
    }
    public static BitmapSource Ear(bool right)
    {
        return Render(84, 122, c =>
        {
            if (right)
                c.PushTransform(new ScaleTransform(-1, 1, 42, 0));
            c.PushTransform(new RotateTransform(-17, 18, 44));
            Round(c, Metal(true, "152338", "586A82", "202C40"), 2, 28, 41, 40, 18);
            Round(c, Metal(false, "112139", "6385B7", "202E49"), 13, 29, 35, 34, 15);
            c.Pop();
            Oval(c, Metal(false, "516881", "1F3049", "101826", "263D5E"), 48, 35, 35, 34);
            Oval(c, Metal(true, "202A39", "35465D", "0C1422"), 48, 35, 32, 32);
            c.DrawGeometry(Metal(true, "10192D", "31486D", "486BA1", "19293F", "081120"), null, Geometry.Parse("M31,31 C31,9 67,9 66,35 L58,109 C57,125 36,125 35,109 Z"));
            c.DrawGeometry(Metal(true, "304666", "607FB3", "1B2940"), null, Geometry.Parse("M35,32 C35,15 62,15 61,34 L54,107 C53,119 40,119 39,107 Z"));
            Round(c, Fill("111D31"), 42, 27, 11, 17, 5.5);
            for (int i = 0; i < 5; i++)
            for (int j = 0; j < 3; j++)
                Oval(c, Fill("4B5D77"), 44.5 + 3 * j, 30 + 2.6 * i, .7, .7);
            Oval(c, Fill("BFD7FB"), 47, 105, 2, 2);
            if (right)
                c.Pop();
        });
    }
    public static BitmapSource ClosedCase()
    {
        return Render(180, 136, c => { c.PushTransform(new TranslateTransform(90, 65)); Case(c, 0, 0, 0); c.Pop(); });
    }
    public static void Case(DrawingContext c, double open, double left, double right)
    {
        c.PushTransform(new TranslateTransform(0, 5));
        Round(c, Metal(false, "8196B4", "263B58", "101C2B"), -86, -65 - open * 8, 172, 69 + open * 8, 40);
        if (open > 0)
        {
            c.PushOpacity(open);
            Round(c, Metal(false, "111E35", "455771", "152236"), -81, -66 - open * 2, 162, 59, 30);
            for (int j = 0; j < 2; j++)
            {
                double x = j == 0 ? -36 : 36;
                Oval(c, Fill("101D32"), x, -30, 30, 22);
                c.PushOpacity(1 - (j == 0 ? left : right));
                Oval(c, Metal(false, "7790B6", "273A5A", "10192B"), x, -34, 24, 21);
                Oval(c, Fill("1C2B41"), x, -33, 11, 9);
                c.Pop();
            }
            c.Pop();
        }
        c.DrawGeometry(Metal(false, "0C1829", "203652", "3C5A85", "5976A3", "16253C"), null, Geometry.Parse("M-87,-19 L87,-19 87,10 Q87,62 37,62 L-37,62 Q-87,62 -87,10 Z"));
        c.DrawLine(new Pen(Metal(true, "455D80", "C6DAF4", "425777"), 1.7), new Point(-86, -19), new Point(86, -19));
        Oval(c, Fill("205D59"), 0, -4, 4, 4);
        Oval(c, Fill("67FFC0"), 0, -4, 2.3, 2.3);
        c.Pop();
    }
}
