// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Diagnostics;

partial class Desk
{
    bool selecting, changingVolume;
    Action syncVolume;
    int exampleVolume = 34;
    DateTime nextVolume;
    void VolumeLine(Panel compact = null)
    {
        var line = compact == null ? Col(32, 102, 44, -1, 44, 48) : Col(24, 0.01, 33, -1, 33, 44);
        if (compact == null)
            Add(main, Card(line, 19, 12));
        else
            Add(compact, line);
        Put(line, Glyph("\uE995", 17, accent), 0);
        if (compact == null)
            Put(line, Txt("电脑音量", 14, fg, true), 1);
        var percent = Put(line, Txt("", 14, sub, true), 5);
        percent.HorizontalAlignment = HorizontalAlignment.Right;
        var meter = new Grid
        {
            Height = 30,
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            Margin = M(6),
            ToolTip = "仅调节 Windows 当前默认的 vivo TWS 4 Hi-Fi 输出"
        };
        Put(line, meter, 3);
        Add(meter, Box(null, dark ? "63688AB6" : "527991B0", 3)).Height = 5;
        var bar = Add(meter, Box(null, "2878F4", 3));
        bar.Height = 5;
        bar.HorizontalAlignment = HorizontalAlignment.Left;
        var ball = Add(meter, new System.Windows.Shapes.Ellipse { Width = 15, Height = 15, Fill = Brushes.White, Stroke = Paint("2878F4"), StrokeThickness = 3, HorizontalAlignment = HorizontalAlignment.Left });
        int current = preview ? exampleVolume : Endpoint.Volume();
        var minus = Put(line, Btn(Glyph("\uE738", 13, sub), () =>
        {
        }, null, 31), 2);
        var plus = Put(line, Btn(Glyph("\uE710", 13, sub), () =>
        {
        }, null, 31), 4);
        var gotoSound = Put(line, LabelBtn("选择耳机输出", () => Process.Start(new ProcessStartInfo("ms-settings:sound") { UseShellExecute = true })), 3);
        gotoSound.HorizontalAlignment = HorizontalAlignment.Right;
        Action show = () =>
        {
            bool ready = current >= 0;
            meter.Visibility = minus.Visibility = plus.Visibility = percent.Visibility = ready ? Visibility.Visible : Visibility.Collapsed;
            gotoSound.Visibility = ready ? Visibility.Collapsed : Visibility.Visible;
            percent.Text = current + "%";
            double x = Math.Max(0, meter.ActualWidth - 15) * current / 100.0;
            if (ready)
            {
                ball.Margin = new Thickness(x, 0, 0, 0);
                bar.Width = x + 7.5;
            }
        };
        Action<int> set = v =>
        {
            int val = Math.Max(0, Math.Min(100, v));
            if (preview)
                current = exampleVolume = val;
            else
                current = Endpoint.Volume(val);
            show();
            if (preview)
            {
                if (compact == null)
                    quickDirty = true;
                else
                    refresh = true;
            }
        };
        minus.Click += (s, e) => set(current - 2);
        plus.Click += (s, e) => set(current + 2);
        line.PreviewMouseWheel += (s, e) =>
        {
            if (current >= 0)
            {
                set(current + 2 * Math.Sign(e.Delta));
                e.Handled = true;
            }
        };
        meter.SizeChanged += (s, e) => show();
        Action<MouseEventArgs> move = e => set((int)Math.Round((e.GetPosition(meter).X - 7.5) * 100 / Math.Max(1, meter.ActualWidth - 15)));
        meter.MouseLeftButtonDown += (s, e) =>
        {
            changingVolume = true;
            meter.CaptureMouse();
            move(e);
        };
        meter.MouseMove += (s, e) =>
        {
            if (meter.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                move(e);
        };
        meter.MouseLeftButtonUp += (s, e) => meter.ReleaseMouseCapture();
        meter.LostMouseCapture += (s, e) => changingVolume = false;
        Action sync = () =>
        {
            if (!changingVolume && !preview)
            {
                int v = Endpoint.Volume();
                if (v != current)
                {
                    current = v;
                    show();
                }
            }
        };
        if (compact == null)
            syncVolume = sync;
        else
            syncQuickVolume = sync;
        show();
    }

    Button Choice(string[] choices, int index, Action<int> on, bool enabled)
    {
        var line = Col(-1, 18);
        Put(line, Txt(index < 0 ? "未读取" : choices[index], 13, fg, true), 0);
        Put(line, Glyph("\uE70D", 11, sub), 1);
        var menu = new Popup
        {
            AllowsTransparency = true,
            StaysOpen = false,
            Placement = PlacementMode.Bottom,
            PopupAnimation = PopupAnimation.Fade
        };
        var button = Btn(line, () =>
        {
            menu.IsOpen = true;
        }, track, 36, 9);
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Padding = M(12);
        menu.PlacementTarget = button;
        var list = Stack();
        var container = Box(list, dark ? "202D42" : "F8FAFF", 12, 5, 5);
        container.Width = 190;
        container.BorderBrush = Paint(edge);
        container.BorderThickness = new Thickness(1);
        menu.Child = container;
        for (int i = 0; i < choices.Length; i++)
        {
            int j = i;
            var row = Col(22, -1);
            if (i == index)
                Put(row, Glyph("\uE73E", 12, accent), 0);
            Put(row, Txt(choices[i], 13, i == index ? accent : fg), 1);
            var opt = Btn(row, () =>
            {
                menu.IsOpen = false;
                if (j != index)
                    on(j);
            }, i == index ? tint : null, 34);
            opt.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            opt.MouseEnter += (s, e) => opt.Background = Paint(tint);
            opt.MouseLeave += (s, e) => opt.Background = Paint(j == index ? tint : null);
            Add(list, opt);
        }

        menu.Opened += (s, e) => selecting = true;
        menu.Closed += (s, e) => selecting = false;
        menu.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
                menu.IsOpen = false;
        };
        button.Width = 180;
        button.IsEnabled = enabled;
        return button;
    }
}
