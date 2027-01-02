// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Desk
{
    // Render the same WPF views as the app, on a synthetic backdrop. No desktop capture.
    static void Snapshot(FrameworkElement view, string file, int width, int height, bool dark)
    {
        var size = new Size(width, height);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        var canvas = new DrawingVisual();
        using (var c = canvas.RenderOpen())
        {
            var grad = new LinearGradientBrush(Palette.C(dark ? "17273E" : "E0EEFD"), Palette.C(dark ? "39365B" : "E5E3FC"), 32);
            grad.GradientStops.Add(new GradientStop(Palette.C(dark ? "253959" : "C6DAFA"), .55));
            c.DrawRectangle(grad, null, new Rect(size));
            var brush = new VisualBrush(view)
            {
                Stretch = Stretch.Fill
            };
            c.DrawRoundedRectangle(brush, null, new Rect(size), 10, 10);
        }

        image.Render(canvas);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(image));
        using (var stream = File.Create(Path.Combine("bin", file + ".png")))
            enc.Save(stream);
    }

    public void Proof()
    {
        preview = true;
        string[] views = { "overview", "audio", "gestures", "multipoint", "startup", "alerts", "dark" };
        for (int index = 0; index < views.Length; index++)
        {
            string file = views[index];
            dark = file == "dark";
            page = dark ? 0 : Math.Min(index, 4);
            settingsTab = file == "alerts" ? 1 : 0;
            int height = settingsTab == 1 ? 824 : 748;
            Width = 1100;
            Height = height;
            Render(true);
            Snapshot((FrameworkElement)Content, file, 1100, height, dark);
        }

        foreach (string file in new[]
        {
            "quick",
            "transparency",
            "anc",
            "deepx",
            "spatial"
        })
        {
            InitDemo();
            pane = file == "deepx" ? 1 : file == "spatial" ? 2 : 0;
            dark = file == "anc" || file == "spatial";
            if (file == "transparency")
                demo[Wire.ANC] = new byte[] { 2, 2, 2 };
            if (file == "anc")
                demo[Wire.ANC] = new byte[] { 0, 5, 1 };
            var panel = QuickContent(388, 815);
            panel.Measure(new Size(388, 815));
            Snapshot(panel, file, 388, (int)Math.Ceiling(panel.DesiredSize.Height) + 8, dark);
        }
    }
}
