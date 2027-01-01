// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Windows.Threading;
partial class VivoPopup
{
    public bool Enabled = true;
    public string Address
    {
        get
        {
            return paired;
        }
    }
    public Desk MainDesk;
    public void TogglePopup()
    {
        Enabled = !Enabled;
        if (!Enabled)
            HideCard();
    }
    public void PreviewCard()
    {
        Preview();
    }
    public void Restart()
    {
        try
        {
            if (radio != null)
                radio.Stop();
            Listen();
        }
        catch { MessageBox.Show("请检查系统蓝牙开关。"); }
    }
    [STAThread]
    public static void Main(string[] args)
    {
        bool test = args.Length > 0 && args[0] == "proof";
        try
        {
            bool owner;
            using (var single = new Mutex(true, "Local\\VivoTWSDesktop128", out owner))
            {
                if (!owner && !test)
                {
                    if (Array.IndexOf(args, "--login") >= 0)
                        return;
                    EventWaitHandle.OpenExisting("Local\\VivoTWSShow128").Set();
                    return;
                }
                Stage.Load();
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var v = new VivoPopup();
                if (!test)
                    v.Launch();
                v.MainDesk = new Desk(v, test);
                app.MainWindow = v.MainDesk;
                if (test)
                {
                    v.MainDesk.Proof();
                    return;
                }
                using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\VivoTWSShow128"))
                {
                    var reg = ThreadPool.RegisterWaitForSingleObject(show, (o, timeout) => app.Dispatcher.BeginInvoke(new Action(v.MainDesk.Reveal)), null, -1, false);
                    if (Array.IndexOf(args, "--tray") < 0 && !(Array.IndexOf(args, "--login") >= 0 && v.MainDesk.StartHidden))
                        v.MainDesk.Reveal();
                    if (Array.IndexOf(args, "--quick") >= 0)
                        v.MainDesk.OpenWhenReady();
                    app.Run();
                    reg.Unregister(null);
                }
                GC.KeepAlive(v);
            }
        }
        catch (Exception ex) { if (test) File.WriteAllText("bin/error.txt", ex.ToString()); else MessageBox.Show(ex.Message, "vivo 耳机助手"); Environment.ExitCode = 1; }
    }
}
partial class Desk
{
    public void Proof()
    {
        QuickProof();
        preview = true;
        foreach (int n in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
        {
            dark = n == 5;
            preview = n != 6;
            page = n == 7 ? 4 : n >= 5 ? 0 : n;
            settingsTab = n == 7 ? 1 : 0;
            Width = 1040;
            Height = 800;
            Render(true);
            var element = (FrameworkElement)Content;
            var size = new Size(1040, 800);
            element.Measure(size);
            element.Arrange(new Rect(size));
            element.UpdateLayout();
            var bitmap = new RenderTargetBitmap(1040, 800, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bitmap));
            using (var fs = File.Create("bin/view" + n + ".png"))
                enc.Save(fs);
        }
    }
}
